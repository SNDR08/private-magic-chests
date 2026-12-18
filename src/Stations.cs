using Kiln;
namespace Ashborne;
public sealed partial class ChestMod {
    const string StationKey="station.v1";
    readonly HashSet<EntityId> stationIds=[];
    readonly HashSet<(EntityId Player,EntityId Station)> armed=[];
    readonly Dictionary<EntityId,Run> runs=[];
    sealed record Destination(EntityRef Ref,string Revision,double Distance);
    sealed record Run(EntityRef Player,ulong Owner,EntityRef Station,string Revision,Queue<Destination> Queue,
        NetPeer? Peer,int Sequence,long Deadline){
        internal Task<MoveResult>? Current;
        internal long Moved;
        internal int Used;
    }
    static int StationRadius(EntityId id)=>StationRules.Radius(Spawn.Inspect(id)?.TemplateName);
    static IEnumerable<EntityId> NearbyStations(WorldPosition pos,BaseInfo zone)=>
        Spawn.FindByName("loot_drop_station",pos,Range,64).Where(x=>StationRadius(x)>0 && Bases.Of(x)?.Id==zone.Id);
    static StationLock? ReadStation(EntityId id){
        if(!EntityData.Has(id,StationKey))return null;
        if(!EntityData.TryGet<StationLock>(id,StationKey,out var a)||a==null||a.Owner==0||string.IsNullOrEmpty(a.Revision))
            throw new InvalidDataException("Invalid station record");
        return a;
    }
    void GuardStation(EntityId id,StationLock a)=>GuardChest(id,new Access(a.Owner,a.Name,a.Revision,[]));
    void StoreStation(EntityId id,StationLock? before,StationLock? next){
        if(!EntityData.IsPersistent(id)||StationRadius(id)==0)throw new InvalidOperationException("Station not ready");
        if(Busy(id)||runs.Values.Any(x=>x.Station.Id==id))throw new InvalidOperationException("Station in use");
        if(next==null){
            if(!EntityData.Remove(id,StationKey))throw new InvalidOperationException("Cannot release station");
            Forget(id);return;
        }
        try{
            GuardStation(id,next);
            if(!Active(id,next.Revision))throw new IOException("Station guard unavailable");
            EntityData.Set(id,StationKey,next);
            if(ReadStation(id)!=next)throw new InvalidOperationException("Station save failed");
            stationIds.Add(id);
            Log.Info($"R3 station {id} private, auto={next.Auto}");
            armed.RemoveWhere(x=>x.Station==id);
        }catch{
            if(before==null){EntityData.Remove(id,StationKey);Forget(id);}
            else {EntityData.Set(id,StationKey,before);GuardStation(id,before);}
            throw;
        }
    }

    // Only the station owner, only that owner's private magic chests. Guest and public stacks are never candidates.
    static Destination? DestinationAt(StationLock locked,ulong actor,BaseInfo zone,WorldPosition at,int radius,EntityId id){
        if(!EntityData.IsPersistent(id)||!IsMagic(id)||World.Position(id) is not {} p ||
           Items.Read(id)?.Initialized!=true)return null;
        var a=Read(id);
        double distance=p.DistanceTo(at);
        if(!StationRules.Include(locked,actor,a,radius,distance,Bases.Of(id)?.Id==zone.Id))return null;
        return new(EntityRef.Of(id),a?.Revision??"",distance);
    }
    static List<Destination> Targets(EntityId id,StationLock locked,ulong actor,BaseInfo zone){
        var radius=StationRadius(id);
        if(radius==0 || !locked.Owns(actor) || Bases.Of(id)?.Id!=zone.Id || World.Position(id) is not {} pos)return [];
        return Chests(zone).Select(x=>DestinationAt(locked,actor,zone,pos,radius,x)).OfType<Destination>()
            .OrderBy(x=>x.Distance).ThenBy(x=>x.Ref.Id.Value).ToList();
    }

    View? StationAction(ActionRequest q,Player p,NetPeer peer,BaseInfo zone,EntityId id,Ticket? previous,bool more,bool modern,ref bool committed){
        View Error(string message)=>new(q.Sequence,"HW2 "+message);
        if(!EntityData.IsPersistent(id)||World.Position(id) is not {} pos||p.Position is not {} standing ||
           pos.DistanceTo(standing)>Range||Bases.Of(id)?.Id!=zone.Id||StationRadius(id)==0)
            return Error("Stand within 4 m of a placed Quick Stack Station.");
        var state=ReadStation(id);
        if(previous!=null && q.Command!="next" && (state?.Revision??"")!=previous.Revision)
            return Error("This station changed. Select it again.");
        bool builder=Builder(p,zone);
        if(q.Command.StartsWith("station.",StringComparison.Ordinal) && (previous==null||previous.Chest.Id!=id||
           Busy(id)||runs.Values.Any(x=>x.Station.Id==id)))return Error("Station busy. Try again shortly.");
        switch(q.Command){
            case "look":case "next":case "refresh":break;
            case "station.claim":
                if(!builder||state!=null)return Error("You need building rights and an unclaimed station.");
                var next=StationLock.Claim(p.SteamId,Label(p.Name),true);
                StoreStation(id,null,next);committed=true;state=next;break;
            case "station.release":
                if(state==null||!state.CanRelease(p.SteamId,Admin(p)))return Error("Only the owner or an admin can release a station.");
                StoreStation(id,state,null);committed=true;state=null;break;
            case "station.auto":
                if(state==null||!state.Owns(p.SteamId)||q.Value is not (0 or 1))return Error("Only the owner can change Auto Stack.");
                var updated=state.Toggle(p.SteamId,q.Value==1);
                StoreStation(id,state,updated);committed=true;state=updated;
                // Only an observed exit and re-entry can trigger Auto Stack.
                armed.Remove((p.Entity,id));
                break;
            case "station.stack":
                state??=StationLock.Public(p.SteamId);
                if(!state.Owns(p.SteamId))return Error("Only the owner can use this private station.");
                var result=StartRun(p,id,state,peer,q.Sequence);
                return result==""?null:Error(result);
            default:return Error("Choose a station action.");
        }
        bool mine=state?.Owns(p.SteamId)==true;
        int count=mine?Targets(id,state!,p.SteamId,zone).Count:0;
        var ticket=new Ticket(Guid.NewGuid().ToString("N"),p.SteamId,EntityRef.Of(id),state?.Revision??"",[],Environment.TickCount64+90000,true,modern);
        tickets[p.Entity]=ticket;
        var detail=new StationInfo(StationRadius(id),count,mine && state!.Auto,FormattableString.Invariant($"{standing.DistanceTo(pos):F1} m"));
        return new(q.Sequence,"",ticket.Id,"Quick Stack Station",state?.Name??"",state==null&&builder,mine,state!=null&&(mine||Admin(p)),
            More:more,Station:detail,WithStations:true);
    }

    string StartRun(Player player,EntityId id,StationLock state,NetPeer? peer,int seq){
        if(BusyUser(player.SteamId)||runs.ContainsKey(player.Entity)||pending.Any(x=>x.User==player.SteamId))return "Quick Stack is already running.";
        if(!InventoryAccess(player)||!state.Owns(player.SteamId)||Bases.Of(player.Entity) is not {} zone ||
           World.Position(id) is not {} at||player.Position is not {} pos||!(pos.DistanceTo(at)<=Range)||
           !EntityData.IsPersistent(id)||!state.Matches(ReadStation(id))||!Ready())return "Check the station again.";
        var destinations=Targets(id,state,player.SteamId,zone);
        if(destinations.Count==0)return state.Shared?"No public Magic Chests in range. Make this station private to use your own chests.":"No private Magic Chests of yours are within this station’s reach.";
        lastUse[player.Entity]=(id,Environment.TickCount64+850);
        runs[player.Entity]=new(EntityRef.Of(player.Entity),player.SteamId,EntityRef.Of(id),state.Revision,
            new(destinations),peer,seq,Environment.TickCount64+12000);
        return "";
    }
    // Never queue a whole batch of engine calls. The previous transaction must finish first.
    static bool StillEligible(Destination dest,EntityId id,StationLock state,ulong actor,BaseInfo zone){
        if(!dest.Ref.IsAlive||World.Position(id) is not {} at||Bases.Of(id)?.Id!=zone.Id||
           !state.Owns(actor)||!state.Matches(ReadStation(id)))return false;
        int radius=StationRadius(id);
        return radius>0 && DestinationAt(state,actor,zone,at,radius,dest.Ref.Id)?.Revision==dest.Revision;
    }
    void EndRun(Run r,bool interrupted){
        runs.Remove(r.Player.Id);
        if(!r.Player.IsAlive || Players.Find(r.Player.Id)?.SteamId!=r.Owner)return;
        var mode=r.Revision==""?"public":"private";
        var summary=r.Moved==0?$"No space for matching backpack items in {mode} chests.":$"Moved {r.Moved} {(r.Moved==1?"item":"items")} into {r.Used} {mode} {(r.Used==1?"chest":"chests")}.";
        if(interrupted)summary=r.Moved>0?summary+" Stopped early. Check your backpack.":"Stopped early. Check your backpack before trying again.";
        Log.Info($"R3 station={r.Station.Id} type={mode} moved={r.Moved} chests={r.Used} interrupted={interrupted}");
        if(r.Peer is {} peer)channel.SendTo(peer,new View(r.Sequence,"HW2 "+summary,Completion:true));
        else Notify(r.Player.Id,summary);
    }
    void PumpStations(){
        foreach(var r in runs.Values.ToArray()){
            try{
                if(!Ready() || (Environment.TickCount64>r.Deadline && r.Current?.IsCompleted!=true)){
                    EndRun(r,true); continue;
                }
                if(r.Current!=null){
                    if(!r.Current.IsCompleted)continue;
                    var done=r.Current.GetAwaiter().GetResult();
                    r.Current=null;
                    if(done.Done>0){r.Moved+=done.Done;r.Used++;}
                    if(!done.Succeeded && done.Status!=ItemsStatus.NoRoom && done.Status!=ItemsStatus.NotEnough){EndRun(r,true);continue;}
                }
                if(r.Queue.Count==0){EndRun(r,false);continue;}
                if(Environment.TickCount64>r.Deadline || !Ready()||!r.Player.IsAlive||!r.Station.IsAlive||
                    Players.Find(r.Player.Id) is not {} p||!InventoryAccess(p)||p.SteamId!=r.Owner||
                    p.Position is not {} pos|| World.Position(r.Station.Id) is not {} at||!(pos.DistanceTo(at)<=Range)||
                    Bases.Of(p.Entity) is not {} zone||(ReadStation(r.Station.Id)??StationLock.Public(r.Owner)) is not {} state||state.Revision!=r.Revision||
                    !StillEligible(r.Queue.Peek(),r.Station.Id,state,p.SteamId,zone)){
                    EndRun(r,true);continue;
                }
                var dest=r.Queue.Dequeue();
                if(Busy(dest.Ref.Id)||!StackAllowed(dest.Ref.Id,p.SteamId)){EndRun(r,true);continue;}
                r.Current=Submit(p,dest.Ref.Id,r.Station.Id);
            }catch(Exception e){Report(e);EndRun(r,true);}
        }
    }
    void CheckSteps(){
        foreach(var p in Players.All){
            if(!InventoryAccess(p)||p.Position is not {} playerAt){armed.RemoveWhere(x=>x.Player==p.Entity);continue;}
            EntityId best=default;StationLock? candidate=null;double nearest=double.MaxValue;
            foreach(var id in stationIds){
                if(ReadStation(id) is not {Auto:true} s||!s.Owns(p.SteamId)||World.Position(id) is not {} at)continue;
                var pair=(p.Entity,id);
                bool was=armed.Contains(pair);
                double distance=at.DistanceTo(playerAt);
                bool go=StationRules.Enter(ref was,distance);
                if(was)armed.Add(pair);else armed.Remove(pair);
                if(go && distance<nearest){nearest=distance;best=id;candidate=s;}
            }
            if(candidate!=null)UseStationFor(p.Entity,best,"auto");
        }
    }
}
