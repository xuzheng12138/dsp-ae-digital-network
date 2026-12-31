using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.Serialization;
// Runs the game's own MechaForge against HandCraft with a small recipe set.
class ForgeCheck {
    static string gm;
    [MethodImpl(MethodImplOptions.NoInlining)]
    static void Start(){ForgeRun.Run();}
    static int Main(string[] args){
        gm=args[0];
        AppDomain.CurrentDomain.AssemblyResolve+=delegate(object s,ResolveEventArgs e){string p=Path.Combine(gm,new AssemblyName(e.Name).Name+".dll");return File.Exists(p)?Assembly.LoadFrom(p):null;};
        try{Start();return 0;}catch(Exception e){Console.WriteLine(e);return 1;}
    }
}
// Kept apart so that no game type is loaded before the resolver is installed.
static class ForgeRun {
    const BindingFlags Any=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.DeclaredOnly;
    static readonly int[] Ids={1101,1104,1301,1201,2303,1106};
    static void Check(bool ok,string what){if(!ok)throw new Exception("FAILED "+what);Console.WriteLine("OK "+what);}
    static T New<T>(){return (T)FormatterServices.GetUninitializedObject(typeof(T));}
    static void Fill(object target,Type kind,object value){
        for(var t=target.GetType();t!=null;t=t.BaseType)foreach(var f in t.GetFields(Any))if(f.FieldType==kind)f.SetValue(target,value);
    }
    static RecipeProto Recipe(int id,int[] items,int[] counts,int result,int yield,bool hand){
        var p=New<RecipeProto>();p.ID=id;p.Items=items;p.ItemCounts=counts;p.Results=new[]{result};p.ResultCounts=new[]{yield};p.Handcraft=hand;p.TimeSpend=60;return p;
    }
    static ItemProto Item(int id,RecipeProto r){
        var p=New<ItemProto>();p.ID=id;p.StackSize=100;p.recipes=new List<RecipeProto>();p.handcrafts=new List<RecipeProto>();
        if(r!=null){p.recipes.Add(r);if(r.Handcraft){p.handcrafts.Add(r);p.handcraft=r;p.handcraftProductCount=r.ResultCounts[0];}}
        return p;
    }
    static void Table<T>(ProtoSet<T> set,T[] rows) where T:Proto{
        set.dataArray=rows;var map=new Dictionary<int,int>();for(int i=0;i<rows.Length;i++)map[rows[i].ID]=i;
        Fill(set,typeof(Dictionary<int,int>),map);
        typeof(UnityEngine.Object).GetField("m_CachedPtr",Any).SetValue(set,new IntPtr(1));
        foreach(var f in typeof(LDB).GetFields(BindingFlags.Static|BindingFlags.NonPublic|BindingFlags.Public))if(f.FieldType==set.GetType())f.SetValue(null,set);
    }
    static StorageComponent Bag(int size){var b=New<StorageComponent>();b.grids=new StorageComponent.GRID[size];b.size=size;return b;}
    static GameHistoryData history;
    static MechaForge Forge(StorageComponent bag){
        var player=New<Player>();Fill(player,typeof(StorageComponent),bag);
        var mecha=New<Mecha>();Fill(mecha,typeof(Player),player);
        var forge=new MechaForge();forge.Init(mecha);Fill(forge,typeof(GameHistoryData),history);return forge;
    }
    static int[] Count(AE.Vault net,StorageComponent bag){
        var n=new int[Ids.Length*2];
        for(int i=0;i<Ids.Length;i++){int inc;n[i*2]=net.Get(Ids[i])+bag.GetItemCount(Ids[i],out inc);n[i*2+1]=net.Bonus(Ids[i])+inc;}
        return n;
    }
    static bool Same(int[] a,int[] b,bool spray){for(int i=0;i<a.Length;i+=spray?1:2)if(a[i]!=b[i])return false;return true;}
    // The game's own fractionator, fed by the real router without any belt.
    static double Split(int towers,int stack,int spray,int hydrogen,int cap,int ticks,int order,out AE.Net net,out FractionatorComponent[] pool,out int[] made,out int[] used,out int most){
        net=new AE.Net{Cores=1,Spray=spray>0};net.Stock.Limit=1000000;net.Stock.Put(1120,hydrogen,0);net.SetCap(1121,cap);if(spray>0)net.Stock.Put(1143,5000,0);
        AE.Sprayer.Cans=spray>0?new[]{new AE.Can{Item=1143,Level=spray,Uses=60}}:new AE.Can[0];
        if(order>0)net.Orders.Add(new AE.Order{Item=1121,Amount=order,Left=order});
        var fluid=New<RecipeProto>();fluid.ID=115;fluid.Items=new[]{1120};fluid.ItemCounts=new[]{100};fluid.Results=new[]{1121};fluid.ResultCounts=new[]{1};RecipeProto.fractionatorRecipes=new[]{fluid};
        var signs=new SignData[8];pool=new FractionatorComponent[towers];var ms=new AE.Machine[towers];var pat=new AE.Pattern(-1120,new[]{1120},new[]{1},new[]{1121},new[]{1});
        for(int i=0;i<towers;i++){
            pool[i]=new FractionatorComponent{id=i+1,entityId=1,pcId=1,fluidInputMax=40,fluidOutputMax=20,productOutputMax=20,seed=(uint)(77+i)};pool[i].SetRecipe(1120,signs);
            if(pool[i].fluidId!=1120 || pool[i].productId!=1121 || Math.Abs(pool[i].produceProb-.01f)>1e-6)throw new Exception("native recipe "+pool[i].fluidId+" "+pool[i].productId+" "+pool[i].produceProb);
            ms[i]=new AE.Machine{Loop=true,Productive=true,Coat=spray>0,Recipe=pat,Served=new int[1],Spray=new int[1],Produced=new int[1],Buffer=AE.Fraction.Belt*stack};
        }
        var router=new AE.Router();var site=New<PlanetFactory>();made=new int[12000];used=new int[12000];most=0;double plan=0;
        for(int t=0;t<ticks;t++){
            for(int i=0;i<towers;i++)pool[i].InternalUpdate(site,1f,signs,made,used);
            for(int i=0;i<towers;i++)if(ms[i].Flow)AE.Fraction.Turn(ref pool[i],stack);
            if(t%12!=0)continue;
            router.ResetView();for(int i=0;i<towers;i++){
                // The game forgets the fluid of an empty machine. The plugin sets it again on every pass.
                if(pool[i].fluidId<=0)pool[i].SetRecipe(1120,signs);
                AE.Fraction.Read(ref pool[i],ms[i]);router.Offer(ms[i]);
            }
            router.Tick(net);
            for(int i=0;i<towers;i++)AE.Fraction.Write(ref pool[i],ms[i],stack);
            most=Math.Max(most,net.Stock.Get(1121));if(t==ticks/2/12*12)for(int i=0;i<towers;i++)plan+=AE.Fraction.PerMinute(ref pool[i],stack);
            int all=net.Stock.Get(1120)+net.Stock.Get(1121);foreach(var c in pool)all+=c.fluidInputCount+c.fluidOutputCount+c.productOutputCount;
            if(all!=hydrogen)throw new Exception("fractionator goods "+all+" of "+hydrogen+" at "+t);
        }
        AE.Sprayer.Cans=new AE.Can[0];return plan;
    }
    static void Fractionators(){
        AE.Net net;FractionatorComponent[] pool;int[] made,used;int most;string text="";
        for(int stack=1;stack<=4;stack++)foreach(int spray in new[]{0,4}){
            const int minutes=40;double plan=Split(2,stack,spray,200000,1000000,3600*minutes,0,out net,out pool,out made,out used,out most);
            double real=made[1121]/(double)minutes;text+=" "+real.ToString("0.0")+"/"+plan.ToString("0.0");
            if(made[1121]!=used[1120] || Math.Abs(real-plan)>plan*.08)throw new Exception("fractionator x"+stack+" spray "+spray+": "+real+" per minute, planned "+plan+", made "+made[1121]+" used "+used[1120]);
        }
        Check(true,"native fractionators without belts lose nothing and meet the planned speed:"+text);
        Split(3,4,0,20000,50,3600*20,0,out net,out pool,out made,out used,out most);
        Check(net.Stock.Get(1121)>=50 && most<=60,"fractionators stop at the stock limit, "+most+" of 50");
        Split(2,1,0,20000,0,3600*20,40,out net,out pool,out made,out used,out most);
        Check(net.Orders.Count==0 && most>=40 && most<=50,"an order runs the fractionators and then stops, "+most+" of 40");
        Split(2,1,0,25,1000,3600*90,0,out net,out pool,out made,out used,out most);
        Check(net.Stock.Get(1120)==0 && made[1121]>=20,"fractionators use up scarce fluid without getting stuck, "+made[1121]+" of 25");
        var tower=new FractionatorComponent{belt1=7};
        Check(AE.Fraction.Belted(ref tower),"a fractionator with a belt is left alone");
    }
    [MethodImpl(MethodImplOptions.NoInlining)]
    internal static void Run(){
        StorageComponent.staticLoaded=true;StorageComponent.itemStackCount=new int[12000];
        for(int i=0;i<12000;i++)StorageComponent.itemStackCount[i]=100;
        StorageComponent.itemIsFuel=new bool[12000];StorageComponent.itemIsAmmo=new bool[12000];StorageComponent.itemIsBomb=new bool[12000];StorageComponent.itemIsFighter=new bool[12000];
        var board=Recipe(1,new[]{1101,1104},new[]{2,1},1301,2,true);var gear=Recipe(2,new[]{1101},new[]{1},1201,1,true);
        var machine=Recipe(3,new[]{1101,1201,1301},new[]{4,8,4},2303,1,true);var steel=Recipe(4,new[]{1101},new[]{3},1106,1,false);
        Table(New<RecipeProtoSet>(),new[]{board,gear,machine,steel});
        Table(New<ItemProtoSet>(),new[]{Item(1101,null),Item(1104,null),Item(1301,board),Item(1201,gear),Item(2303,machine),Item(1106,steel)});
        history=New<GameHistoryData>();history.recipeUnlocked=new HashSet<int>{1,2,3,4};
        int rem;
        // Two finished boards in the network are used before crafting new ones.
        var bag=Bag(40);var net=new AE.Vault{Limit=100000};
        bag.AddItem(1101,20,0,out rem,false);bag.AddItem(1201,8,0,out rem,false);bag.AddItem(1301,1,0,out rem,false);
        net.Put(1301,50,0);net.Put(1101,500,0);
        var forge=Forge(bag);var craft=new AE.HandCraft(net,bag,history);
        Check(forge.AddTask(3,1)==null,"vanilla refuses a craft the backpack cannot cover");
        craft.Lend(machine,1);var task=forge.AddTask(3,1);craft.Settle();
        Check(task!=null && forge.tasks.Count==1 && net.Get(1301)==47 && net.Get(1101)==500 && bag.GetItemCount(1101)==16 && craft.Lent==3,"network lends only the three missing boards");
        forge.CancelTask(0);
        Check(bag.GetItemCount(1301)==4 && bag.GetItemCount(1101)==20,"cancelled craft returns its materials to the backpack");
        craft=new AE.HandCraft(net,bag,history);
        Check(craft.Max(steel,10)==0,"recipes that need a machine stay out of the replicator");
        history.recipeUnlocked.Remove(3);bool locked=craft.Max(machine,10)==0;history.recipeUnlocked.Add(3);
        Check(locked,"locked recipes stay locked");
        // Nothing may leave the network when the game refuses the task.
        var start=Count(net,bag);int held=net.Used;
        craft.Lend(machine,2);craft.Settle();
        Check(Same(start,Count(net,bag),true) && net.Used==held && craft.Lent==0,"unused loan returns to the network with its spray");
        // Random stocks: the promised maximum must be accepted, one more must not, and nothing is created.
        var random=new Random(77);var recipes=new[]{board,gear,machine};int queued=0,refused=0;
        for(int t=0;t<3000;t++){
            bag=Bag(60);net=new AE.Vault{Limit=100000};
            foreach(int id in Ids){
                int a=random.Next(3)==0?0:random.Next(120),b=random.Next(3)==0?0:random.Next(400);
                if(a>0)bag.AddItem(id,a,a*random.Next(4),out rem,false);
                if(b>0)net.Put(id,b,b*random.Next(4));
            }
            var r=recipes[random.Next(3)];forge=Forge(bag);craft=new AE.HandCraft(net,bag,history);
            start=Count(net,bag);int max=craft.Max(r,1000);
            craft.Lend(r,max+1);var over=forge.AddTask(r.ID,max+1);craft.Settle();
            if(over!=null || !Same(start,Count(net,bag),false))throw new Exception("accepted more than the plan at "+t);
            refused++;if(max==0)continue;
            int count=random.Next(2)==0?max:1+random.Next(max);
            craft.Lend(r,count);task=forge.AddTask(r.ID,count);craft.Settle();
            if(task==null)throw new Exception("vanilla refused "+count+" of "+max+" for recipe "+r.ID+" at "+t);
            forge.CancelTask(forge.tasks.Count-1);
            if(forge.tasks.Count!=0 || !Same(start,Count(net,bag),false))throw new Exception("goods created or lost at "+t);
            queued++;
        }
        Check(queued>1500,"random crafts match the vanilla queue and conserve goods ("+queued+" queued, "+refused+" refused)");
        // A nearly full backpack limits the batch instead of dropping goods.
        bag=Bag(3);net=new AE.Vault{Limit=100000};bag.AddItem(1106,150,0,out rem,false);net.Put(1101,5000,0);
        craft=new AE.HandCraft(net,bag,history);int fits=craft.Max(gear,500);start=Count(net,bag);
        forge=Forge(bag);craft.Lend(gear,fits);task=forge.AddTask(2,fits);craft.Settle();
        Check(fits==100 && task!=null && net.Get(1101)==4900 && bag.GetItemCount(1106)==150,"backpack space limits one batch");
        // The displayed count: six from the backpack, more once the network is included.
        bag=Bag(160);net=new AE.Vault{Limit=100000};bag.AddItem(1301,24,0,out rem,false);bag.AddItem(1101,72,0,out rem,false);
        net.Put(1101,2000,0);net.Put(1301,100,0);forge=Forge(bag);craft=new AE.HandCraft(net,bag,history);
        int alone=forge.PredictTaskCount(3,999,false),shared=craft.Max(machine,999);
        Check(alone==6 && shared==31,"craftable count covers backpack and network");
        var clock=System.Diagnostics.Stopwatch.StartNew();for(int i=0;i<500;i++)craft.Max(machine,999);
        Console.WriteLine("Craftable count: "+(clock.Elapsed.TotalMilliseconds/500).ToString("0.000")+" ms");
        // Buildings lent for placement.
        bag=Bag(20);net=new AE.Vault{Limit=100000};net.Put(2303,250,500);bag.AddItem(2303,3,0,out rem,false);
        var lending=new AE.BuildSupply(net,bag);var none=new HashSet<int>();var chosen=new HashSet<int>{2303};
        lending.Lend(2303,100);
        Check(bag.GetItemCount(2303)==100 && net.Get(2303)==153,"placement tops the backpack up to one stack");
        int spray;bag.TakeItem(2303,60,out spray);lending.Lend(2303,100);bag.TakeItem(2303,10,out spray);lending.Settle(chosen);
        Check(bag.GetItemCount(2303)==90 && net.Get(2303)==93,"used buildings are replaced while the building stays selected");
        lending.Settle(none);
        Check(bag.GetItemCount(2303)==0 && net.Get(2303)==183,"unused buildings return to the network");
        lending.Lend(2303,100);bag.TakeItem(2303,100,out spray);lending.Settle(chosen);bag.AddItem(2303,30,0,out rem,false);lending.Settle(none);
        Check(bag.GetItemCount(2303)==30 && net.Get(2303)==83,"buildings the player adds later stay in the backpack");
        for(int t=0;t<3000;t++){
            bag=Bag(1+random.Next(12));net=new AE.Vault{Limit=100000};
            foreach(int id in Ids){int a=random.Next(150),b=random.Next(300);bag.AddItem(id,a,a,out rem,false);net.Put(id,b,b*2);}
            lending=new AE.BuildSupply(net,bag);start=Count(net,bag);
            for(int k=0;k<12;k++){
                int id=Ids[random.Next(Ids.Length)];lending.Lend(id,1+random.Next(100));
                if(random.Next(3)==0)lending.Settle(new HashSet<int>{Ids[random.Next(Ids.Length)]});
            }
            if(!Same(start,Count(net,bag),true))throw new Exception("lending changed totals at "+t);
            lending.Settle(none);
            if(!Same(start,Count(net,bag),true))throw new Exception("returning changed totals at "+t);
            foreach(int id in Ids)if(lending.Lent(id)!=0)throw new Exception("open loan at "+t);
        }
        Check(true,"3000 random placement sessions conserve buildings and spray");
        var bar=typeof(UIBuildMenu);var press=bar.GetMethod("OnChildButtonClick",Any);
        Check(press!=null && press.GetParameters()[0].Name=="index" && bar.GetMethod("_OnUpdate",Any)!=null && bar.GetField("protos",Any|BindingFlags.Static)!=null,"build menu hooks match the installed game");
        // Supplying ports: the vanilla limit slider closes the last cells.
        for(int t=0;t<2000;t++){
            int size=1+random.Next(30),bans=random.Next(size+1);
            var plain=Bag(size);plain.bans=bans;plain.AddItem(1101,100000,0,out rem,true);
            var port=Bag(size);port.bans=bans;net=new AE.Vault{Limit=1000000};net.Put(1101,10000,20000);
            port.type=EStorageType.Filtered;for(int i=0;i<size;i++)port.SetFilterDirect(i,1101,100);
            if(random.Next(2)==0)port.AddItem(1101,random.Next(size*100),0,size,0,out rem);
            var before=new int[size];for(int i=0;i<size;i++)before[i]=port.grids[i].count;
            start=Count(net,port);
            while(AE.PortRack.Refill(net,port,400)>0){}
            for(int i=0;i<size;i++){
                bool open=plain.grids[i].count>0;
                if(port.grids[i].count!=(open?100:before[i]))throw new Exception("cell "+i+" of "+size+" with "+bans+" closed at "+t);
            }
            if(!Same(start,Count(net,port),true))throw new Exception("port refill changed totals at "+t);
        }
        Check(true,"2000 supplying ports fill exactly the cells vanilla automation may fill");
        // Generators and launchers.
        Check(AE.Supply.Spare(800,400,2)==400 && AE.Supply.Spare(390,400,2)==0 && AE.Supply.Spare(390,400,3)==390 && AE.Supply.Spare(900,400,1)==0,"surplus fuel keeps the limit and always burns everything");
        var coal=Item(1006,null);coal.HeatValue=2700000;coal.FuelType=1;var crude=Item(1114,null);crude.HeatValue=4500000;crude.FuelType=1;
        Table(New<ItemProtoSet>(),new[]{coal,crude});
        foreach(int spray2 in new[]{0,40}){
        var burner=new PowerGeneratorComponent{id=1,entityId=1,fuelMask=1,genEnergyPerTick=36000,useFuelPerTick=45000};
        net=new AE.Vault{Limit=5000};net.Put(1006,20,spray2);net.Put(1114,30,0);var burnt=new int[12000];int idle=0;long energy=0;
        for(int t=0;t<20000;t++){
            if(t%60==0){int want=net.Get(1006)>0?1006:1114;if(burner.fuelCount>0)want=burner.fuelId;AE.Supply.Refuel(ref burner,net,want,1000,5);}
            long cap=burner.EnergyCap_Fuel();if(cap<=0){idle++;continue;}
            burner.GenEnergyByFuel(cap,burnt);energy+=cap;
            if(net.Get(1006)+burner.fuelCount*(burner.fuelId==1006?1:0)+burnt[1006]!=20 || net.Get(1114)+burner.fuelCount*(burner.fuelId==1114?1:0)+burnt[1114]!=30)throw new Exception("fuel created or lost at "+t);
        }
        Console.WriteLine("Native generator: burnt "+burnt[1006]+" coal with "+spray2+" spray points and "+burnt[1114]+" oil, running "+(20000-idle)+" ticks, energy "+energy);
        Check(burnt[1006]==20 && burnt[1114]==30 && Math.Abs(energy-4200L*36000)<=2*54000 && 20000-idle<=4201,"native generator burns network fuel without gaps or losses across a change of fuel"+(spray2>0?", sprayed":""));
        }
        // Changing fuel hands the waiting units back, also with little room, and the flame keeps burning.
        for(int t=0;t<500;t++){
            var g=new PowerGeneratorComponent{id=1,entityId=1,fuelMask=1,genEnergyPerTick=36000,useFuelPerTick=45000};
            net=new AE.Vault{Limit=1000};net.Put(1006,20,random.Next(81));net.Put(1114,20,0);int inc0=net.Bonus(1006);var ash=new int[12000];
            AE.Supply.Refuel(ref g,net,1006,1000,1+random.Next(5));
            for(int k=random.Next(100);k>0;k--)g.GenEnergyByFuel(g.EnergyCap_Fuel(),ash);
            long flame=g.fuelEnergy;int lit=ash[1006],coat=net.Bonus(1006)+g.fuelInc;
            net.Limit=net.Used+random.Next(6);int waiting=g.fuelCount,room=net.Free;bool empty=AE.Supply.Unload(ref g,net);
            if(empty!=(room>=waiting) || net.Get(1006)+g.fuelCount+lit!=20 || net.Bonus(1006)+g.fuelInc!=coat || g.fuelEnergy!=flame || empty!=(g.fuelCount==0))throw new Exception("fuel change lost goods at "+t);
            net.Limit=1000;if(!AE.Supply.Unload(ref g,net) || AE.Supply.Refuel(ref g,net,1114,1000,5)!=5 || g.fuelId!=1114 || g.fuelEnergy!=flame)throw new Exception("new fuel refused at "+t);
            for(int k=0;k<2000;k++){long c=g.EnergyCap_Fuel();if(c>0)g.GenEnergyByFuel(c,ash);}
            if(ash[1114]!=5 || ash[1006]!=lit)throw new Exception("new fuel did not burn at "+t);
        }
        Check(true,"500 fuel changes on the native generator lose nothing and keep it running");
        AE.Sprayer.Cans=new[]{new AE.Can{Item=1143,Level=4,Uses=60}};
        var gun=new EjectorComponent{id=1,entityId=1,bulletId=1501};var tube=new SiloComponent{id=1,entityId=1,bulletId=1503};
        net=new AE.Vault{Limit=5000};net.Put(1501,100,0);net.Put(1503,7,0);net.Put(1143,1,0);var mist=new AE.Sprayer();int shots=0,rockets=0;byte level;
        for(int t=0;t<200;t++){
            AE.Supply.Load(net,1501,ref gun.bulletCount,ref gun.bulletInc,10,mist);AE.Supply.Load(net,1503,ref tube.bulletCount,ref tube.bulletInc,3,mist);
            if(gun.bulletCount>10 || tube.bulletCount>3)throw new Exception("launcher overfilled");
            if(gun.bulletCount>0 && gun.TakeOneBulletUnsafe(out level)==1501)shots++;if(t%5==0 && tube.bulletCount>0 && tube.TakeOneBulletUnsafe(out level)==1503)rockets++;
        }
        AE.Sprayer.Cans=new AE.Can[0];
        Check(shots==100 && rockets==7 && net.Used==0 && gun.bulletCount==0 && tube.bulletCount==0,"native ejector and silo receive every sail and rocket once");
        // Planned mining speed against the vanilla miner itself.
        var ground=New<PlanetFactory>();var world=New<PlanetData>();world.waterItemId=1000;
        foreach(var f in typeof(PlanetFactory).GetFields(Any)){if(f.FieldType==typeof(PlanetData))f.SetValue(ground,world);if(f.FieldType==typeof(VeinGroup[]))f.SetValue(ground,new VeinGroup[10]);}
        foreach(EMinerType type in new[]{EMinerType.Vein,EMinerType.Oil,EMinerType.Water})foreach(float scale in new[]{1f,1.3f})foreach(int pace in new[]{10000,20000}){
            bool oil=type==EMinerType.Oil,vein=type==EMinerType.Vein;var veins=new VeinData[10];
            for(int i=1;i<10;i++)veins[i]=new VeinData{id=i,type=oil?EVeinType.Oil:EVeinType.Iron,amount=oil?50000:1000000,productId=oil?1007:1001,minerCount=1,minerId0=1};
            var miner=new MinerComponent{id=1,entityId=1,type=type,speed=pace,speedDamper=1,period=600000,veins=new[]{1,2,3,4,5,6},veinCount=vein?6:1,productId=oil?1007:vein?1001:1000,workstate=EWorkState.Running};
            var dug=new int[12000];int total=0;double plan=AE.Supply.MineRate(ref miner,veins,scale);
            for(int t=0;t<3600;t++){miner.InternalUpdate(ground,veins,1f,0f,scale,dug);total+=miner.productCount;miner.productCount=0;}
            if(Math.Abs(total-plan)>1.01)throw new Exception(type+" planned "+plan+", mined "+total);
        }
        Check(true,"planned mining speed matches native miners, oil wells and pumps");
        LabComponent.matrixPoints=new[]{10,0,0,0,0,0};LabComponent.matrixIds=new[]{6001,6002,6003,6004,6005,6006};
        var lab=new LabComponent{id=1,entityId=1,researchMode=true,techId=1,speed=10000,speedOverride=10000,matrixServed=new[]{36000000,0,0,0,0,0},matrixIncServed=new int[6],needs=new int[6]};
        var tech=new TechState{hashNeeded=1000000000};int hashed=0;long points=0,hashes=0;var eaten=new int[12000];
        for(int t=0;t<3600;t++)lab.InternalUpdateResearch(1f,3f,eaten,ref tech,ref hashed,ref points,ref hashes);
        Check(eaten[6001]==30,"one lab uses points per hash times research speed in matrices per minute");
        Fractionators();
        // Storage column of the statistics panel.
        var stat=new FactoryProductionStat();stat.Init();stat.AddStorageCount(1301,3);
        net=new AE.Vault{Limit=5000};net.Put(1301,47,0);net.Put(1104,9,0);int rows=stat.productCursor;
        AE.StockStat.Add(stat,net,true);
        var line=stat.productPool[stat.productIndices[1301]];
        Check(line.storageCount==50 && line.detailedStorageCounts[0]==47 && stat.productCursor==rows,"statistics add network stock without creating rows");
        // The game's books filled by hand: the ring starts at the cursor, so newest and oldest steps are not one minute.
        line.count[1800+249]=50;line.count[1800+250]=70;line.cursor[3]=250;for(int i=0;i<10;i++)line.count[1800+400+i]=9;line.count[1800+3600+5]=33;line.total[1]=60;line.total[8]=30;
        var hour=new long[600];AE.StockStat.Hourly(stat,1301,true,hour);var spent=new long[600];AE.StockStat.Hourly(stat,1301,false,spent);
        Check(hour[599]==50 && hour[0]==70 && AE.StockStat.Best(hour)==90 && AE.StockStat.Best(spent)==33,"the best minute of the last hour comes from the game's books");
        Check(AE.StockStat.Now(stat,1301,true)==60 && AE.StockStat.Now(stat,1301,false)==30 && AE.StockStat.Now(stat,1104,true)==0 && AE.StockStat.Now(null,1301,true)==0,"the last minute comes from the game's books");
        var recount=typeof(ProductionExtraInfoCalculator).GetMethod("CalculateFactory",Any|BindingFlags.Static);
        var refresh=typeof(ProductionStatistics).GetMethod("RefreshItemsStorageCountWithFactory");
        Check(recount!=null && recount.GetParameters()[0].Name=="gameData" && recount.GetParameters()[1].Name=="factory" && refresh.GetParameters()[0].Name=="factory","statistics hooks match the installed game");
        var w=typeof(UIReplicatorWindow);var click=w.GetMethod("OnOkButtonClick",Any);
        Check(w.GetField("selectedRecipe",Any)!=null && click!=null && click.GetParameters().Length==2 && click.GetParameters()[1].Name=="button_enable" &&
            typeof(MechaForge).GetMethod("PredictTaskCount").GetParameters()[1].Name=="maxShowing" && typeof(MechaForge).GetMethod("AddTask").GetParameters()[1].Name=="count","replicator hooks match the installed game");
    }
}
