using System;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
public class InventoryCheck {
    static string gm;
    public static int Main(string[] args) {
        gm=args[0];
        AppDomain.CurrentDomain.AssemblyResolve+=delegate(object sender,ResolveEventArgs evt){
            string path=Path.Combine(gm,new AssemblyName(evt.Name).Name+".dll");
            return File.Exists(path)?Assembly.LoadFrom(path):null;
        };
        try{return Run();}catch(Exception ex){Console.WriteLine(ex);return 1;}
    }
    [MethodImpl(MethodImplOptions.NoInlining)]
    static int Run(){
        StorageComponent.itemStackCount=new int[12000];
        StorageComponent.itemStackCount[1101]=100;
        // Supply a four-slot fixture without Unity's Resources loader.
        var box=(StorageComponent)System.Runtime.Serialization.FormatterServices.GetUninitializedObject(typeof(StorageComponent));
        box.grids=new StorageComponent.GRID[4];box.size=4;
        int rem,inc;
        int add=box.AddItem(1101,11,33,out rem,false);
        int got=box.TakeItem(1101,10,out inc);
        Console.WriteLine("Native StorageComponent: added {0}, took {1}, spray points {2}, remaining {3}",add,got,inc,box.GetItemCount(1101));
        if(add!=11 || got!=10 || inc!=30 || box.GetItemCount(1101)!=1)return 2;
        box.type=EStorageType.Filtered;
        box.SetFilter(2,1101);
        Console.WriteLine("Stack size {0}, filter {1}",box.grids[2].stackSize,box.grids[2].filter);
        int put=box.AddItem(1101,125,2,1,375,out rem);
        Console.WriteLine("Native filter: put {0}, grid count {1}, spray remainder {2}",put,box.grids[2].count,rem);
        foreach(var s in box.grids)Console.WriteLine("item {0} count {1} filter {2} stacksize {3} inc {4}",s.itemId,s.count,s.filter,s.stackSize,s.inc);
        if(put!=100 || box.grids[2].count!=100 || rem!=75)return 3;
        StorageComponent.itemStackCount[1001]=100;
        var bag=(StorageComponent)System.Runtime.Serialization.FormatterServices.GetUninitializedObject(typeof(StorageComponent));
        bag.grids=new StorageComponent.GRID[40];bag.size=40;
        var vault=new AE.Vault{Limit=4096};
        if(bag.AddItem(1001,60,120,out rem,false)!=60 || bag.AddItem(1001,53,106,out rem,false)!=53)return 4;
        int sent=bag.TakeItem(1001,10,out inc);
        if(vault.Put(1001,sent,inc)!=10 || vault.Get(1001)!=10 || bag.GetItemCount(1001)!=103)return 6;
        Console.WriteLine("OK native bag 113 -> 103, digitized ore 0 -> 10");
        int back=vault.Take(1001,10,out inc);
        if(bag.AddItem(1001,back,inc,out rem,false)!=10 || vault.Used!=0 || bag.GetItemCount(1001,out inc)!=113 || inc!=226)return 7;
        Console.WriteLine("OK withdrawal restores original quantity and spray");
        // More than the bag holds, and more than it can accept.
        int all=bag.TakeItem(1001,4096,out inc);
        if(all!=113 || inc!=226 || bag.GetItemCount(1001)!=0)return 11;
        var small=(StorageComponent)System.Runtime.Serialization.FormatterServices.GetUninitializedObject(typeof(StorageComponent));
        small.grids=new StorageComponent.GRID[2];small.size=2;
        if(small.AddItem(1001,250,500,out rem,false)!=200 || small.GetItemCount(1001,out inc)!=200 || inc+rem!=500)return 12;
        Console.WriteLine("OK native bag reports real amounts when emptied or overfilled");
        return RealHand();
    }
    // The vanilla UseHandItems returned 0 for a whole stack and lost it in 0.4.0 to 0.4.3.
    static int RealHand(){
        foreach(int count in new[]{1,5,100,1000})foreach(int limit in new[]{0,1,40,100,5000}){
            var player=(Player)System.Runtime.Serialization.FormatterServices.GetUninitializedObject(typeof(Player));
            player.SetHandItemId_Unsafe(1101);player.SetHandItemCount_Unsafe(count);player.SetHandItemInc_Unsafe(count*2);
            var vault=new AE.Vault{Limit=limit};
            int stored=AE.HandStore.Put(vault,player),expected=Math.Min(count,limit);
            if(stored!=expected || vault.Get(1101)!=expected || player.inhandItemCount!=count-expected ||
               vault.Bonus(1101)+player.inhandItemInc!=count*2 || (player.inhandItemCount==0)!=(player.inhandItemId==0)){
                Console.WriteLine("Hand {0}, room {1}: stored {2}, vault {3}, left {4}, id {5}",count,limit,stored,vault.Get(1101),player.inhandItemCount,player.inhandItemId);return 13;
            }
        }
        Console.WriteLine("OK native hand items reach the network completely or stay in the hand");
        return RealAssembly();
    }
    static int RealAssembly(){
        int[] made=new int[12000],consumed=new int[12000];
        var a=new AssemblerComponent[3];var router=new AE.Router();
        var net=new AE.Net{Cores=1};net.Stock.Limit=4096;net.SetCap(1101,20);net.SetCap(1201,10);
        net.Stock.Put(1001,50,0);
        var machines=new AE.Machine[3];
        for(int i=0;i<3;i++){
            int input=i<2?1001:1101,output=i<2?1101:1201;
            var p=new AE.Pattern(10+i,new[]{input},new[]{1},new[]{output},new[]{1});
            a[i]=new AssemblerComponent{id=i+1,entityId=i+1,speed=10000,speedOverride=10000,recipeId=p.Id,
                recipeType=i<2?ERecipeType.Smelt:ERecipeType.Assemble,
                served=new int[1],incServed=new int[1],needs=new int[6],produced=new int[1],
                recipeExecuteData=new RecipeExecuteData(p.In,p.Need,p.Out,p.Yield,600000,6000000,true)};
            machines[i]=new AE.Machine{Recipe=p,Served=a[i].served,Spray=a[i].incServed,Produced=a[i].produced,Buffer=AE.Machine.BufferFor(600000,10000,12)};
            router.Offer(machines[i]);
        }
        int t=0,both=0,first=0;
        for(;t<3600;t++){
            for(int i=0;i<3;i++) {
                a[i].UpdateNeeds();
                a[i].InternalUpdate(1.0f,made,consumed);
                machines[i].Running=a[i].replicating;
            }
            if(a[0].replicating && a[1].replicating && a[2].replicating)both++;
            if(t%12==0)router.Tick(net);
            if(first==0 && net.Stock.Get(1201)==10)first=t;
        }
        int left=net.Stock.Get(1001),inside=0;for(int i=0;i<2;i++)inside+=a[i].served[0]+(a[i].replicating?1:0);
        Console.WriteLine("Native factory: ten gears after {0} ticks, all three machines running {1} ticks, ore {2}+{3}, ingots {4}, gears {5}",first,both,left,inside,net.Stock.Get(1101),net.Stock.Get(1201));
        if(first==0 || first>900 || both<300 || net.Stock.Get(1101)!=20 || net.Stock.Get(1201)!=10 || made[1101]!=30 || made[1201]!=10 || left+inside!=20)return 8;
        Console.WriteLine("OK native smelters and assembler overlap and stop at their limits");
        return RealSpray();
    }
    // The vanilla assembler decides what the points are worth. Only delivery is ours.
    static int RealSpray(){
        Console.WriteLine("Extra uses by level: "+string.Join(", ",Array.ConvertAll(Cargo.incTableMilli,x=>x.ToString("0.###"))));
        AE.Sprayer.Extra=Cargo.incTableMilli;
        int[] result=new int[3];double[] speed=new double[3];
        for(int mode=0;mode<3;mode++){
            AE.Sprayer.Cans=new[]{new AE.Can{Item=1143,Level=4,Uses=60}};
            int[] made=new int[12000],used=new int[12000];
            var net=new AE.Net{Cores=1};net.Stock.Limit=100000;net.SetCap(1201,100000);net.Stock.Put(1101,400,0);if(mode>0)net.Stock.Put(1143,50,0);
            var a=new AssemblerComponent{id=1,entityId=1,speed=10000,speedOverride=10000,recipeId=7,recipeType=ERecipeType.Assemble,forceAccMode=mode==2,
                served=new int[1],incServed=new int[1],needs=new int[6],produced=new int[1],recipeExecuteData=new RecipeExecuteData(new[]{1101},new[]{1},new[]{1201},new[]{1},600000,6000000,true)};
            var m=new AE.Machine{Recipe=new AE.Pattern(7,new[]{1101},new[]{1},new[]{1201},new[]{1}),Served=a.served,Spray=a.incServed,Produced=a.produced,Buffer=4,Coat=true,Productive=true};
            var router=new AE.Router();router.Offer(m);int t=0;double pace=0,extra=0;
            for(;t<60000 && (used[1101]<400 || a.replicating);t++){a.UpdateNeeds();a.InternalUpdate(1f,made,used);m.Running=a.replicating;if(t%12==0)router.Tick(net);if(t==3000){pace=AE.Machine.PerMinute(a.speedOverride,600000);extra=AE.Machine.PerMinute(a.extraSpeed,6000000);}}
            router.Tick(net);result[mode]=net.Stock.Get(1201);speed[mode]=t;
            Console.WriteLine("Native assembler, 400 ingots, "+(mode==0?"plain":mode==1?"extra products":"production speedup")+": "+result[mode]+" gears in "+t+" ticks, proliferator used "+(mode==0?0:50-net.Stock.Get(1143)));
            double made2=result[mode]*3600.0/t;Console.WriteLine("Planned "+(pace+extra).ToString("0.#")+" per minute, native "+made2.ToString("0.#"));
            if(Math.Abs(made2/(pace+extra)-1)>.02)return 16;
            if(mode>0 && (50-net.Stock.Get(1143))*60-net.Sprayer.Left(1143)!=400)return 14;
        }
        AE.Sprayer.Cans=new AE.Can[0];
        if(result[0]!=400 || result[1]<495 || result[1]>501 || result[2]!=400 || speed[2]>speed[0]*0.6)return 15;
        Console.WriteLine("OK native assembler turns network spray into extra products or speed");
        return RealLabs(new int[12000],new int[12000]);
    }
    // Burning matrices needs the live database. The vanilla refill threshold still
    // shows the unit a research lab counts in and that our reserve stays below it.
    static int RealResearch(int[] consumed){
        LabComponent.matrixPoints=new[]{10,0,0,0,0,0};
        LabComponent.matrixIds=new[]{6001,6002,6003,6004,6005,6006};
        var lab=new LabComponent{id=1,entityId=1,researchMode=true,techId=1,speed=1,speedOverride=1,
            matrixServed=new int[6],matrixIncServed=new int[6],needs=new int[6]};
        int full=0;
        for(int points=0;points<200*AE.LabFeed.Unit && full==0;points+=100){
            lab.matrixServed[0]=points;lab.UpdateNeedsResearch();
            if(lab.needs[0]!=6001)full=points;
        }
        Console.WriteLine("Native research lab stops asking at {0} points, network reserve {1}",full,AE.LabFeed.Hold*AE.LabFeed.Unit);
        if(full==0 || full%AE.LabFeed.Unit!=0 || full<AE.LabFeed.Hold*AE.LabFeed.Unit)return 10;
        Console.WriteLine("OK matrix unit matches the native research lab");
        return 0;
    }
    static int RealLabs(int[] made,int[] consumed){
        // Two stacked labs building a matrix, each fed directly.
        var net=new AE.Net{Cores=1};net.Stock.Limit=4096;net.SetCap(6001,12);net.Stock.Put(1301,100,0);net.Stock.Put(1202,100,0);
        var router=new AE.Router();var pool=new LabComponent[4];
        var p=new AE.Pattern(9,new[]{1202,1301},new[]{1,1},new[]{6001},new[]{1});
        var machines=new AE.Machine[3];
        for(int i=1;i<3;i++){
            pool[i]=new LabComponent{id=i,entityId=i,nextLabId=i==1?2:0,speed=10000,speedOverride=10000,recipeId=9,
                served=new int[2],incServed=new int[2],needs=new int[6],produced=new int[1],
                recipeExecuteData=new RecipeExecuteData(p.In,p.Need,p.Out,p.Yield,1800000,18000000,true)};
            machines[i]=new AE.Machine{Recipe=p,Buffer=4};
        }
        for(int t=0;t<6000;t++){
            for(int i=1;i<3;i++){pool[i].UpdateNeedsAssemble();pool[i].InternalUpdateAssemble(1f,made,consumed);}
            for(int i=1;i<3;i++)pool[i].UpdateOutputToNext(pool);
            if(t%12!=0)continue;
            router.ResetView();
            for(int i=1;i<3;i++){
                machines[i].Served=pool[i].served;machines[i].Spray=pool[i].incServed;machines[i].Produced=pool[i].produced;machines[i].Running=pool[i].replicating;
                router.Offer(machines[i]);
            }
            router.Tick(net);
        }
        int coil=net.Stock.Get(1202),got=net.Stock.Get(6001);
        for(int i=1;i<3;i++){coil+=pool[i].served[0]+(pool[i].replicating?1:0);got+=pool[i].produced[0];}
        Console.WriteLine("Native lab stack: matrices {0}, coils accounted {1}",got,coil);
        if(net.Stock.Get(6001)!=12 || coil+got!=100)return 9;
        Console.WriteLine("OK stacked native labs conserve parts and stop at the matrix limit");
        return RealResearch(consumed);
    }
}
