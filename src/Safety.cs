using Kiln;
namespace Ashborne;

public sealed partial class ChestMod {
    IDisposable? propWatch;
    bool covered;
    readonly HashSet<EntityId> quarantined=[];
    static Permit NativeRights(bool refill)=>refill?Permit.Open|Permit.Stack:Permit.Open;
    static bool TransferReady(bool available,bool supported,bool installed)=>available&&supported&&installed;
    static bool HooksReady(){
        if(!Capabilities.Is("items.transfer"))return false;
        var state=Items.Transfers.Status();
        return state!=null&&TransferReady(Items.Transfers.Available,state.TransferHooks,state.HooksInstalled);
    }
    bool Ready()=>covered && status=="" && Health()=="";
    bool Active(EntityId id,string revision)=>guards.TryGetValue(id,out var g) &&
        g.Revision==revision && g.Open.Active && g.Break.Active;
    bool Managed(EntityId id)=>!id.IsNone && (guards.ContainsKey(id)||quarantined.Contains(id)||IsMagic(id)||StationRadius(id)>0);
    bool Allowed(EntityId id,EntityId actor,Permit need,bool changing=false){
        if(!Managed(id))return true;
        if(changing&&Busy(id))return false;
        if(!Ready() || !EntityData.IsPersistent(id) || Players.Find(actor) is not {} p || !InventoryAccess(p))return false;
        if(StationRadius(id)>0){
            var station=ReadStation(id);
            return station==null ? !guards.ContainsKey(id) : !changing && Active(id,station.Revision)&&station.Owns(p.SteamId);
        }
        if(!IsMagic(id))return false;
        var a=Read(id);
        return a==null ? !guards.ContainsKey(id) : !changing && Active(id,a.Revision)&&a.Can(p.SteamId,need);
    }
    void RegisterSafety(){
        propWatch=Gameplay.WatchEntities(EntityCategories.Default|EntityCategories.Prop);
        // Activate Kiln's native transfer hooks even before the first private chest.
        Events.On<InventoryTransferEvent>(e=>{ if(e.Canceled && e.ByMod)Log.Warn("PMC transfer refused."); });
        Events.On<EntityJoinLevelEvent>(e=>{
            try{
                if(!Magic.Contains(e.TemplateName??"") && StationRules.Radius(e.TemplateName)==0)return;
                // This notification is post-creation. Never cancel it (that would delete the entity).
                covered=false;
                Quarantine(e.Entity);
            }catch(Exception ex){Fault(ex);}
        });
        Events.On<LootEvent>(e=>{
            try{if(!Allowed(e.Host,e.Guest,Permit.Open))e.Cancel();}
            catch(Exception ex){e.Cancel();Report(ex);}
        });
        Events.On<ContainerTransferEvent>(e=>{
            try{if(!Allowed(e.From,e.Player,Permit.Open)||!Allowed(e.To,e.Player,Permit.Open))e.Cancel();}
            catch(Exception ex){e.Cancel();Report(ex);}
        });
        Events.On<ContainerActionEvent>(e=>{
            try{if(!Allowed(e.Container,e.Player,Permit.Open,e.Action==ContainerActionKind.Upgrade) ||
                   (Managed(e.Container)&&e.Action==ContainerActionKind.AreaDeposit))e.Cancel();}
            catch(Exception ex){e.Cancel();Report(ex);}
        });
        Events.On<CraftEvent>(e=>{
            if(!e.ByPlayer)return;
            try{
                if(!Ready()){e.Cancel();DropLinks();return;}
                // Last cancellable managed request. The worker payment itself has no managed callback.
                SyncCraft();
                if(Players.Find(e.Operator) is not {} actor || !InventoryAccess(actor)){
                    if(links.Keys.Any(k=>k.Player==e.Operator)) e.Cancel();
                    return;
                }
                var area=Bases.Of(actor.Entity);
                foreach(var k in links.Keys.Where(k=>k.Player==actor.Entity)){
                    if(area==null || k.Steam!=actor.SteamId || Bases.Of(k.Chest)?.Id!=area.Id ||
                       !Allowed(k.Chest,actor.Entity,Permit.Craft)){
                        e.Cancel();
                        DropLinks();
                        return;
                    }
                }
            }catch(Exception ex){e.Cancel();Fault(ex);}
        });
    }
    void Fault(Exception ex){
        covered=false;
        status="HW2 Storage protection unavailable. Check the server log.";
        Report(ex);
        DropLinks();
    }
    void Quarantine(EntityId id){
        DropChestLinks(id);
        quarantined.Add(id);
        GuardChest(id,new Access(0,"","!pending",[]));
    }
    static InventorySlot[] Snapshot(InventoryContents inv)=>inv.Slots.OrderBy(s=>s.Slot.Value).ToArray();
    internal static bool Matches(InventorySlot[]? original,InventorySlot[] current)=>
        original!=null && original.SequenceEqual(current);
    readonly Dictionary<ulong,string> labels=[];
    string PlayerLabel(ulong id,string name){
        if(!labels.TryGetValue(id,out var tag))labels[id]=tag=(labels.Count+1).ToString("D3");
        return Label(name)+" ["+tag+"]";
    }
    // Kiln has no cancel handle once a move has been submitted. Hold a reservation
    // until settlement, independent of the UI deadline and player lifetime.
    sealed record Flight(ulong User,EntityId Chest,EntityId Station,Task<MoveResult> Task);
    readonly List<Flight> flights=[];
    bool Busy(EntityId id)=>flights.Any(f=>!f.Task.IsCompleted && (f.Chest==id||f.Station==id));
    bool BusyUser(ulong user)=>flights.Any(f=>f.User==user&&!f.Task.IsCompleted);
    void DrainMoves(){
        flights.RemoveAll(f=>{
            if(!f.Task.IsCompleted)return false;
            if(f.Task.Exception is {} error)Report(error);
            return true;
        });
    }
    bool StackAllowed(EntityId id,ulong user)=>Ready() && IsMagic(id) && EntityData.IsPersistent(id) &&
        (Read(id) is {} a ? Active(id,a.Revision)&&a.Can(user,Permit.Stack) : !guards.ContainsKey(id));
    Task<MoveResult> Submit(Player p,EntityId id,EntityId station){
        if(!InventoryAccess(p)||!StackAllowed(id,p.SteamId)||Busy(id)||BusyUser(p.SteamId)||
           Bases.Of(p.Entity) is not {} zone||Bases.Of(id)?.Id!=zone.Id)
            throw new InvalidOperationException("Storage changed before submission.");
        var task=Items.QuickStack(p.Entity,id);
        flights.Add(new(p.SteamId,id,station,task));
        return task;
    }
}
