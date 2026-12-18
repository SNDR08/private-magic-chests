#pragma warning disable KILNX033 // Kiln 33.8's game-look widget set
using Kiln;
namespace Ashborne;

public sealed partial class ChestMod
{
    UiWindow? window;
    KeyListener? closeKey;
    void CloseMenu(){
        window!.Open=false;
        confirm=false;
    }
    static readonly Color Gold=new(255,215,146), Sea=new(148,229,209), Soft=new(218,222,235);
    static readonly (Permit Flag,string Label,string Hint)[] Rights={
        (Permit.Open,"Open","View the contents and move items by hand."),
        (Permit.Craft,"Craft","Use materials from this chest when crafting at this base."),
        (Permit.Stack,"Stack","Add matching items from your backpack to existing stacks.")
    };
    int sequence;
    volatile View? view;
    long sent, lastAction;
    bool confirm;
    int selected;
    string? selection;
    string? lastTicket;
    string[] names=[], keys=[];
    (string Title,string Detail) heading;
    void SetupWindow()
    {
        window=Ui.Window("Chest Access",Draw,new UiWindowOptions{
            Style=UiStyle.Game, StartOpen=false, Interactive=true, Width=752, Height=568,
            PlacementId="hearthward.chest.access",Position=(.5f,.5f),FirstUsePivot=(.5f,.5f),
            Backdrop=true,TitleMark=UiTitleMark.OwnerIcon,RememberPlacement=true
        });
        var binding=KeyBindings.Register("ashborne.chest","F8",()=>{
            window.Toggle();
            if(window.Open)Ask("look",null,3);
        },"Chest Access","Private Magic Chests (No More Communism)");
        closeKey=KeyInput.Listen(p=>{
            if(!p.Down || p.Repeat || p.Owned || p.VirtualKey!=0x1B || !window.Open || Ui.MenuOpen)return false;
            CloseMenu();
            closeKey?.Disown(p.VirtualKey,p.Controller);
            return true;
        },KeyListenFlags.Own);
        channel.Ready+=peer=>{
            if(!peer.IsServer)return;
            var key=binding.KeyboardKey;
            Hud.Toast(key.IsNone?"Private Magic Chests (No More Communism)   ·   Ready":$"Private Magic Chests (No More Communism)   ·   {key}",ToastKind.Success);
        };
    }
    static bool ToastResult(View v,int current,bool open)=>v.Completion && (v.Sequence!=current||!open);
    void Receive(View v)
    {
        if(v.Sequence==-3 && v.Message.StartsWith("HW2 ",StringComparison.Ordinal)){
            Hud.Toast(Copy.Message(v.Message),ToastKind.Info);return;
        }
        if(ToastResult(v,Volatile.Read(ref sequence),window?.Open==true))
            Hud.Toast(Copy.Message(v.Message),ToastKind.Info);
        if(v.Sequence==Volatile.Read(ref sequence))view=v with {Message=Copy.Message(v.Message)};
    }
    void Ask(string op,View? current,int row=0,int value=0)
    {
        long now=Environment.TickCount64;
        if(op!="look" && now-lastAction<130)return;
        lastAction=now;
        confirm=false;
        if(op is "look" or "next"){selected=0;selection=null;}
        int n=Interlocked.Increment(ref sequence);
        sent=now;view=null;
        if(!channel.SendToServer(new ActionRequest(n,op,op=="look" && row!=3?"nearest":current?.Ticket??"",op=="look"?3:row,op=="look"?2:value)))
            view=new(n,Copy.Wait);
    }

    // Widths are widget units. Cursors, text measurements and SameLine gaps are screen pixels.
    static float Unit(UiDraw u)=>u.Scale>0?u.Scale:1f;
    static float Measure(UiDraw u,string s,GameTextStyle style,float size=0){
        var px=u.MeasureStyledText(s,style,size).Width;
        return px>0?px:u.MeasureText(s).Width;
    }
    static void Note(UiDraw u,string text,Color color){
        using var tint=u.PushColor(UiColorSlot.Text,color);
        u.TextWrapped(text);
    }
    static void Section(UiDraw u,string label,string detail=""){
        float width=u.Cursor.AvailWidth;
        if(!UiWidgets.Available || Measure(u,label,GameTextStyle.UiCaption)+4*Unit(u)>width){
            u.Separator();Note(u,label,Gold);
            if(detail!="")Note(u,detail,Soft);
            return;
        }
        bool split=detail!="" && Measure(u,label,GameTextStyle.UiCaption)+Measure(u,detail,GameTextStyle.UiSecondary,17)+50*Unit(u)>width;
        u.SectionDivider(label,split||detail==""?null:detail);
        if(split)Note(u,detail,Soft);
    }
    static void Tip(UiDraw u,string hint){
        if(UiWidgets.Available)u.InfoTip(hint);
        else if(u.ItemHovered)u.Tooltip(hint);
    }
    readonly record struct Command(string Label,string Op,UiButtonKind Kind,string Hint);
    static readonly Command Private=new("Make Private","claim",UiButtonKind.Primary,"Claim this chest and choose who may use it.");
    static readonly Command Stack=new("Quick Stack","stack",UiButtonKind.Primary,"Fill matching stacks from your backpack.");
    static readonly Command Share=new("Share Chest","confirm",UiButtonKind.DestructivePlain,"Return this chest to the whole base. You will be asked to confirm.");
    static readonly Command Find=new("Find Nearest","look",UiButtonKind.Secondary,"Select the nearest Magic Chest or station within 4 m.");
    static readonly Command Refresh=new("Refresh","refresh",UiButtonKind.Secondary,"Check this chest and update the player list.");
    static readonly Command Next=new("Next Chest","next",UiButtonKind.Secondary,"Select the next Magic Chest within 4 m.");
    static readonly Command Cancel=new("Cancel","cancel",UiButtonKind.Secondary,"Keep the current owner.");
    static readonly Command Release=new("Make Public","release",UiButtonKind.Destructive,"Remove all private permissions from this chest.");
    // Layout by measured label, never by fixed height. Narrow columns become separate full-width rows.
    static string? Buttons(UiDraw u,bool small,Command a,Command? b=null,Command? c=null){
        float unit=Unit(u),gap=16*unit, available=u.Cursor.AvailWidth;
        int count=c.HasValue?3:b.HasValue?2:1;
        float px=MathF.Floor((available-gap*(count-1)-3)/count);
        bool across=UiWidgets.Available && count>1;
        if(small && c.HasValue && (Measure(u,a.Label,GameTextStyle.UiButton)+46*unit>px ||
           Measure(u,c.Value.Label,GameTextStyle.UiButton)+46*unit>px)){
            a=a with {Label="Nearest"};
            c=c.Value with {Label="Next"};
        }
        for(int i=0;i<count && across;i++){
            var cmd=i==0?a:i==1?b!.Value:c!.Value;
            if(Measure(u,cmd.Label,GameTextStyle.UiButton)+46*unit>px)across=false;
        }
        for(int i=0;i<count;i++){
            var cmd=i==0?a:i==1?b!.Value:c!.Value;
            if(i>0 && across)u.SameLine(0,gap);
            bool clicked;
            if(UiWidgets.Available){
                var label=cmd.Label;
                var m=u.MeasureStyledText(label,GameTextStyle.UiButton);
                bool compact=small && m.Height<=28*unit;
                if(m.Width+12*unit>u.Cursor.AvailWidth && label.Contains(' ')){
                    // Use Dear ImGui's measured multiline control if a player makes the panel exceptionally narrow.
                    clicked=u.Button(label.Replace(' ','\n'));
                }else clicked=u.ActionButton(label,cmd.Kind,new UiWidgetOptions{
                    Width=across && i<count-1?px/unit:-1, Compact=compact
                });
            } else clicked=u.Button(cmd.Label);
            if(clicked)return cmd.Op;
            Tip(u,cmd.Hint);
        }
        return null;
    }
    static void Status(UiDraw u,View v){
        bool open=v.Holder=="";
        string text=open?"Shared with everyone at this base.":v.Manage?"You own this chest.":"Owned by "+v.Holder;
        string badge=open?"Public":"Private";
        if(UiWidgets.Available){
            u.StateBadge(badge,open?UiTone.Info:UiTone.Ok);
            if(u.LastItem.MaxX+16*Unit(u)+u.MeasureText(text).Width<=u.Cursor.ScreenX+u.Cursor.AvailWidth)
                u.SameLine(0,14*Unit(u));
            u.TextWrapped(text);
        } else u.TextWrapped(badge+"   ·   "+text);
    }
    static string Blocked(Permit right)=>right switch { Permit.Open=>"Can’t open",Permit.Craft=>"Can’t craft",_=>"Can’t stack" };
    static void RightsRow(UiDraw u,View v,int index,Action<int>? changed){
        bool edit=changed!=null;
        Permit rights=edit?v.People![index].Rights:v.Mine;
        float unit=Unit(u),width=u.Cursor.AvailWidth;
        float step=MathF.Floor(width/3),left=u.Cursor.X;
        bool across=UiWidgets.Available;
        foreach(var r in Rights){
            var label=edit||rights.HasFlag(r.Flag)?r.Label:Blocked(r.Flag);
            if((edit?Measure(u,label,GameTextStyle.UiControl)+82*unit:Measure(u,label,GameTextStyle.UiSecondary,17)+54*unit)>step)across=false;
        }
        using var scope=u.Id(edit?"guest"+index:"mine");
        for(int i=0;i<Rights.Length;i++){
            var r=Rights[i];
            bool on=rights.HasFlag(r.Flag);
            if(across && i>0)u.SameLine(left+step*i,0);
            if(edit){
                bool click=UiWidgets.Available?u.Toggle(r.Label,ref on):u.Checkbox(r.Label,ref on);
                if(click){changed!((int)(on?rights|r.Flag:rights&~r.Flag));return;}
            }else if(UiWidgets.Available)u.StateBadge(on?r.Label:Blocked(r.Flag),on?UiTone.Ok:UiTone.Bad);
            else u.TextWrapped(r.Label+(on?" allowed":" denied"));
            Tip(u,r.Hint);
        }
    }
    void Bind(View v){
        if(v.Ticket==lastTicket)return;
        lastTicket=v.Ticket;
        heading=Copy.Header(v.Chest);
        if(!string.IsNullOrWhiteSpace(v.CustomName)){
            var id=heading.Title.Replace("Magic Chest  ","");
            heading=(v.CustomName,id+"   ·   "+heading.Detail);
        }
        var people=v.People??[];
        keys=people.Select(p=>(p.Online?"+":"-")+p.Name).ToArray();
        // Keep server slots in the identity. Show them only to tell identically named players apart.
        string DisplayName(Choice p){
            int pos=p.Name.LastIndexOf(" · ",StringComparison.Ordinal);
            return p.Online && pos>0 && int.TryParse(p.Name[(pos+3)..],out _)?p.Name[..pos]:p.Name;
        }
        var plain=people.Select(DisplayName).ToArray();
        names=people.Select((p,i)=>{
            if(!p.Online)return p.Name+"   (offline)";
            return plain.Count(n=>n==plain[i])>1?p.Name:plain[i];
        }).ToArray();
        if(selection!=null && (selected>=names.Length || keys[selected]!=selection))
            selected=Array.IndexOf(keys,selection);
        selected=Math.Max(0,selected);
        if(selected>=names.Length)selected=0;
        selection=names.Length==0?null:keys[selected];
    }
    void PlayerAccess(UiDraw u,View v){
        var people=v.People??[];
        Section(u,"Player Access",people.Length==0?"":"Saves automatically");
        if(people.Length==0){
            u.TextWrapped("You have full access. Refresh when a friend joins.");
            return;
        }
        if(UiWidgets.Available){
            if(u.Dropdown("##player",ref selected,names,new UiWidgetOptions{Width=-1})){
                selected=Math.Clamp(selected,0,names.Length-1);
                selection=keys[selected];
            }
            Tip(u,names[selected]);
        }else{
            u.TextWrapped(names[selected]);
            if(people.Length>1 && u.Button("Next Player")){selected=(selected+1)%people.Length;selection=keys[selected];}
        }
        int index=selected;
        if(!people[index].Online){
            if(Buttons(u,true,new("Revoke Access","revoke",UiButtonKind.DestructivePlain,"Remove this offline player's permissions."))!=null)
                Ask("set",v,index,0);
            return;
        }
        RightsRow(u,v,index,x=>Ask("set",v,index,x));
    }
    void Draw(UiDraw u)
    {
        if(window?.Open==true && !Ui.MenuOpen && closeKey?.Ok!=true && u.KeyPressed(UiKey.Escape,claim:true)){
            CloseMenu();return;
        }
        var v=view;
        if(v==null && Environment.TickCount64-sent<5500){
            Section(u,"Magic Chest");Note(u,"Checking access…",Soft);return;
        }
        if(v==null || v.Ticket=="" || !channel.ReachesServer){
            bool stackResult=v?.Message is {} s && (s.StartsWith("Moved ",StringComparison.Ordinal) || s.StartsWith("Added ",StringComparison.Ordinal) ||
                s.StartsWith("No matching ",StringComparison.Ordinal) || s.StartsWith("Quick Stack",StringComparison.Ordinal));
            float space=u.Cursor.AvailHeight-218*Unit(u);
            if(space>0)u.Space(0,space*.39f);
            Section(u,stackResult?"Quick Stack":"Chest Access");
            u.TextWrapped(v==null?Copy.Timeout:v.Ticket!=""?Copy.Lost:v.Message==""?Copy.Unknown:v.Message);
            u.Spacing();
            if(Buttons(u,false,Find with {Kind=UiButtonKind.Primary})!=null)Ask("look",null);
            return;
        }
        if(v.Station is {} station){StationWindow(u,v,station);return;}
        Bind(v);
        string shown=heading.Title;
        if(!string.IsNullOrEmpty(v.CustomName)){
            var maxWidth=MathF.Max(70*Unit(u),u.Cursor.AvailWidth-Measure(u,heading.Detail,GameTextStyle.UiSecondary,17)-60*Unit(u));
            int length=shown.Length;
            while(length>1 && Measure(u,shown,GameTextStyle.UiCaption)>maxWidth){
                length--;
                if(length>1 && char.IsHighSurrogate(heading.Title[length-1]))length--;
                shown=heading.Title[..length]+"…";
            }
        }
        Section(u,shown,heading.Detail);
        if(shown!=heading.Title && u.ItemHovered)u.Tooltip(heading.Title);
        Status(u,v);
        u.Spacing();
        if(confirm && v.Claim && v.Filled){
            Section(u,"Keep these items private?");
            Note(u,"The chest and its contents will become private. Others will lose access until you share it.",Gold);
            u.Spacing();
            switch(Buttons(u,false,Cancel,new Command("Confirm Private","yes",UiButtonKind.Primary,"Keep every item in this chest."))){
                case "yes":Ask("claim",v,0,1);break;
                case "cancel":confirm=false;break;
            }
            return;
        }
        if(confirm && v.Release){
            float center=u.Cursor.AvailHeight-244*Unit(u);
            if(center>0)u.Space(0,center*.32f);
            Section(u,"Make this chest public?");
            Note(u,"Everyone at this base will be able to use the contents. This removes all individual permissions.",Gold);
            u.Spacing();
            switch(Buttons(u,false,Cancel,Release)){
                case "release":Ask("release",v);break;
                case "cancel":confirm=false;break;
            }
            return;
        }
        bool stack=v.Mine.HasFlag(Permit.Stack);
        string? command=null;
        if(v.Claim)command=Buttons(u,false,Private,stack?Stack with {Kind=UiButtonKind.Secondary}:null);
        else if(stack)command=Buttons(u,false,Stack,v.Release?Share:null);
        else if(v.Release)command=Buttons(u,false,Share);
        if(command!=null){
            if(command=="confirm" || command=="claim" && v.Filled)confirm=true;
            else Ask(command,v);
            return;
        }
        if(v.Manage)PlayerAccess(u,v);
        else{
            Section(u,"Your Access");
            RightsRow(u,v,0,null);
        }
        if(!ReferenceEquals(v,view))return;
        bool pending=v.Mine.HasFlag(Permit.Craft) && !v.Linked;
        if(pending)Note(u,"Crafting link pending. Refresh shortly.",Gold);
        if(v.Message!="")Note(u,v.Message,Soft);
        else if(!pending){
            if(v.Manage)Note(u,"Share this chest to upgrade or dismantle it.",Soft);
            else{
                u.Spacing();
                const string stackHelp="Quick Stack adds matching items from your backpack.";
                bool large=u.MeasureText(stackHelp).Width>u.Cursor.AvailWidth-12*Unit(u);
                if(v.Claim)Note(u,large?"Make it private to choose who has access.":"Make this chest private to choose who can use it.",Soft);
                else if(v.Mine==Permit.None)Note(u,"Ask the owner to grant you access.",Soft);
                else if(v.Mine==Permit.All)Note(u,"You have full access to this chest.",Soft);
                else if(v.Mine.HasFlag(Permit.Craft))Note(u,"Craft with these materials at this base.",Soft);
                else if(v.Mine.HasFlag(Permit.Open))Note(u,"Open the chest to move items by hand.",Soft);
                if(stack)Note(u,large?"Quick Stack fills matching stacks.":stackHelp,Soft);
            }
        }
        // Keep navigation within reach. If the contents grow, allow the frame to scroll normally.
        Navigation(u,v);
    }
}
