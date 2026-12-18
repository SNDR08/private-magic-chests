using Kiln;
namespace Ashborne;
public sealed partial class ChestMod {
    readonly Dictionary<EntityId,(EntityRef Obj,long Until)> focus=[];
    readonly Dictionary<EntityId,(EntityId Station,long Until)> lastUse=[];

    void OnInteract(InteractEvent e){
        if(e.Canceled || e.DeniedByObject!=0 || e.DeniedByZone!=0)return;
        try{
            if(!Allowed(e.Host,e.Guest,Permit.Open)){e.Cancel();return;}
            if(IsMagic(e.Host)){
                focus[e.Guest]=(EntityRef.Of(e.Host),Environment.TickCount64+10000);
                return;
            }
            if(StationRadius(e.Host)==0)return;
            // Keep the original action from issuing a second, unfiltered area transfer.
            e.Cancel();
            focus[e.Guest]=(EntityRef.Of(e.Host),Environment.TickCount64+10000);
            UseStationFor(e.Guest,e.Host,"interact");
        }catch(Exception ex){e.Cancel();Report(ex);}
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
