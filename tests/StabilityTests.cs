using Kiln;
namespace Ashborne;

// Compiled into this isolated console test only. Uses real Kiln value types.
public sealed partial class ChestMod {
    public static void Main(){
        int checks=0;
        void Check(bool ok,string label){
            if(!ok)throw new Exception(label);
            checks++;
        }
        var mod=new ChestMod();
        EntityId chest=new(1027),station=new(1028),player=new(1);
        Check(!mod.covered && !mod.Ready(),"startup");
        Check(!mod.Active(chest,"test"),"missing guard");
        for(int i=0;i<8;i++)Check(TransferReady((i&1)!=0,(i&2)!=0,(i&4)!=0)==(i==7),"transfer status");
        Check(NativeRights(true)==(Permit.Open|Permit.Stack),"native refill");
        Check(NativeRights(false)==Permit.Open,"manual movement");
        var slot=new InventorySlot(SlotId.Of(chest,0),new ItemId(3),4,default,0,null,default,0,false,false,false,0);
        Check(Matches([slot],[slot with {}]),"same contents");
        Check(!Matches(null,[slot]),"missing snapshot");
        Check(!Matches([slot],[slot with {Item=new ItemId(4)}]),"item swapped");
        Check(!Matches([slot],[slot with {Count=3}]),"count changed");
        Check(!Matches([slot],[slot with {ItemEntity=new EntityId(2048)}]),"gear instance");
        Check(!Matches([slot],[slot with {Slot=SlotId.Of(chest,1)}]),"slot changed");
        var a=mod.PlayerLabel(41,"Alex");
        Check(a!=mod.PlayerLabel(42,"Alex"),"name collision");
        Check(a==mod.PlayerLabel(41,"Alex"),"stable session");
        var result=new View(21,"done",Completion:true);
        Check(ToastResult(result,22,true),"navigated");
        Check(ToastResult(result,21,false),"closed");
        Check(!ToastResult(result,21,true),"no duplicate");
        Check(!ToastResult(new View(20,"old"),22,true),"discard stale view");
        var move=new TaskCompletionSource<MoveResult>();
        mod.flights.Add(new(41,chest,station,move.Task));
        Check(mod.BusyUser(41)&&mod.Busy(chest)&&mod.Busy(station),"hold pending move");
        Check(!mod.BusyUser(42)&&!mod.Busy(new EntityId(1029)),"independent user and container");
        mod.Leave(player);
        Check(mod.BusyUser(41)&&mod.Busy(chest),"logout retains reservation");
        move.SetCanceled();
        mod.DrainMoves();
        Check(!mod.BusyUser(41)&&!mod.Busy(chest)&&!mod.Busy(station)&&mod.flights.Count==0,"settlement");
        Console.WriteLine($"{checks} stability checks passed");
    }
}
