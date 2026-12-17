using Kiln;
namespace Ashborne;
public sealed partial class ChestMod {
    readonly Dictionary<EntityId,(EntityRef Obj,long Until)> focus=[];
    readonly Dictionary<EntityId,(EntityId Station,long Until)> lastUse=[];
    bool skipDepositEvents;
    void OnInteract(InteractEvent e){
        if(e.Canceled || Players.Find(e.Guest) is not {State:PlayerState.InGame} || e.DeniedByObject!=0 || e.DeniedByZone!=0)return;
        try{
            if(IsMagic(e.Host)){
                focus[e.Guest]=(EntityRef.Of(e.Host),Environment.TickCount64+10000);
                return;
            }
            if(StationRadius(e.Host)==0)return;
            // Keep the original action from issuing a second, unfiltered area transfer.
            e.Cancel();
            focus[e.Guest]=(EntityRef.Of(e.Host),Environment.TickCount64+10000);
            UseStationFor(e.Guest,e.Host,"interact");
        }catch(Exception ex){Report(ex);}
    }
    // A station use can also arrive as the game's deposit event without an offered interaction.
    void WatchDeposits(in TickInfo t){
        if(skipDepositEvents || status!="" || Players.All.Count==0)return;
        try{
            GameEvents.Each("AreaDepositEvent",ev=>{
                var actor=new EntityId(ev.Get<uint>("depositedByEntityId"));
                var station=new EntityId(ev.Get<uint>("depositTriggerPropEntityId"));
                if(!actor.IsNone && !station.IsNone && StationRadius(station)>0)
                    UseStationFor(actor,station,"deposit");
            });
        }catch(Exception ex){
            skipDepositEvents=true;
            Log.Warn("R3 area event unavailable: "+ex.Message);
        }
    }
    void Notify(EntityId actor,string text){
        channel.SendTo(actor,new View(-3,"HW2 "+text));
    }
    void UseStationFor(EntityId actor,EntityId id,string reason){
        if(Players.Find(actor) is not {} p || !InventoryAccess(p) || runs.ContainsKey(actor))return;
        if(lastUse.TryGetValue(actor,out var l) && l.Station==id && l.Until>Environment.TickCount64)return;
        if(status!=""||Health()!=""){Notify(actor,"Station not ready. Try again shortly.");return;}
        var s=ReadStation(id)??StationLock.Public(p.SteamId);
        if(!s.Owns(p.SteamId)){Notify(actor,"This is another player's private station.");return;}
        var result=StartRun(p,id,s,null,0);
        Log.Info($"R3 {reason} station={id} result={(result==""?"started":result)}");
        if(result!="")Notify(actor,result);
    }
}
