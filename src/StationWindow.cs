#pragma warning disable KILNX033
using Kiln;
namespace Ashborne;
public sealed partial class ChestMod {
    static readonly Command TakeStation=new("Make Private","station.claim",UiButtonKind.Primary,"Reserve this station for your private Magic Chests.");
    static readonly Command UseStation=new("Stack Now","station.stack",UiButtonKind.Primary,"Fill matching stacks, nearest chest first.");
    static readonly Command GiveStation=new("Release","confirm",UiButtonKind.DestructivePlain,"Let another builder claim this station. Chest access stays as it is.");
    static readonly Command FreeStation=new("Release Station","station.release",UiButtonKind.Destructive,"Turn off Auto Stack and remove the owner.");
    void Navigation(UiDraw u,View v){
        float unit=Unit(u),slack=u.Cursor.AvailHeight-93*unit;
        if(slack>0)u.Space(0,slack);
        u.Separator();u.Spacing();
        var find=v.WithStations?Find with{Hint="Select the nearest Magic Chest or station within 4 m."}:Find;
        var refresh=v.Station==null?Refresh:Refresh with{Hint="Check the station and count nearby private chests."};
        var next=v.WithStations?Next with{Label="Next",Hint="Cycle through nearby Magic Chests and stations."}:Next;
        string? nav=Buttons(u,true,find,refresh,v.More?next:null);
        if(nav!=null)Ask(nav,nav=="look"?null:v);
    }
    void StationWindow(UiDraw u,View v,StationInfo station){
        Section(u,station.Radius==24?"Large Quick Stack Station":"Quick Stack Station",$"{station.Radius} m radius");
        bool free=v.Holder=="";
        string text=free?"Unclaimed":v.Manage?"Your station":"Owned by "+v.Holder;
        if(UiWidgets.Available){
            u.StateBadge(free?"Available":"Private",free?UiTone.Info:UiTone.Ok);
            if(u.LastItem.MaxX+18*Unit(u)+u.MeasureText(text+"   ·   "+station.Distance).Width<=u.Cursor.ScreenX+u.Cursor.AvailWidth)
                u.SameLine(0,14*Unit(u));
        }
        u.TextWrapped(text+"   ·   "+station.Distance);
        u.Spacing();
        if(confirm && v.Release){
            Section(u,"Release this station?");
            Note(u,"Auto Stack will stop. Your chests stay private.",Gold);
            u.Spacing();
            string? act=Buttons(u,false,Cancel,FreeStation);
            if(act=="cancel")confirm=false;
            if(act=="station.release")Ask(act,v);
            return;
        }
        string? action=null;
        if(free){
            action=Buttons(u,false,UseStation,v.Claim?TakeStation:null);
            Section(u,"Shared station");
            Note(u,v.Claim?"Make Private for personal storage.":"You need building rights to claim a station.",Soft);
            Note(u,"Fills public Magic Chests only.",Soft);
        }else if(v.Manage){
            action=Buttons(u,false,UseStation,GiveStation);
            Section(u,"My Magic Chests",station.Count==1?"1 in range":$"{station.Count} in range");
            bool active=station.Auto;
            if(UiWidgets.Available?u.Toggle("Auto Stack",ref active):u.Checkbox("Auto Stack",ref active)){
                Ask("station.auto",v,0,active?1:0);return;
            }
            Tip(u,"Only your own private chests at this base can receive items.");
            if(station.Count==0)Note(u,"No private chests in range. Refresh later.",Gold);
            else Note(u,active?"Leave 3.5 m, return within 2.5 m.":"Enable, walk 3.5 m away, then return within 2.5 m.",Soft);
        }else{
            if(v.Release)action=Buttons(u,false,GiveStation);
            Section(u,"Private storage");
            Note(u,"Only the station owner can stack here.",Soft);
        }
        if(action!=null){
            if(action=="confirm")confirm=true;
            else Ask(action,v);
            return;
        }
        Navigation(u,v);
    }
}
