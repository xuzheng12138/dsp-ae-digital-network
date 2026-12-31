using System;
using System.Collections.Generic;

namespace AE {
    // What controller II and IV add: fuel for generators, ammunition for launchers.
    public sealed partial class Plugin {
        // Surplus from byproducts, wood and plants burns by default. So do fuel rods,
        // which have no other automatic outlet. Anything else needs the player's word.
        int FuelMode(ItemProto p){
            int mode=net.FuelOf(p.ID);if(mode!=0)return mode;
#if RING
            if(p.ID==EnergyShard)return Supply.Off;
#endif
            if(p.FuelType!=1)return Supply.Always;
            Line l;return p.ID==1030 || p.ID==1031 || router.Lines.TryGetValue(p.ID,out l) && l.Shared?Supply.Surplus:Supply.Off;
        }
        int Burnable(int item){
            var p=LDB.items.Select(item);if(p==null)return 0;
            return Supply.Spare(net.Stock.Get(item),router.Goal(net,item),FuelMode(p));
        }
        int BurnerChoice(PlanetFactory f,int entity,int[] needs){
            var pos=f.entityPool[entity].pos;
            int item=net.BurnerFuel(Net.Key(f.planetId,entity),pos.x,pos.y,pos.z);
            return item>0 && needs!=null && Array.IndexOf(needs,item)>=0 && LDB.items.Select(item)!=null?item:0;
        }
        List<FuelRow> FuelList(int[] needs){
            var rows=new List<FuelRow>();if(needs==null)return rows;
            foreach(int item in needs){
                if(item<=0 || LDB.items.Select(item)==null)continue;
                int stock=net.Stock.Get(item);
                if(stock>0 || router.Lines.ContainsKey(item) || GameMain.history.ItemUnlocked(item))rows.Add(new FuelRow{Item=item,Name=Label(item),Stock=stock});
            }
            // A fixed order, so nothing moves under the cursor while stock changes.
            rows.Sort(delegate(FuelRow x,FuelRow y){return x.Item.CompareTo(y.Item);});return rows;
        }
        List<Member> Alike(PlanetFactory f,Member m){
            var same=new List<Member>();World w;if(!worlds.TryGetValue(f.planetId,out w))return same;
            int proto=f.entityPool[m.Entity].protoId;
            foreach(var o in w.Members)if(o.Kind==Kind.Generator && o.Linked && Same(f,o.Entity,o.Pos) && f.entityPool[o.Entity].protoId==proto)same.Add(o);
            return same;
        }
        void PickFuel(PlanetFactory f,Member m,int item){
            var targets=fuelAll?Alike(f,m):new List<Member>{m};
            foreach(var o in targets)net.SetBurner(Net.Key(f.planetId,o.Entity),new Spot(o.Pos.x,o.Pos.y,o.Pos.z),item);
            note=(fuelAll?targets.Count+" 台":"")+(item==0?"自动选择燃料":"只烧"+Label(item));
        }
        static int[] Fuels(PlanetFactory f,int mask){
            var all=ItemProto.fuelNeeds;var normal=all==null || mask<=0 || mask>=all.Length?null:all[mask];
#if RING
            return RingFuels(f,mask,normal);
#else
            return normal;
#endif
        }
        void ScanConsumers(World w){
            var f=w.Factory;int tier=w.Core.Tier;
            if(tier>=Net.FuelTier){
                var gens=f.powerSystem.genPool;
                for(int i=1;i<f.powerSystem.genCursor;i++)
                    if(gens[i].id==i && gens[i].fuelMask>0 && !gens[i].gamma)Include(w,gens[i].entityId,Kind.Generator,HasSorter(f,gens[i].entityId));
            }
            if(tier<Net.LaunchTier)return;
            var sys=f.factorySystem;
            for(int i=1;i<sys.ejectorCursor;i++)if(sys.ejectorPool[i].id==i)Include(w,sys.ejectorPool[i].entityId,Kind.Ejector,HasSorter(f,sys.ejectorPool[i].entityId));
            for(int i=1;i<sys.siloCursor;i++)if(sys.siloPool[i].id==i)Include(w,sys.siloPool[i].entityId,Kind.Silo,HasSorter(f,sys.siloPool[i].entityId));
        }
        void Fuel(PlanetFactory f,Member m){
            var pool=f.powerSystem.genPool;int id=f.entityPool[m.Entity].powerGenId;
            var needs=Fuels(f,pool[id].fuelMask);m.Busy=false;
            int hold=pool[id].fuelMask==1?5:2,chosen=BurnerChoice(f,m.Entity,needs);
            bool ready=chosen==0 || pool[id].fuelId==chosen || Supply.Unload(ref pool[id],net.Stock);
            if(ready && pool[id].fuelCount<hold && needs!=null){
                int best=0,most=0;
                if(chosen>0){
                    // The player asked for this fuel, so it burns without any reserve.
                    best=chosen;most=net.Stock.Get(chosen);
                }else if(pool[id].fuelCount>0){best=pool[id].fuelId;most=Burnable(best);}
                else foreach(int item in needs){
                    if(item<=0 || net.Stock.Get(item)==0)continue;
                    int spare=Burnable(item);if(spare>most){most=spare;best=item;}
                }
                m.Busy=most>0 && Supply.Refuel(ref pool[id],net.Stock,best,most,hold)>0;
            }
            m.Product=chosen>0?chosen:pool[id].fuelId;
            var fuel=m.Product>0?LDB.items.Select(m.Product):null;
            // Surplus burns only when there is some, so it is no demand to plan for.
            if(fuel!=null && fuel.HeatValue>0 && (chosen>0 || FuelMode(fuel)==Supply.Always))router.Use(m.Product,3600.0*pool[id].useFuelPerTick/fuel.HeatValue,f.entityPool[m.Entity].protoId);
            m.Reason=pool[id].fuelCount>0 || pool[id].fuelEnergy>0?"":chosen>0?Label(chosen)+"不足":"没有可烧的燃料";
        }
        void Launch(PlanetFactory f,Member m,Sprayer sprayer){
            var e=f.entityPool[m.Entity];
            if(m.Kind==Kind.Ejector){
                var pool=f.factorySystem.ejectorPool;int id=e.ejectorId;m.Product=pool[id].bulletId;
                if(pool[id].orbitId<=0 && !pool[id].autoOrbit){m.Reason="未设轨道";m.Busy=false;return;}
                router.Use(m.Product,Supply.FireRate(pool[id].chargeSpend,pool[id].coldSpend),e.protoId);
                m.Busy=Supply.Load(net.Stock,m.Product,ref pool[id].bulletCount,ref pool[id].bulletInc,10,sprayer)>0;
                m.Reason=pool[id].bulletCount>0?"":"缺 "+Label(m.Product);
            }else{
                var pool=f.factorySystem.siloPool;int id=e.siloId;m.Product=pool[id].bulletId;
                if(!pool[id].hasNode){m.Reason="没有待建节点";m.Busy=false;return;}
                router.Use(m.Product,Supply.FireRate(pool[id].chargeSpend,pool[id].coldSpend),e.protoId);
                m.Busy=Supply.Load(net.Stock,m.Product,ref pool[id].bulletCount,ref pool[id].bulletInc,3,sprayer)>0;
                m.Reason=pool[id].bulletCount>0?"":"缺 "+Label(m.Product);
            }
        }
        static bool Consumes(Kind kind){return kind==Kind.Generator || kind==Kind.Ejector || kind==Kind.Silo;}
        int BestTier(){int tier=0;foreach(var w in worlds.Values)if(w.Net==net && w.Core!=null)tier=Math.Max(tier,w.Core.Tier);return tier;}
        // Zero when the item is no fuel or no controller can use it yet.
        int FuelChoice(int item,int tier){
            if(tier<Net.FuelTier)return 0;
            var p=LDB.items.Select(item);return p==null || p.FuelType<=0?0:FuelMode(p);
        }
        void ITerminal.StepFuel(int item){
            var p=LDB.items.Select(item);if(p==null || p.FuelType<=0)return;
            int mode=FuelMode(p)%3+1;
            net.SetFuel(item,mode);
            note=Label(item)+(mode==Supply.Off?"不会拿去发电":mode==Supply.Surplus?"只烧超出上限的部分":"直接拿去发电，不留库存");
        }
    }
}
