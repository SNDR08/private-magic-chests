#pragma warning disable KILNX031
using Kiln;
using Kiln.Registry;

namespace Ashborne;

[RegistryEntryPoints(RegistryEntryPoint.GameStart)]
public sealed partial class ChestMod : Mod
{
    const string Key="access.v4";
    const string Version="0.5.0-alpha.1";
    const double Range=4.0;
    static readonly HashSet<string> Magic=new(StringComparer.OrdinalIgnoreCase) {
        "prop_decoration_t1_storage_24_magic", "prop_decoration_t2_storage_32_magic",
        "prop_decoration_t3_storage_40_magic", "prop_decoration_t4_storage_56_magic",
        "prop_decoration_t6_storage_72_magic"
    };
    sealed record Guard(ObjectProtectionHandle Open,ObjectProtectionHandle Break,string Revision) : IDisposable {
        public void Dispose(){ Open.Dispose(); Break.Dispose(); }
    }
    readonly Dictionary<EntityId,Guard> guards=[];
    readonly Dictionary<(EntityId Player,ulong Steam,EntityId Chest),CraftSourceHandle> links=[];
    readonly Dictionary<EntityId,Ticket> tickets=[];
    readonly Dictionary<EntityId,long> cooldown=[];
    NetChannel channel=null!;
    bool server;
    bool registryApplied;
    string status="De server controleert nog de mod.";
    int ticks;
    long nextLog;

    // Run only on a dedicated host. GameStart applies before any player base builds its stock list.
    public override void OnRegistry(RegistryContext c)
    {
        if(Mods.Side!=ModSide.Server || !Registries.Available) return;
        Registries.For(c).Alter(s=>{
            foreach(var e in s.Storage.Select("game:prop_decoration_t*_storage_*_magic"))
                if(e.Id.IsGame && Magic.Contains(e.Id.Name)) e.CraftingStock=false;
        });
    }

    public override void OnLoad()
    {
        server=Mods.Side==ModSide.Server;
        channel=Network.Channel("ashborne:main","4",required:true,maxMessageBytes:16384)
            .RegisterJson<ActionRequest>((m,c)=>{if(server && m!=null) Handle(m,c);},NetDirection.ToServer)
            .RegisterJson<View>((v,c)=>{if(!server && v!=null) Receive(v);},NetDirection.ToClient);
        if(server) {
            Context.Tick.Pre += Tick;
            Events.On<InteractEvent>(OnInteract);
            Context.Tick.Post += WatchDeposits;
            Events.On<PlayerLeftEvent>(e=>Leave(e.Player.Entity));
            Events.On<PlayerClientActionEvent>(Transfer);
            Events.On<ContainerActionEvent>(e=>{
                if(e.Action==ContainerActionKind.Upgrade && guards.ContainsKey(e.Container)) e.Cancel();
            });
            Events.On<EntityLeaveLevelEvent>(e=>{
                if(guards.ContainsKey(e.Entity) || links.Keys.Any(k=>k.Chest==e.Entity)) Forget(e.Entity);
            });
        } else if(Ui.Available) { SetupWindow(); ListenForUpdates(); }
        Log.Info($"Private Magic Chests (No More Communism) r5 {Version} | {Mods.Side} | ashborne:main protocol 4 | F8={(!server && Ui.Available)}");
    }

    public override void OnUnload()
    {
        if (updateWindow != null) {
            Network.Rejected -= OnRefusal;
            Network.ServerReady -= OnWelcome;
            updateWindow.Dispose();
            updateWindow = null;
        }
        closeKey?.Dispose();
        runs.Clear();armed.Clear();stationIds.Clear();
        foreach(var g in guards.Values) g.Dispose();
        DropLinks();
        guards.Clear();
        tickets.Clear();
    }

    void Report(Exception ex)
    {
        if(Environment.TickCount64<nextLog) return;
        nextLog=Environment.TickCount64+10000;
        Log.Warn("Private Magic Chests: "+ex);
    }
    void DropLinks()
    {
        foreach(var l in links.Values) l.Dispose();
        links.Clear();
    }
    void Leave(EntityId player)
    {
        tickets.Remove(player);focus.Remove(player);lastUse.Remove(player);
        cooldown.Remove(player);
        armed.RemoveWhere(x=>x.Player==player);
        runs.Remove(player);
        foreach(var k in links.Keys.Where(k=>k.Player==player).ToArray()) {
            links[k].Dispose();
            links.Remove(k);
        }
    }
    void Forget(EntityId chest)
    {
        stationIds.Remove(chest);
        armed.RemoveWhere(x=>x.Station==chest);
        if(guards.Remove(chest,out var old)) old.Dispose();
        DropChestLinks(chest);
    }
    void DropChestLinks(EntityId chest)
    {
        foreach(var k in links.Keys.Where(k=>k.Chest==chest).ToArray()) {
            links[k].Dispose();
            links.Remove(k);
        }
    }
    void CheckRegistry()
    {
        if(!Registries.Available) { registryApplied=false;return; }
        var approved=Registries.Outcomes().Where(o=>o.Registry=="storage" && o.Field=="craftingStock" &&
            o.Won && string.IsNullOrEmpty(o.Refused) && o.Id!=null).Select(o=>o.Id!.Value.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
        registryApplied=Magic.IsSubsetOf(approved);
        if(!registryApplied) return;
        Registries.Read(s=>{
            var isolated=s.Storage.Select("game:prop_decoration_t*_storage_*_magic")
                .Where(e=>e.Id.IsGame && !e.CraftingStock).Select(e=>e.Id.Name);
            registryApplied=Magic.IsSubsetOf(isolated);
        });
    }
    string Health()
    {
        if(!Saves.WorldDataReady || !EntityData.Available) return "Wacht op de wereldopslag van Kiln.";
        if(EntityData.Waiting>0) return "Kiln koppelt de opgeslagen rechten aan de kisten.";
        if(!registryApplied) return "De server kan de Magic Chests niet afzonderen. Gebruik ze nog niet voor privéopslag.";
        if(!Spawn.WorldRunning || !World.Available || !Items.Available || !Bases.Available || !Spawn.Available)
            return "De inventaris of basis is nog niet bereikbaar.";
        if(Gameplay.Status is not { Intercept:true, BuildHooks:true } || !Capabilities.Is("gameplay.objects") ||
            !Capabilities.Is("gameplay.transfer") || !Capabilities.Is("gameplay.container_ops"))
            return "De kistbeveiliging is onvolledig. Gebruik geen privéopslag.";
        if(!Items.MovesAvailable || PlayerStates.Status?.ClientActionCancel!=true || !Capabilities.Is(Crafting.SourcesCapability))
            return "De server kan stapelen of craften nog niet per speler regelen.";
        return "";
    }
    void Tick(in TickInfo t)
    {
        try {
            ++ticks;
            if(pending.Count>0) FinishStacks();
            if(runs.Count>0) PumpStations();
            if(ticks%3==1 && status=="" && stationIds.Count>0) CheckSteps();
            if(ticks%10!=1) return;
            if(!registryApplied && ticks%50==1) CheckRegistry();
            if(ticks%3600==101) CheckRegistry();
            if(EntityData.Available && Saves.WorldDataReady) ReconcileGuards();
            string current=Health();
            if(current=="" && (status!="" || ticks%1200==1)){
                int count=Bases.All.Sum(b=>Chests(b).Length);
                Log.Info($"V4 basiscontrole | bases={Bases.All.Count} | Magic Chests={count} | gedeeld via spel=0");
            }
            if(current!=status || ticks==101) Log.Info($"V4 status | stock={(registryApplied?"5/5":"pending")} | saved={Saves.WorldDataReady} | protected={guards.Count} | {(current==""?"READY":current)}");
            status=current;
            if(status!=""){ DropLinks(); return; }
            SyncCraft();
        } catch(Exception e) {
            DropLinks();
            status="Servercontrole mislukt. Gebruik de kist nog niet voor privéopslag.";
            Report(e);
        }
    }
    static bool InventoryAccess(Player p)=>p.State==PlayerState.InGame && p.SteamId!=0 && p.PermissionsKnown && p.Can(PlayerPermissions.AccessInventories);
    static bool IsMagic(EntityId chest)=>Spawn.Inspect(chest)?.TemplateName is string name && Magic.Contains(name);
    static Access? Read(EntityId chest)
    {
        if(!EntityData.Has(chest,Key)) return null;
        if(!EntityData.TryGet<Access>(chest,Key,out var a) || a==null || a.Owner==0 || a.Guests==null)
            throw new InvalidDataException("Onleesbare kistrechten "+chest);
        return a;
    }
    void GuardChest(EntityId chest,Access a)
    {
        guards.TryGetValue(chest,out var g);
        if(g!=null && g.Open.Active && g.Break.Active && g.Revision==a.Revision) return;
        var o=new ProtectedObject{Entity=chest,Name="Private Magic Chests (No More Communism)",AllowAdmins=false,AllowedSteamIds=a.Openers.ToArray(),
            Deny=GameplayActions.Interact|GameplayActions.Loot|GameplayActions.Transfer};
        if(g!=null && g.Open.Active && g.Break.Active) {
            g.Open.Update(o);
            guards[chest]=g with { Revision=a.Revision };
            return;
        }
        var h=Gameplay.ProtectObject(o);
        try {
            var b=Gameplay.ProtectObject(new ProtectedObject{Entity=chest,Name="Private Magic Chests | Release before dismantling",AllowAdmins=false,Deny=GameplayActions.Break});
            guards[chest]=new(h,b,a.Revision);
        } catch {h.Dispose();throw;}
        g?.Dispose();
    }
    void ReconcileGuards()
    {
        var active=new HashSet<EntityId>();
        foreach(var chest in EntityData.Entities) {
            if(ReadStation(chest) is {} station){
                if(StationRadius(chest)==0)continue;
                active.Add(chest);stationIds.Add(chest);
                GuardStation(chest,station);
                continue;
            }
            if(Read(chest) is not {} a)continue;
            active.Add(chest);
            GuardChest(chest,a);
        }
        foreach(var c in guards.Keys.Where(k=>!active.Contains(k)).ToArray()) Forget(c);
    }
    void Store(EntityId chest,Access? old,Access? value)
    {
        DropChestLinks(chest);
        try {
            if(value==null) {
                if(!EntityData.Remove(chest,Key)) throw new InvalidOperationException("Vrijgeven mislukt");
                Forget(chest);
            } else {
                GuardChest(chest,value);
                EntityData.Set(chest,Key,value);
                if(Read(chest)?.Revision!=value.Revision) throw new InvalidOperationException("Opslag mislukt");
            }
        } catch {
            if(old==null){ EntityData.Remove(chest,Key); Forget(chest); }
            else { GuardChest(chest,old); EntityData.Set(chest,Key,old); }
            throw;
        }
        Log.Info($"V4 kist {chest} | {(value==null?"openbaar":old==null?"privé":"rechten aangepast")}");
    }

    // Only the server holds links. No ordinary chest, fruit tree or station is included.
    static EntityId[] Chests(BaseInfo zone)
    {
        var original=Bases.Storage(zone.Id).ToHashSet();
        var result=Bases.Chests(zone.Id).Where(IsMagic).Distinct().ToArray();
        if(result.Any(original.Contains)) throw new InvalidOperationException("Een Magic Chest staat nog in de algemene voorraad.");
        return result;
    }
    void SyncCraft()
    {
        var want=new HashSet<(EntityId Player,ulong Steam,EntityId Chest)>();
        var byBase=new Dictionary<BaseId,EntityId[]>();
        foreach(var p in Players.All) {
            if(!InventoryAccess(p) || Bases.Of(p.Entity) is not {} area) continue;
            if(!byBase.TryGetValue(area.Id,out var list)) byBase[area.Id]=list=Chests(area);
            foreach(var chest in list) {
                if(Read(chest) is {} a && !a.Can(p.SteamId,Permit.Craft)) continue;
                want.Add((p.Entity,p.SteamId,chest));
            }
        }
        foreach(var k in links.Keys.Where(k=>!want.Contains(k)).ToArray()) {
            links[k].Dispose();links.Remove(k);
        }
        foreach(var k in want) if(!links.ContainsKey(k) && Items.Read(k.Chest)?.Initialized==true)
            links[k]=Crafting.AddSource(k.Player,k.Chest);
    }
    void Transfer(PlayerClientActionEvent e)
    {
        if(!e.CanCancel || e.Name!="inventoryTransferAction" || guards.Count==0) return;
        if(Items.Transfers.ParseAction(e.Payload) is not {} m) return;
        try {
            foreach(var id in new[]{m.Source,m.Target}) {
                if(!guards.ContainsKey(id)) continue;
                var a=Read(id);
                if(!InventoryAccess(e.Player) || a==null || !a.Can(e.Player.SteamId,Permit.Open) ||
                    (m.RefillStacks && !a.Can(e.Player.SteamId,Permit.Stack))) { e.Cancel();return; }
            }
        } catch(Exception ex){e.Cancel();Report(ex);}
    }
}
