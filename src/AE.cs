using System;
using System.Collections.Generic;
using System.IO;
using BepInEx;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using UnityEngine;
using crecheng.DSPModSave;

[assembly:System.Reflection.AssemblyVersion("0.14.0.0")]
namespace AE {
    [BepInPlugin("local.ae.factory.network","AE","0.14.0")]
    [BepInDependency("dsp.common-api.CommonAPI","1.6.7")]
    [BepInDependency("me.xiaoye97.plugin.Dyson.LDBTool","3.0.3")]
    [CommonAPI.CommonAPISubmoduleDependency("ProtoRegistry","LocalizationModule","TabSystem")]
    [BepInDependency("crecheng.DSPModSave", "1.2.2")]
    public sealed partial class Plugin : BaseUnityPlugin, IModCanSave {
        readonly Dictionary<int,Pattern> recipes=new Dictionary<int,Pattern>();
        readonly Dictionary<int,Port> chosen=new Dictionary<int,Port>();
        readonly object sync=new object();
        string fault="", note="";
        bool conflict;
        long last=-1;
        ConfigEntry<KeyCode> key,bind;
        ConfigEntry<bool> effects,ranges;ConfigEntry<float> glow;
        ConfigEntry<int> period;
        void Awake() {
            Use(main);
            key=Config.Bind("Keys","Terminal",KeyCode.F7,"打开和关闭 AE 终端");
            bind=Config.Bind("Keys","Select",KeyCode.F8,"选择鼠标下的建筑，打开原版详情");
            ranges=Config.Bind("Display","Range",true,"选中或手持控制器、网络接入点时显示覆盖范围");
            effects=Config.Bind("Display","Modules",true,"绘制原创网络模块");
            glow=Config.Bind("Display","Glow",2f,new ConfigDescription("灯光亮度，重启游戏后生效",new AcceptableValueRange<float>(.5f,6f)));
            period=Config.Bind("Network","Interval",12,"网络处理间隔，单位为游戏刻，限制 6 到 60");
            SetupBuildings();
            SetupTech();
            Logger.LogInfo("AE | T 科技树 / 背包旁的网络终端 / 范围内机器自动接入");
        }
        void Start() {
            foreach(var kv in Chainloader.PluginInfos) {
                string name=kv.Key+" "+kv.Value.Metadata.Name;
                foreach(string bad in new[]{"ogatas-Dimentional","Dimensional Storage","PackageLogistic","PlanetWormhole","QuantumConduit","NebulaMultiplayerMod ","PlanetwideSupplier","PlanetwideCollector"})
                    if(name.IndexOf(bad,StringComparison.OrdinalIgnoreCase)>=0){conflict=true;Logger.LogWarning("AE 只读保护："+name);break;}
            }
        }
        public void Export(BinaryWriter w){
            lock(sync){if(badData!=null){w.Write(badData);return;} main.Write(w);}
        }
        byte[] badData;
        void ResetState() {
            ReadSprays();
            StartNetworks(new Net());recipes.Clear();chosen.Clear();worlds.Clear();migrated.Clear();nextCarry=0;
            fault="";last=-1;note="";badData=null;resetUI=true;
            checkedHistory=null;jumpTo=0;ForgetFactories();
        }
        public void IntoOtherSave(){lock(sync){ResetState();}}
        public void Import(BinaryReader r){
            lock(sync){
                ResetState();
                long start=r.BaseStream.Position;
                try{StartNetworks(Net.Read(r));}
                catch(Exception e){
                    fault="存档无法读取，请退出并恢复备份";
                    if(r.BaseStream.CanSeek){
                        long end=r.BaseStream.Position;
                        r.BaseStream.Position=start;
                        badData=r.ReadBytes((int)Math.Min(16777216,r.BaseStream.Length-start));
                        r.BaseStream.Position=end;
                    }
                    Logger.LogError(e);
                }
            }
        }
        static bool Ready {
            get {return GameMain.instance!=null && !GameMain.instance.isMenuDemo && GameMain.isRunning &&
                GameMain.data!=null && GameMain.mainPlayer!=null && GameMain.history!=null;}
        }
        void Update(){
            if(!Ready){if(visible)visible=false;HideUI();return;}
            if(resetUI){ResetUI();resetUI=false;}
            try {
                CheckTree();
                Follow();
                FollowJump();
                PlaceNext();
                InterfaceTick();
                if(conflict || fault!="" || GameMain.isPaused)return;
                SupplyTick();
                TurnFractions();
                long now=GameMain.gameTick;
                if(last<0 || now<last || now-last>=Interval){
                    last=now;
                    lock(sync) {
                        // Main-thread pass after the normal simulation, independent of the frame rate.
                        Scan(true);
                        foreach(var n in main.All())On(n,delegate{
                            int done=router.Finished;
                            router.Tick(net);StoreFractions();router.Measure(now);
                            if(router.Finished!=done)UIRealtimeTip.Popup("AE  加做完成  "+Label(router.LastItem)+" ×"+router.LastAmount,false,0);
                        });
                        CarryItems(now);
                    }
                }
            }catch(Exception ex){fault="网络已保护性暂停，请查看日志";Logger.LogError(ex);}
        }
        static string Label(int id) {
            var p=LDB.items.Select(id);return p==null?"物品 #"+id:p.name;
        }
        static PlanetFactory Factory(int planet){
            var galaxy=GameMain.data.galaxy;
            var p=galaxy==null?null:galaxy.PlanetById(planet);
            return p==null?null:p.factory;
        }
        static bool Host(PlanetFactory f,Port p,out EntityData entity) {
            entity=default(EntityData);
            if(f==null || p.Id<=0 || p.Id>=f.entityCursor || p.Id>=f.entityPool.Length)return false;
            entity=f.entityPool[p.Id];
            return entity.id==p.Id && entity.protoId==p.Proto &&
                (entity.pos-new Vector3(p.X,p.Y,p.Z)).sqrMagnitude<0.16f;
        }
        static bool Powered(PlanetFactory f,int id) {
            if(id<=0 || id>=f.powerSystem.netPool.Length)return false;
            var power=f.powerSystem.netPool[id];
            return power!=null && power.id==id && power.consumerRatio>0.02 &&
                (power.energyCapacity>0 || power.energyServed>0 || power.energyDischarge>0 || power.energyExchangedInputTotal>0);
        }
        static int ActiveRecipe(PlanetFactory f,EntityData e) {
            if(e.assemblerId>0)return f.factorySystem.assemblerPool[e.assemblerId].recipeId;
            if(e.labId>0) {
                var lab=f.factorySystem.labPool[e.labId];
                if(!lab.researchMode)return lab.recipeId;
            }
            return 0;
        }
        bool CoreReady(PlanetFactory f,Port p){
            EntityData e;
            if(!Host(f,p,out e) || e.powerNodeId<=0){p.Reason="建筑已移除";return false;}
            var n=f.powerSystem.nodePool[e.powerNodeId];
            if(n.entityId!=p.Id || !Powered(f,n.networkId)){p.Reason="电网未供电";return false;}
            return true;
        }
        void Scan(bool transfer) {
            Discover();Arrange();
            var gone=new List<int>();
            foreach(var pair in worlds)if(pair.Value.Net!=main && !main.Others.Contains(pair.Value.Net))gone.Add(pair.Key);
            foreach(int planet in gone)worlds.Remove(planet);
            foreach(var n in main.All())On(n,delegate{ScanNet(transfer);});
            if(transfer)ReportMigration();
        }
        void ScanNet(bool transfer){
            MigrateInterfaces();
            chosen.Clear();router.ResetView();
            net.Stock.Limit=net.Cores=net.Machines=0;
            foreach(var p in net.Nodes){
                p.Online=false;p.Busy=false;p.Reason="离线";
                if(p.Kind!=Kind.Core || !CoreReady(Factory(p.Planet),p))continue;
                // The best powered controller runs the planet, the others stand by.
                Port old;
                if(chosen.TryGetValue(p.Planet,out old) && old.Tier>=p.Tier){p.Reason="备用控制器";continue;}
                if(old!=null)old.Reason="备用控制器";
                chosen[p.Planet]=p;p.Reason="在线";
            }
            var gone=new List<int>();
            foreach(var pair in worlds)if(pair.Value.Net==net && !chosen.ContainsKey(pair.Key))gone.Add(pair.Key);
            foreach(int planet in gone)worlds.Remove(planet);
            foreach(var pair in chosen){
                World w;if(!worlds.TryGetValue(pair.Key,out w)){w=new World();worlds.Add(pair.Key,w);}
                var c=pair.Value;c.Online=true;net.Cores++;
                w.Net=net;w.Factory=Factory(pair.Key);w.Core=c;w.Zones.Clear();
                w.Zones.Add(new Reach(c.X,c.Y,c.Z,Net.Range[c.Tier]));
            }
            foreach(var p in net.Nodes){
                if(p.Kind==Kind.Core)continue;
                World w;
                if(!worlds.TryGetValue(p.Planet,out w)){p.Reason="控制器离线";continue;}
                EntityData e;
                if(!Host(w.Factory,p,out e)){p.Reason="建筑已移除";continue;}
                if(p.Kind==Kind.Drive || p.Kind==Kind.Exchange){
                    if(e.storageId<=0)continue;
                    if(p.Kind==Kind.Drive)net.Stock.Limit+=Net.Capacity[p.Tier];
                }else if(p.Kind==Kind.Node){
                    if(e.powerNodeId<1 || !Powered(w.Factory,w.Factory.powerSystem.nodePool[e.powerNodeId].networkId)){p.Reason="电网未供电";continue;}
                    w.Zones.Add(new Reach(p.X,p.Y,p.Z,Net.NodeRange[w.Core.Tier]));
                }else continue;
                p.Reason="在线";p.Online=true;
            }
            long now=GameMain.gameTick;
            foreach(var w in worlds.Values)if(w.Net==net)LinkWorld(w,now);
            if(!transfer || !net.CanRun)return;
            RecycleCards();
            foreach(var w in worlds.Values)if(w.Net==net)Service(w);
            foreach(var p in net.Nodes)if(p.Online && (p.Kind==Kind.Drive || p.Kind==Kind.Exchange) && p.Mode!=0)MoveRack(worlds[p.Planet].Factory,p);
        }
        void MoveRack(PlanetFactory f,Port p){
            var box=f.factoryStorage.storagePool[f.entityPool[p.Id].storageId];
            if(box==null || box.entityId!=p.Id)return;
            int budget=p.Kind==Kind.Exchange?400:200;
            if(p.Mode==2){p.Busy=PortRack.Refill(net.Stock,box,budget)>0;return;}
            for(int i=0;i<box.size && budget>0;i++){
                var g=box.grids[i];
                if(g.count>0 && g.itemId>0){
                    // Belts feeding a port respect the stock limit. A drive takes
                    // whatever the player put inside it.
                    int room=p.Kind==Kind.Exchange?Room(g.itemId):net.Stock.Free-64;
                    int got=room>0?Deposit(box,g.itemId,Math.Min(budget,room)):0;
                    if(got>0){p.Busy=true;budget-=got;if(p.Kind==Kind.Exchange)router.Deliver(g.itemId,got);}
                }
            }
        }
        int Deposit(StorageComponent source,int item,int wanted){
            int take=Math.Min(wanted,net.Stock.Free);if(take<=0)return 0;
            int inc; int got=source.TakeItem(item,take,out inc);
            if(got>0)net.Stock.Put(item,got,inc);return got;
        }
        int Withdraw(int item,int count) {
            int inc;int got=net.Stock.Take(item,count,out inc);if(got<=0)return 0;
            int rem; int moved=GameMain.mainPlayer.package.AddItem(item,got,inc,out rem,false);
            net.Stock.Return(item,got-moved,rem);return moved;
        }
        string CanPay(int[] price) {
            var bag=GameMain.mainPlayer.package;
            for(int i=0;i<price.Length;i+=2)
                if(bag.GetItemCount(price[i])<price[i+1])return "背包缺少 "+Label(price[i]);
            return "";
        }
        bool Pay(int[] price) {
            if(CanPay(price)!="")return false;
            var bag=GameMain.mainPlayer.package;
            int[] paid=new int[price.Length];
            for(int i=0;i<price.Length;i+=2) {
                int inc;paid[i]=bag.TakeItem(price[i],price[i+1],out inc);paid[i+1]=inc;
                if(paid[i]!=price[i+1]){
                    for(int j=0;j<=i;j+=2){int rem;bag.AddItem(price[j],paid[j],paid[j+1],out rem,false);}return false;
                }
            }
            return true;
        }
        void Upgrade(Port p){
            if(Devices.IsUnit(p.Proto) || p.Tier>=4 || (p.Kind!=Kind.Core && p.Kind!=Kind.Drive))return;
            string locked=LockReason(Research.For(p.Kind,p.Tier+1,false));
            if(locked!=""){note=locked;return;}
            if(!Pay(Costs.For(p.Kind,p.Tier+1,false))){note="背包材料不足";return;}
            p.Tier++;note="模块升级完成";Scan(false);
        }
        void Detach(Port p){
            if(Devices.IsUnit(p.Proto)){note="使用原版拆除工具回收整机";return;}
            if(!net.Nodes.Remove(p))return;
            for(int i=1;i<=p.Tier;i++) {
                var cost=Costs.Refund(p,i);
                for(int j=0;j<cost.Length;j+=2) {
                    int left;int n=GameMain.mainPlayer.package.AddItem(cost[j],cost[j+1],0,out left,false);
                    if(n<cost[j+1])net.Stock.Return(cost[j],cost[j+1]-n,0);
                }
            }
            note="已回收零件，背包装不下的留在网络中";Scan(false);
        }
    }
}
