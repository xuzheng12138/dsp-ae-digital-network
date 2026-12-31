#if RING
using System;
using BepInEx.Bootstrap;

namespace AE {
    // Rules of the "OrbitalRing" edition (build.ps1 -Ring). The standard edition contains none of
    // this. Numbers are item ids of OrbitalRing 1.0.27.
    public sealed partial class Plugin {
        const string RingId="org.ProfessorCat305.OrbitalRing";
        const int ChemicalRod=6217,EnergyShard=5206;
        static readonly int[] NoOxygen={ChemicalRod,EnergyShard};
        // Orbital buildings are supplied by the space elevator. Two suppliers would fight over them.
        static readonly int[] Orbital={6257,6261,6264,6265,6501,6513};
        static bool RingActive {get{return Chainloader.PluginInfos.ContainsKey(RingId);}}
        internal static bool RingOwns(int proto){return RingActive && Array.IndexOf(Orbital,proto)>=0;}
        // Thermal plants need oxygen. Elsewhere they only take fuel that brings its own.
        internal static int[] RingFuels(PlanetFactory f,int mask,int[] normal){
            return mask==1 && normal!=null && RingActive && f.planet.type!=EPlanetType.Ocean?NoOxygen:normal;
        }
        // Greenhouses pass goods along their stack, so one sorter keeps the whole stack on belts.
        // Slots 14 and 15 lead to the neighbours below and above.
        static bool StackSorter(PlanetFactory f,int id){
            if(HasSorter(f,id))return true;
            for(int slot=14;slot<=15;slot++){
                int at=id;
                for(int guard=0;guard<256;guard++){
                    bool output;int other,back;f.ReadObjectConn(at,slot,out output,out other,out back);
                    if(other<=0 || other>=f.entityCursor || f.entityPool[other].assemblerId<=0)break;
                    if(HasSorter(f,other))return true;
                    at=other;
                }
            }
            return false;
        }
        // OrbitalRing has several fractionator recipes and an empty machine forgets its fluid. Serve
        // the product that is furthest below its limit, and leave it only once it is full.
        int RingFluid(int now,int product){
            if(now>0 && (product<=0 || net.Stock.Get(product)<router.Goal(net,product)))return now;
            int best=0;double least=now>0?.5:1;
            var all=RecipeProto.fractionatorRecipes;if(all==null)return now;
            foreach(var r in all){
                if(r.Items[0]==now || !GameMain.history.RecipeUnlocked(r.ID) || net.Stock.Get(r.Items[0])<=0)continue;
                int goal=router.Goal(net,r.Results[0]);if(goal<=0)continue;
                double part=net.Stock.Get(r.Results[0])/(double)goal;
                if(part<least){least=part;best=r.Items[0];}
            }
            return best>0?best:now;
        }
        void ChangeFluid(PlanetFactory f,ref FractionatorComponent c,int fluid){
            if(c.fluidId>0){
                net.Stock.Return(c.fluidId,c.fluidInputCount+c.fluidOutputCount,c.fluidInputInc+c.fluidOutputInc);
                net.Stock.Return(c.productId,c.productOutputCount,0);
            }
            c.fluidInputCount=c.fluidInputInc=c.fluidOutputCount=c.fluidOutputInc=c.productOutputCount=0;c.fluidInputCargoCount=0;
            c.SetRecipe(fluid,f.entitySignPool);
        }
    }
}
#endif
