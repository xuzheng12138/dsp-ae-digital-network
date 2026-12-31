using System;
using System.Collections.Generic;
using UnityEngine;

namespace AE {
    // Vanilla buildings inside the range of a controller or access node. They are
    // found again from the factory pools, so nothing about them has to be saved
    // except an explicit opt-out (machines) or opt-in (logistics stations).
    public sealed partial class Plugin {
        sealed class Member {
            internal int Entity,Product;
            internal Kind Kind;
            internal Vector3 Pos;
            internal bool Linked,Busy,Belted;
            // Fixed: set by the slow scan. Reason: also covers per-pass conditions.
            internal string Fixed="",Reason="";
            internal Machine Machine;
            internal Client Client;
        }
        sealed class World {
            internal Net Net;
            internal PlanetFactory Factory;
            internal Port Core;
            internal readonly List<Reach> Zones=new List<Reach>();
            internal readonly List<Member> Members=new List<Member>();
            internal readonly Dictionary<int,Member> Index=new Dictionary<int,Member>();
            internal long NextScan;
            internal int ZoneCode,Used,Belted;
        }
        readonly Dictionary<int,World> worlds=new Dictionary<int,World>();
        readonly HashSet<int> belted=new HashSet<int>();
        readonly Dictionary<int,int> labBelow=new Dictionary<int,int>();
        readonly List<KeyValuePair<int,Spot>> migrated=new List<KeyValuePair<int,Spot>>();
        const int MemberInterval=120;
        long nextCarry;

        Member MemberAt(int planet,int entity){
            World w;Member m;
            return worlds.TryGetValue(planet,out w) && w.Index.TryGetValue(entity,out m)?m:null;
        }
        void Refresh(int planet){World w;if(worlds.TryGetValue(planet,out w))w.NextScan=0;}
        static bool Same(PlanetFactory f,int id,Vector3 pos){
            return id>0 && id<f.entityCursor && f.entityPool[id].id==id && (f.entityPool[id].pos-pos).sqrMagnitude<.16f;
        }
        static bool HasSorter(PlanetFactory f,int id) {
            for(int i=0;i<PlanetFactory.kMaxBuildingConn;i++){
                int other,slot;bool output;f.ReadObjectConn(id,i,out output,out other,out slot);
                if(other>0 && other<f.entityCursor && f.entityPool[other].inserterId>0)return true;
            }
            return false;
        }
        void Include(World w,int entity,Kind kind,bool sorted){
            var f=w.Factory;
            if(entity<=0 || entity>=f.entityCursor || w.Index.ContainsKey(entity))return;
            var e=f.entityPool[entity];
            if(e.id!=entity || !Reach.Covers(w.Zones,e.pos.x,e.pos.y,e.pos.z))return;
            var m=new Member{Entity=entity,Kind=kind,Pos=e.pos,Belted=sorted};
            long key=Net.Key(f.planetId,entity);Spot spot;
            if(net.Excluded.TryGetValue(key,out spot)){
                if(spot.Near(e.pos.x,e.pos.y,e.pos.z))m.Fixed="已断开";else net.Excluded.Remove(key);
            }
            if(kind==Kind.Station)m.Fixed=net.Stations.TryGetValue(key,out spot) && spot.Near(e.pos.x,e.pos.y,e.pos.z)?"":"未接入";
            if(m.Fixed=="" && sorted)m.Fixed=kind==Kind.Fraction?"已接传送带":"已接分拣器";
#if RING
            if(RingOwns(e.protoId)){m.Fixed="由太空电梯供料";m.Belted=true;}
#endif
            if(m.Fixed=="" && !Known(Research.Gate(kind)))m.Fixed="需研究"+Research.Get(Research.Gate(kind)).Title;
            w.Members.Add(m);w.Index.Add(entity,m);
        }
        void ScanMembers(World w){
            var f=w.Factory;var sys=f.factorySystem;
            w.Members.Clear();w.Index.Clear();w.Belted=0;
            for(int i=1;i<sys.assemblerCursor;i++)if(sys.assemblerPool[i].id==i){
                int id=sys.assemblerPool[i].entityId;var p=f.entityPool[id].pos;
                if(Reach.Covers(w.Zones,p.x,p.y,p.z))
#if RING
                    Include(w,id,Kind.Craft,StackSorter(f,id));
#else
                    Include(w,id,Kind.Craft,HasSorter(f,id));
#endif
            }
            for(int i=1;i<sys.minerCursor;i++)if(sys.minerPool[i].id==i){
                int id=sys.minerPool[i].entityId;
                if(id>0 && f.entityPool[id].stationId==0)Include(w,id,Kind.Import,false);
            }
            // A sorter anywhere in a stack of labs keeps the entire stack on belts.
            belted.Clear();labBelow.Clear();
            for(int i=1;i<sys.labCursor;i++)if(sys.labPool[i].id==i && sys.labPool[i].nextLabId>0)labBelow[sys.labPool[i].nextLabId]=i;
            for(int i=1;i<sys.labCursor;i++)if(sys.labPool[i].id==i && !belted.Contains(i) && HasSorter(f,sys.labPool[i].entityId)){
                int k=i,guard=0;
                while(k>0 && k<sys.labCursor && guard++<64){belted.Add(k);k=sys.labPool[k].nextLabId;}
                k=i;guard=0;
                while(labBelow.TryGetValue(k,out k) && guard++<64)belted.Add(k);
            }
            for(int i=1;i<sys.labCursor;i++)if(sys.labPool[i].id==i)
                Include(w,sys.labPool[i].entityId,sys.labPool[i].researchMode?Kind.Research:Kind.Lab,belted.Contains(i));
            var pool=f.transport.stationPool;
            for(int i=1;i<f.transport.stationCursor;i++){
                var s=pool[i];
                if(s!=null && s.id==i && !s.isCollector)Include(w,s.entityId,Kind.Station,false);
            }
            ScanConsumers(w);ScanFractions(w);ScanClients(w);
            foreach(var m in w.Members)if(m.Belted)w.Belted++;
            // Older buildings keep their place when the controller is full.
            w.Members.Sort(delegate(Member a,Member b){return a.Entity.CompareTo(b.Entity);});
        }
        Pattern Resolve(int id,RecipeExecuteData data) {
            Pattern pat;if(recipes.TryGetValue(id,out pat))return pat;
            if(id<=0 || data==null || data.requires==null || data.products==null || data.productCounts==null ||
               data.requireCounts==null || data.requires.Length==0 || data.products.Length==0 ||
               data.products.Length!=data.productCounts.Length || data.requires.Length!=data.requireCounts.Length)return null;
            for(int i=0;i<data.products.Length;i++)if(data.products[i]<=0||data.productCounts[i]<1||data.productCounts[i]>1000000)return null;
            for(int i=0;i<data.requires.Length;i++)if(data.requires[i]<=0||data.requireCounts[i]<1||data.requireCounts[i]>1000000)return null;
            pat=new Pattern(id,data.requires,data.requireCounts,data.products,data.productCounts);recipes[id]=pat;
            return pat;
        }
        // Proliferators as the installed game defines them.
        void ReadSprays(){
            var found=new List<Can>();
            foreach(int id in new[]{1143,1142,1141}){
                var p=LDB.items.Select(id);
                if(p!=null && p.Ability>0 && p.HpMax>0)found.Add(new Can{Item=id,Level=p.Ability,Uses=p.HpMax});
            }
            found.Sort(delegate(Can a,Can b){return b.Level.CompareTo(a.Level);});
            Sprayer.Cans=found.ToArray();Sprayer.Extra=Cargo.incTableMilli??new double[0];
            string text="";foreach(var c in found)text+=" "+c.Item+"=level "+c.Level+" x"+c.Uses;
            Logger.LogInfo("AE | proliferators"+text);
        }
        int SprayStock(){int n=0;foreach(var c in Sprayer.Cans)n+=net.Stock.Get(c.Item);return n;}
        int Interval {get{return Math.Max(6,Math.Min(60,period.Value));}}
        string LinkMachine(Member m,int recipe,RecipeExecuteData data,int speed,int extra,int[] served,int[] spray,int[] produced,bool running){
            if(recipe<=0){m.Product=0;return "未设配方";}
            var p=Resolve(recipe,data);
            if(p==null || served==null || spray==null || produced==null || served.Length!=p.In.Length ||
               spray.Length!=p.In.Length || produced.Length!=p.Out.Length)return "配方缓冲未就绪";
            var x=m.Machine;if(x==null)x=m.Machine=new Machine();
            x.Recipe=p;x.Served=served;x.Spray=spray;x.Produced=produced;x.Running=running;
            x.Buffer=Machine.BufferFor(data.timeSpend,speed,Interval);x.Productive=data.productive;
            x.Pace=Machine.PerMinute(speed,data.timeSpend);x.Extra=Machine.PerMinute(extra,data.extraTimeSpend);
            m.Product=p.Out[0];return "";
        }
        // Live conditions, checked on every pass. Returns an empty string when linked.
        string Link(World w,Member m){
            var f=w.Factory;var e=f.entityPool[m.Entity];
            if(m.Kind==Kind.Craft){
                if(e.assemblerId<=0)return "设备类型不符";
                var a=f.factorySystem.assemblerPool[e.assemblerId];
                return LinkMachine(m,a.recipeId,a.recipeExecuteData,a.speedOverride,a.extraSpeed,a.served,a.incServed,a.produced,a.replicating);
            }
            if(m.Kind==Kind.Lab){
                if(e.labId<=0)return "设备类型不符";
                var a=f.factorySystem.labPool[e.labId];
                if(a.researchMode){w.NextScan=0;return "模式变更";}
                return LinkMachine(m,a.recipeId,a.recipeExecuteData,a.speedOverride,a.extraSpeed,a.served,a.incServed,a.produced,a.replicating);
            }
            if(m.Kind==Kind.Research){
                if(e.labId<=0)return "设备类型不符";
                var a=f.factorySystem.labPool[e.labId];
                if(!a.researchMode){w.NextScan=0;return "模式变更";}
                return a.techId<=0?"没有研究项目":"";
            }
            if(m.Kind==Kind.Import){
                if(e.minerId<=0)return "设备类型不符";
                var a=f.factorySystem.minerPool[e.minerId];
                m.Product=a.productId;
                return a.insertTarget>0?"已接传送带":"";
            }
            if(m.Kind==Kind.Fraction)return LinkFraction(w,m,e.fractionatorId);
            if(m.Kind==Kind.Generator)return e.powerGenId>0?"":"设备类型不符";
            if(m.Kind==Kind.Outside)return LinkClient(m);
            if(m.Kind==Kind.Ejector)return e.ejectorId>0?"":"设备类型不符";
            if(m.Kind==Kind.Silo)return e.siloId>0?"":"设备类型不符";
            return e.stationId>0?"":"设备类型不符";
        }
        void LinkWorld(World w,long now){
            var f=w.Factory;
            int code=w.Zones.Count;
            foreach(var z in w.Zones)unchecked{code=code*31+z.X.GetHashCode();code=code*31+z.Z.GetHashCode();code=code*31+(int)z.Radius;}
            if(now>=w.NextScan || now<w.NextScan-MemberInterval || code!=w.ZoneCode){
                w.ZoneCode=code;w.NextScan=now+MemberInterval;ScanMembers(w);
            }
            w.Used=0;
            foreach(var m in w.Members){
                m.Linked=false;m.Reason=m.Fixed;
                if(m.Fixed!="")continue;
                if(!Same(f,m.Entity,m.Pos)){m.Reason="已拆除";w.NextScan=0;continue;}
                m.Reason=Link(w,m);
                if(m.Reason!="")continue;
                w.Used++;m.Linked=true;
                if(m.Kind==Kind.Craft || m.Kind==Kind.Lab || m.Kind==Kind.Fraction){m.Machine.Coat=w.Core.Tier>=Net.SprayTier;router.Offer(m.Machine);}
            }
            net.Machines+=w.Used;
        }
        void Service(World w){
            var f=w.Factory;
            foreach(var m in w.Members){
                if(!m.Linked)continue;
                if(m.Kind==Kind.Import)Mine(f,m);
                else if(m.Kind==Kind.Research)Study(f,m,w.Core.Tier>=Net.SprayTier && net.Spray?net.Sprayer:null);
                else if(m.Kind==Kind.Station)Dispatch(f,m);
                else if(m.Kind==Kind.Generator)Fuel(f,m);
                else if(m.Kind==Kind.Outside)ServeClient(f,m);
                else if(Consumes(m.Kind))Launch(f,m,net.Spray?net.Sprayer:null);
            }
        }
        // Keep a little room so finished products can always return.
        int Room(int item){return Math.Min(net.Stock.Free-64,router.Goal(net,item)-net.Stock.Get(item));}
        void Mine(PlanetFactory f,Member m){
            var pool=f.factorySystem.minerPool;int id=f.entityPool[m.Entity].minerId;
            int item=pool[id].productId;m.Busy=false;
            if(item<=0)return;
            int take=Math.Min(pool[id].productCount,Room(item));
            if(take>0){
                int got=net.Stock.Put(item,take,0);pool[id].productCount-=got;m.Busy=got>0;router.Note(item,got);
            }
            router.Source(item,m.Busy,Supply.MineRate(ref pool[id],f.veinPool,GameMain.history.miningSpeedScale));
        }
        void Study(PlanetFactory f,Member m,Sprayer sprayer){
            var lab=f.factorySystem.labPool[f.entityPool[m.Entity].labId];
            m.Busy=lab.replicating;
            int proto=f.entityPool[m.Entity].protoId;var desc=LDB.items.Select(proto).prefabDesc;
            // A lab may stand for several, see the companion plugin "MachineUpgrade".
            int size=desc==null || desc.labAssembleSpeed<=0?1:Math.Max(1,lab.speed/desc.labAssembleSpeed);
            if(lab.techId>0)for(int i=0;i<LabComponent.matrixIds.Length && i<LabComponent.matrixPoints.Length;i++)
                router.Use(LabComponent.matrixIds[i],LabComponent.matrixPoints[i]*(double)GameMain.history.techSpeed*(desc!=null && desc.labResearchSpeed>0?desc.labResearchSpeed:1)*size,proto);
            int lack=LabFeed.Fill(net.Stock,LabComponent.matrixIds,LabComponent.matrixPoints,lab.matrixServed,lab.matrixIncServed,sprayer,LabFeed.Hold*size);
            m.Reason=lack==0?"":"缺 "+Label(lack);
        }
        // A demanded slot delivers into the network, a supplied slot is refilled from it.
        void Dispatch(PlanetFactory f,Member m){
            var s=f.transport.stationPool[f.entityPool[m.Entity].stationId];
            m.Busy=false;if(s==null || s.storage==null)return;
            lock(s.storage)for(int i=0;i<s.storage.Length;i++){
                int item=s.storage[i].itemId;if(item<=0)continue;
                bool give=s.storage[i].localLogic==ELogisticStorage.Supply || s.storage[i].remoteLogic==ELogisticStorage.Supply;
                bool want=s.storage[i].localLogic==ELogisticStorage.Demand || s.storage[i].remoteLogic==ELogisticStorage.Demand;
                if(s.isVeinCollector){want=true;give=false;}
                if(want==give)continue;
                if(want){
                    int n=Math.Min(s.storage[i].count,Math.Min(400,Room(item)));
                    if(n>0){
                        int inc=StationFlow.Share(s.storage[i].inc,n,s.storage[i].count);
                        int got=net.Stock.Put(item,n,inc);
                        s.storage[i].count-=got;s.storage[i].inc-=inc;m.Busy=true;router.Deliver(item,got);
                    }
                    router.Source(item,n>0,0,true);
                }else{
                    // Leave half of the stock limit for machines and the player.
                    int spare=net.Stock.Get(item)-net.CapOf(item)/2;
                    int n=Math.Min(400,Math.Min(spare,s.storage[i].max-s.storage[i].count));
                    if(n<=0)continue;
                    int inc;n=net.Stock.Take(item,n,out inc);
                    s.storage[i].count+=n;s.storage[i].inc+=inc;m.Busy=n>0;
                }
            }
        }
        void SetLinked(PlanetFactory f,int id,Kind kind,bool on){
            var e=f.entityPool[id];long key=Net.Key(f.planetId,id);
            var spot=new Spot(e.pos.x,e.pos.y,e.pos.z);
            var map=kind==Kind.Station?net.Stations:net.Excluded;
            if(on==(kind==Kind.Station))map[key]=spot;else map.Remove(key);
            note=on?"已接入网络":"已断开，机器内的物品保留";
            Refresh(f.planetId);Scan(false);
        }
        // Optional per-item backpack minimum, off unless the player sets one.
        void CarryItems(long now){
            if(now<nextCarry && now>nextCarry-60)return;
            nextCarry=now+30;
            On(Near,CarryNear);
        }
        // Restocking is automatic, so it only draws on the network here.
        void CarryNear(){
            var player=GameMain.mainPlayer;
            if(net.Paused || !Known(Research.Restock) || player.factory==null || !worlds.ContainsKey(player.factory.planetId))return;
            foreach(var p in net.Rules){
                if(p.Value.Carry<=0)continue;
                int need=p.Value.Carry-player.packageUtility.GetPackageItemCountIncludeHandItem(p.Key);
                if(need>0 && net.Stock.Get(p.Key)>0)Withdraw(p.Key,Math.Min(need,400));
            }
        }
        // 0.3 attached one crafted part per machine. Return those parts and keep the
        // player's stock targets. The machines themselves rejoin through coverage.
        void MigrateInterfaces(){
            if(net.Nodes.Count==0)return;
            int removed=0;
            for(int i=net.Nodes.Count-1;i>=0;i--){
                var p=net.Nodes[i];
                if(p.Kind!=Kind.Import && p.Kind!=Kind.Craft && p.Kind!=Kind.Lab && p.Kind!=Kind.Research)continue;
                var f=Factory(p.Planet);if(f==null)continue;
                for(int t=1;t<=p.Tier;t++){
                    var parts=Costs.Refund(p,t);
                    for(int j=0;j<parts.Length;j+=2)net.Stock.Return(parts[j],parts[j+1],0);
                }
                EntityData e;
                if(Host(f,p,out e)){
                    int item=0;
                    if(e.minerId>0)item=f.factorySystem.minerPool[e.minerId].productId;
                    else{
                        var r=LDB.recipes.Select(ActiveRecipe(f,e));
                        if(r!=null && r.Results!=null && r.Results.Length>0)item=r.Results[0];
                    }
                    if(p.Kind==Kind.Import && p.Target==0)net.Excluded[p.Key]=new Spot(p.X,p.Y,p.Z);
                    else if(item>0 && p.Target>0 && !(p.Kind==Kind.Import && p.Target==400))
                        net.SetCap(item,net.Custom(item)?Math.Max(net.CapOf(item),p.Target):p.Target);
                    migrated.Add(new KeyValuePair<int,Spot>(p.Planet,new Spot(p.X,p.Y,p.Z)));
                }
                net.Nodes.RemoveAt(i);removed++;
            }
            if(removed>0)Logger.LogInfo("AE | returned materials for "+removed+" machine interfaces from an older save");
        }
        void ReportMigration(){
            if(migrated.Count==0 || worlds.Count==0)return;
            int outside=0;
            foreach(var p in migrated){
                World w;
                if(!worlds.TryGetValue(p.Key,out w) || !Reach.Covers(w.Zones,p.Value.X,p.Value.Y,p.Value.Z))outside++;
            }
            note="旧接口已拆解入库"+(outside>0?"，"+outside+" 台机器在范围外，请补建网络接入点":"");
            UIRealtimeTip.Popup("AE  "+note,false,0);migrated.Clear();
        }
        void RecycleCards(){
            if(!registered || deviceError!="" || net.Stock.Limit==0)return;
            var bag=GameMain.mainPlayer.package;int total=0;
            foreach(var kind in Devices.Sockets){
                int id=Devices.Chip(kind),inc;
                int n=bag.TakeItem(id,bag.GetItemCount(id),out inc);
                n+=net.Stock.Take(id,int.MaxValue,out inc);
                if(n<=0)continue;
                var parts=Costs.For(kind,1,false);
                for(int j=0;j<parts.Length;j+=2)net.Stock.Return(parts[j],parts[j+1]*n,0);
                total+=n;
            }
            if(total>0){note="旧接口零件已拆解入库 ×"+total;UIRealtimeTip.Popup("AE  "+note,false,0);}
        }
    }
}
