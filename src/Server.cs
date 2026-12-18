using Kiln;
namespace Ashborne;
public sealed partial class ChestMod
{
    sealed record Ticket(string Id,ulong User,EntityRef Chest,string Revision,ulong[] Rows,long Expires,bool Stations=false,bool Modern=false,InventorySlot[]? Contents=null);
    sealed record Pending(Task<MoveResult> Move, NetPeer Peer, ulong User, int Seq,long Deadline);
    readonly List<Pending> pending=[];
    static string Label(string? raw)
    {
        var s=new string((raw??"").Where(c=>!char.IsControl(c) && c!='#' && !char.IsSurrogate(c)).Take(22).ToArray()).Trim();
        return s.Length==0?"Speler":s;
    }
    static bool Admin(Player p)=>p.IsAdminKnown && p.IsAdmin && Capabilities.Is("players.admin_rights");
    static bool Builder(Player p,BaseInfo zone)=>p.Can(PlayerPermissions.EditBase) &&
        (!Bases.MayBuildAvailable || Bases.MayBuild(p,zone).Allowed);
    static string ChestName(EntityId id,WorldPosition pos)
    {
        var n=Items.Read(id)?.GenericSlots??0;
        var d=World.Position(id)?.DistanceTo(pos)??0;
        return $"Magic Chest  #{id.Value}   /   {n} vakken   /   {d:F1} m";
    }
    static string? CustomName(EntityId id){
        try {
            var name=Items.ContainerName(id);
            if(string.IsNullOrWhiteSpace(name))return null;
            var clean=new string(name.Where(c=>!char.IsControl(c)).Take(80).ToArray()).Trim().Replace("##","＃＃");
            return clean.Length==0?null:clean;
        }catch{return null;}
    }
    void Handle(ActionRequest q,NetContext ctx)
    {
        bool committed=false;
        try {
            var p=Players.Find(ctx.Sender.Player);
            if(p==null || p.State!=PlayerState.InGame || p.AccountId==0 || p.AccountId!=ctx.Sender.AccountId || p.SteamId==0) {
                ctx.Reply(new View(q.Sequence,"Wacht tot je karakter en Steam-account geladen zijn."));return;
            }
            long now=Environment.TickCount64;
            if(cooldown.TryGetValue(p.Entity,out long due) && now<due) return;
            cooldown[p.Entity]=now+80;
            if(!InventoryAccess(p)){ctx.Reply(new View(q.Sequence,"Je servergroep geeft geen toegang tot inventarissen."));return;}
            if(!Ready()){ctx.Reply(new View(q.Sequence,status==""?"HW2 Storage is not ready.":status));return;}
            if(q.Command=="look") Log.Info($"V4 F8 / antwoord voor speler {p.Entity}");
            var result=Execute(q,p,ctx.Sender,ref committed);
            if(result!=null) ctx.Reply(result);
        } catch(Exception e) {
            Report(e);
            if(committed)Fault(e);
            ctx.Reply(new View(q.Sequence,committed?"HW2 Change saved. Refresh before continuing. Storage checks are restarting.":"Actie niet bevestigd. Controleer de kist opnieuw. Zie het serverlogboek."));
        }
    }
    View? Execute(ActionRequest q,Player p,NetPeer peer,ref bool committed)
    {
        View Error(string message)=>new(q.Sequence,message);
        if(p.Position is not {} pos || Bases.Of(p.Entity) is not {} zone) return Error("Ga binnen je basis naast een Magic Chest staan.");
        Ticket? t=null;
        if(q.Command!="look" && (!tickets.Remove(p.Entity,out t) || t.Id!=q.Ticket || t.User!=p.SteamId ||
           Environment.TickCount64>t.Expires || !t.Chest.IsAlive))return Error("Je selectie is verlopen. Kies de kist opnieuw.");
        // Older clients send look with value zero. Never present them with station controls.
        bool stations=t?.Stations??q.Value==2;
        bool modern=t?.Modern??q.Row==3;
        var found=stations ? NearbyStations(pos,zone).ToHashSet() : [];
        var nearby=Chests(zone).Concat(found).Where(id=>World.Position(id) is {} at && at.DistanceTo(pos)<=Range)
            .OrderBy(id=>World.Position(id)?.DistanceTo(pos)).ThenBy(id=>id.Value).ToList();
        if(nearby.Count==0)return Error("Geen Magic Chest binnen 4 meter. Plaats een magische kist binnen je vlamaltaar.");
        EntityId chest=nearby[0];
        if(t==null && modern && q.Command=="look" && q.Ticket=="" && focus.TryGetValue(p.Entity,out var recent)
           && recent.Until>=Environment.TickCount64 && recent.Obj.IsAlive && nearby.Contains(recent.Obj.Id))
            chest=recent.Obj.Id;
        if(t!=null){
            if(!nearby.Contains(t.Chest.Id))return Error("Je selectie is verlopen. Kies de kist opnieuw.");
            chest=t.Chest.Id;
            if(q.Command=="next"){
                var stable=nearby.OrderBy(i=>i.Value).ToList();
                chest=stable[(stable.IndexOf(chest)+1)%stable.Count];
            }
        }
        if(found.Contains(chest))return StationAction(q,p,peer,zone,chest,t,nearby.Count>1,modern,ref committed);
        if(!EntityData.IsPersistent(chest)) return Error("Kiln kan deze kist nog niet blijvend herkennen. Probeer het opnieuw.");
        if(Items.Read(chest) is not {Initialized:true} inv) return Error("De inhoud wordt geladen. Probeer het opnieuw.");
        var a=Read(chest);
        if(t!=null && q.Command!="next" && t.Revision!=(a?.Revision??""))
            return Error("De rechten zijn ondertussen gewijzigd. Haal de actuele rechten op.");
        if((q.Command is "claim" or "set" or "release") && Busy(chest))
            return Error("HW2 Transfer pending. Wait for it to finish and refresh.");
        var msg="";
        switch(q.Command){
            case "look":case "next":case "refresh":break;
            case "claim":
                if(t==null || !Matches(t.Contents,Snapshot(inv)))return Error("HW2 Contents changed. Check the chest again.");
                bool confirmed=modern && q.Value==1 && t!=null && inv.UsedSlots>0 && Matches(t.Contents,Snapshot(inv));
                if(inv.UsedSlots>0 && !confirmed)return Error("HW2 Check this chest again and confirm that you want to keep its contents private.");
                if(!Access.MayClaim(p.SteamId,Builder(p,zone),inv.UsedSlots,a!=null,confirmed)) return Error("Claimen mag alleen bij een lege, vrije kist met bouwrechten.");
                var created=Access.Claim(p.SteamId,Label(p.Name),true,inv.UsedSlots,false,confirmed);
                Store(chest,null,created);committed=true;a=created;msg="Deze kist is nu privé.";break;
            case "set":
                if(a==null || a.Owner!=p.SteamId || t==null || q.Row<0 || q.Row>=t.Rows.Length || q.Value<0 || q.Value>7)
                    return Error("Alleen de eigenaar kan rechten wijzigen.");
                var target=t.Rows[q.Row];
                var guest=Players.FindBySteamId(target);
                bool present=guest!=null && guest.State==PlayerState.InGame;
                if(!present && q.Value!=0) return Error("Deze speler is vertrokken. Ververs de lijst.");
                var updated=a.Change(p.SteamId,t.Revision,target,Label(guest?.Name),(Permit)q.Value,present);
                Store(chest,a,updated);committed=true;a=updated;msg="De server heeft de rechten aangepast.";break;
            case "release":
                if(a==null || t==null || !a.MayRelease(p.SteamId,Admin(p),t.Revision)) return Error("Alleen de eigenaar of een beheerder kan deze kist vrijgeven.");
                Store(chest,a,null);committed=true;a=null;msg="De kist is weer openbaar.";break;
            case "stack":
                if(a!=null && !a.Can(p.SteamId,Permit.Stack)) return Error("Je mag hier niet stapelen.");
                if(!StackAllowed(chest,p.SteamId))return Error("HW2 Check this chest again.");
                if(Busy(chest)||BusyUser(p.SteamId)||runs.ContainsKey(p.Entity)||pending.Any(e=>e.User==p.SteamId)) return Error("Er loopt nog een opdracht.");
                pending.Add(new(Submit(p,chest,default),peer,p.SteamId,q.Sequence,Environment.TickCount64+12000));
                return null;
            default:return Error("Onbekende opdracht. Controleer de versie van Ashborne.");
        }
        if(q.Command is "claim" or "set" or "release") SyncCraft();
        var rows=new List<Choice>();
        var ids=new List<ulong>();
        bool owner=a?.Owner==p.SteamId;
        if(owner) {
            foreach(var who in Players.All.Where(x=>x.State==PlayerState.InGame && x.SteamId!=0 && x.SteamId!=p.SteamId)
                        .OrderBy(x=>x.Name).ThenBy(x=>x.Slot)) {
                if(ids.Contains(who.SteamId)) continue;
                ids.Add(who.SteamId);
                rows.Add(new($"{PlayerLabel(who.SteamId,who.Name)} · {who.Slot+1}",a!.For(who.SteamId),true));
            }
            foreach(var g in a!.Guests.Where(x=>!ids.Contains(x.Steam))) {
                ids.Add(g.Steam);rows.Add(new(PlayerLabel(g.Steam,g.Name),g.Rights,false));
            }
        }
        var ticket=new Ticket(Guid.NewGuid().ToString("N"),p.SteamId,EntityRef.Of(chest),a?.Revision??"",ids.ToArray(),Environment.TickCount64+90000,stations,modern,Snapshot(inv));
        tickets[p.Entity]=ticket;
        var claim=a==null && Access.MayClaim(p.SteamId,Builder(p,zone),inv.UsedSlots,false,modern);
        if(msg=="" && a==null && !claim) msg=inv.UsedSlots>0&&!modern?"Maak de kist eerst leeg om hem privé te maken.":"Je hebt bouwrechten nodig om deze kist privé te maken.";
        return new(q.Sequence,msg,ticket.Id,ChestName(chest,pos),a?.Name??"",claim,owner,a!=null && (owner||Admin(p)),
            a?.For(p.SteamId)??Permit.All,rows.ToArray(),nearby.Count>1,links.ContainsKey((p.Entity,p.SteamId,chest)),WithStations:found.Count>0,Filled:modern && claim && inv.UsedSlots>0,
            CustomName:modern && (a==null || a.Can(p.SteamId,Permit.Open)) ? CustomName(chest):null);
    }
    void FinishStacks()
    {
        for(int i=pending.Count-1;i>=0;i--){
            var job=pending[i];
            if(!job.Move.IsCompleted && Environment.TickCount64<=job.Deadline)continue;
            pending.RemoveAt(i);
            string message;
            if(!job.Move.IsCompleted)message="HW2 Transfer timed out. Check inventory before retrying.";
            else try {
                var r=job.Move.GetAwaiter().GetResult();
                message=r.Succeeded?(r.Done>0?$"{r.Done} voorwerpen gestapeld.":"Geen passende stapels met vrije ruimte."):"Stapelen mislukt. Controleer de kist.";
            } catch(Exception ex){ Report(ex);message="De server kon het stapelen niet bevestigen."; }
            if(Players.Find(job.Peer.Player)?.SteamId==job.User)
                channel.SendTo(job.Peer,new View(job.Seq,message,Completion:true));
        }
    }
}
