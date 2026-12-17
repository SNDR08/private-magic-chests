namespace Ashborne;

// Held only on the server. No Steam IDs are sent to clients.
internal record StationLock(ulong Owner,string Name,string Revision,bool Auto){
    internal static StationLock Claim(ulong actor,string label,bool builder){
        if(!builder||actor==0)throw new InvalidOperationException();
        return new(actor,label,Guid.NewGuid().ToString("N"),false);
    }
    internal bool Shared=>Revision=="";
    internal static StationLock Public(ulong actor)=>new(actor,"","",false);
    internal bool Matches(StationLock? live)=>Shared ? live==null : this==live;
    internal bool Owns(ulong player)=>player!=0 && player==Owner;
    internal bool CanRelease(ulong actor,bool admin)=>actor!=0 && (Owns(actor)||admin);
    internal StationLock Toggle(ulong actor,bool enabled){
        if(!Owns(actor))throw new InvalidOperationException();
        return this with { Auto=enabled, Revision=Guid.NewGuid().ToString("N") };
    }
}
internal static class StationRules {
    internal const double StepIn=2.5, StepOut=3.5;
    internal static int Radius(string? name)=>name?.ToLowerInvariant() switch {
        "prop_storage_loot_drop_station_16x16"=>16,
        "prop_storage_loot_drop_station_24x24"=>24,
        _=>0
    };
    public static bool Include(StationLock? station,ulong actor,Access? chest,int radius,double distance,bool sameBase)
        =>station?.Owns(actor)==true && (station.Shared ? chest==null : chest?.Owner==actor) && sameBase && radius is 16 or 24 && distance>=0 && distance<=radius;
    // A login, reload or toggle on top of a station must never move items. First arm outside.
    public static bool Enter(ref bool armed,double distance){
        if(distance>=StepOut && double.IsFinite(distance))armed=true;
        if(!armed||!(distance>=0 && distance<=StepIn))return false;
        armed=false;
        return true;
    }
}
