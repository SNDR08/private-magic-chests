using Ashborne;
using System.Text.Json;
int count=0;
void Check(bool ok,string name){ if(!ok) throw new Exception(name); count++; }
void Reject(Action act,string name){
    try{act();}catch(InvalidOperationException){count++;return;}
    throw new Exception(name);
}
const ulong me=76561198000001001, guest=76561198000001002, stranger=76561198000001003;
foreach(var key in new ulong[]{0,me}) foreach(var build in new[]{true,false})
foreach(var used in new[]{-1,0,1}) foreach(var busy in new[]{true,false})
    Check(Access.MayClaim(key,build,used,busy)==(key!=0 && build && used==0 && !busy),"claim requirements");
var a=Access.Claim(me,"Eigenaar",true,0,false);
Check(a.For(0)==0 && a.For(me)==Permit.All && a.For(guest)==0,"identity");
for(var i=0;i<8;i++){
    var before=a;
    a=a.Change(me,a.Revision,guest,"Gast",(Permit)i,true);
    Check(a.For(me)==Permit.All && a.For(guest)==(Permit)i && a.For(stranger)==0,"matrix");
    Check(a.Openers.Contains(guest)==((i&1)!=0) && a.Openers.Contains(me),"door");
    Check(a.Can(guest,Permit.Craft)==((i&2)!=0),"craft");
    Check(a.Can(guest,Permit.Stack)==((i&4)!=0),"stack");
    Reject(()=>a.Change(me,before.Revision,guest,"Gast",0,true),"stale menu");
    Reject(()=>a.Change(guest,a.Revision,stranger,"Gast",Permit.All,true),"delegation");
    Check(a.MayRelease(me,false,a.Revision)&&!a.MayRelease(guest,false,a.Revision)&&a.MayRelease(stranger,true,a.Revision),"release");
    Check(!a.MayRelease(me,true,before.Revision)&&!a.MayRelease(0,true,a.Revision),"authentication");
}
Reject(()=>a.Change(me,a.Revision,me,"self",0,true),"owner");
Reject(()=>a.Change(me,a.Revision,0,"0",Permit.All,true),"missing steam");
Reject(()=>a.Change(me,a.Revision,guest,"x",(Permit)8,true),"overflow");
Reject(()=>a.Change(me,a.Revision,guest,"x",(Permit)(-1),true),"negative");
Reject(()=>a.Change(me,a.Revision,guest,"offline",Permit.All,false),"offline");
string json=JsonSerializer.Serialize(a);
var b=JsonSerializer.Deserialize<Access>(json)!;
Check(b.Owner==me && b.For(guest)==Permit.All && b.Revision==a.Revision,"json");
var offline=b.Change(me,b.Revision,guest,"",Permit.None,false);
Check(offline.Guests.Length==0 && offline.For(guest)==Permit.None,"offline revoke");
for(ulong j=1;j<=32;j++) offline=offline.Change(me,offline.Revision,j,"Sam",Permit.Stack,true);
Reject(()=>offline.Change(me,offline.Revision,33,"Sam",Permit.All,true),"capacity");
Check(offline.Guests.Length==32 && !offline.Can(2,Permit.Open) && !offline.Can(2,Permit.Craft),"stack only");
var v=new View(1,"ok","opaque","Kist","Jij",false,true,true,Permit.All,[new("Sam",Permit.Craft,true)]);
var wire=JsonSerializer.Serialize(v);
Check(!wire.Contains("765611") && JsonSerializer.Deserialize<View>(wire)?.People?[0].Rights==Permit.Craft,"wire");
Reject(()=>StationLock.Claim(0,"",true),"unknown user");
Reject(()=>StationLock.Claim(me,"",false),"no build permission");
var station=StationLock.Claim(me,"Hero",true);
Check(!station.Auto,"manual by default");
Reject(()=>station.Toggle(guest,true),"guest toggle");
Check(!station.CanRelease(guest,false)&&station.CanRelease(guest,true)&&station.CanRelease(me,false),"release policy");
var toggle=station.Toggle(me,true);
Check(toggle.Auto&&toggle.Revision!=station.Revision,"auto revision");
Check(JsonSerializer.Deserialize<StationLock>(JsonSerializer.Serialize(toggle))==toggle,"station save");
var mine=Access.Claim(me,"Hero",true,0,false);
var their=Access.Claim(guest,"Guest",true,0,false);
their=their.Change(guest,their.Revision,me,"Hero",Permit.All,true);
foreach(int radius in new[]{0,16,24,25})foreach(double distance in new[]{0,4,12,16,16.001,23,24,24.01,double.NaN,-1})
foreach(bool same in new[]{true,false})foreach(ulong actor in new ulong[]{me,0,guest})foreach(var ch in new Access?[]{mine,their,null})
    Check(StationRules.Include(toggle,actor,ch,radius,distance,same)==(actor==me && ch==mine && same && distance>=0 && distance<=radius && (radius==16||radius==24)),"narrow targets");
bool armed=false;
Check(!StationRules.Enter(ref armed,0),"no auto on login");
Check(!StationRules.Enter(ref armed,3.5)&&armed,"arm outside");
Check(!StationRules.Enter(ref armed,2.51)&&StationRules.Enter(ref armed,2.5),"crossing");
Check(!StationRules.Enter(ref armed,1.0)&&!StationRules.Enter(ref armed,3.49)&&!StationRules.Enter(ref armed,1.0),"debounce");
Check(!StationRules.Enter(ref armed,10)&&StationRules.Enter(ref armed,1),"re-enter");
Check(StationRules.Radius("Prop_Storage_Loot_Drop_Station_16x16")==16 && StationRules.Radius("Prop_Storage_Loot_Drop_Station_24x24")==24 && StationRules.Radius("Prop_Storage_Loot_Drop_Station_16x16_copy")==0,"exact station");
Check(!wire.Contains("Station")&&JsonSerializer.Deserialize<View>(wire)?.Station==null,"legacy replies unchanged");
var extended=v with {Station=new(24,7,true,"1.7 m"),WithStations=true};
var ext=JsonSerializer.Serialize(extended);
Check(!ext.Contains("765611") && JsonSerializer.Deserialize<View>(ext)?.Station==extended.Station,"station wire");
var shared=StationLock.Public(me);
Check(shared.Matches(null)&&!shared.Matches(station)&&!station.Matches(null),"scope changes invalidate queue");
Check(StationRules.Include(shared,me,null,16,6,true)&&!StationRules.Include(shared,me,mine,16,6,true)&&!StationRules.Include(shared,me,their,16,6,true),"public only");
Check(!Access.MayClaim(me,true,1,false) && Access.MayClaim(me,true,1,false,true) && !Access.MayClaim(me,false,1,false,true) && !Access.MayClaim(me,true,1,true,true),"confirmed filled public only");
var second=Access.Claim(me,"Hero",true,3,false,true);
Check(mine.Owner==second.Owner && mine.Revision!=second.Revision,"independent private chests");
Console.WriteLine($"{count} checks passed");
