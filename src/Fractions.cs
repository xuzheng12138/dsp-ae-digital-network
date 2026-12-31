using System;

namespace AE {
    // Fractionators in range that no belt touches.
    public sealed partial class Plugin {
        static int Stack {get{return Math.Max(1,Math.Min(4,GameMain.history.stationPilerLevel));}}
        void ScanFractions(World w){
            var sys=w.Factory.factorySystem;
            for(int i=1;i<sys.fractionatorCursor;i++)if(sys.fractionatorPool[i].id==i)
                Include(w,sys.fractionatorPool[i].entityId,Kind.Fraction,Fraction.Belted(ref sys.fractionatorPool[i]));
        }
        string LinkFraction(World w,Member m,int id){
            if(id<=0)return "设备类型不符";
            var pool=w.Factory.factorySystem.fractionatorPool;
            if(Fraction.Belted(ref pool[id])){w.NextScan=0;return "已接传送带";}
#if RING
            if(RingActive && net.CanRun){
                int want=RingFluid(pool[id].fluidId,pool[id].productId);
                if(want<=0)return "缺原液或产物已满";
                if(want!=pool[id].fluidId)ChangeFluid(w.Factory,ref pool[id],want);
            }
#endif
            if(pool[id].fluidId<=0){
                var all=RecipeProto.fractionatorRecipes;
                if(all==null || all.Length==0)return "没有可用配方";
                if(!GameMain.history.RecipeUnlocked(all[0].ID))return "配方未解锁";
                pool[id].SetRecipe(all[0].Items[0],w.Factory.entitySignPool);
            }
            int fluid=pool[id].fluidId,product=pool[id].productId;
            if(fluid<=0 || product<=0)return "没有可用配方";
            Pattern p;if(!recipes.TryGetValue(-fluid,out p)){p=new Pattern(-fluid,new[]{fluid},new[]{1},new[]{product},new[]{1});recipes[-fluid]=p;}
            var x=m.Machine;if(x==null)x=m.Machine=new Machine{Loop=true,Productive=true,Served=new int[1],Spray=new int[1],Produced=new int[1]};
            int stack=Stack;x.Recipe=p;x.Buffer=Fraction.Belt*stack;x.Pace=Fraction.PerMinute(ref pool[id],stack);
            Fraction.Read(ref pool[id],x);m.Product=product;return "";
        }
        void StoreFractions(){
            foreach(var w in worlds.Values)if(w.Net==net)foreach(var m in w.Members)if(m.Kind==Kind.Fraction && m.Linked){
                var pool=w.Factory.factorySystem.fractionatorPool;
                Fraction.Write(ref pool[w.Factory.entityPool[m.Entity].fractionatorId],m.Machine,Stack);
            }
        }
        // Every frame, because the output side of the machine only holds a fraction of a second.
        void TurnFractions(){
            int stack=Stack;
            foreach(var w in worlds.Values)foreach(var m in w.Members)if(m.Kind==Kind.Fraction && m.Linked && m.Machine.Flow && Same(w.Factory,m.Entity,m.Pos)){
                int id=w.Factory.entityPool[m.Entity].fractionatorId;var pool=w.Factory.factorySystem.fractionatorPool;
                if(id>0 && !Fraction.Belted(ref pool[id]))Fraction.Turn(ref pool[id],stack);
            }
        }
    }
}
