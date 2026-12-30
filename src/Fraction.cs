using System;

namespace AE {
    // A fractionator without belts. The game does the splitting. The network only tops up the
    // fluid, takes the product and lets the unchanged fluid run round again.
    public static class Fraction {
        // The vanilla machine never handles more than thirty stacks per second.
        public const int Belt=30;
        public static bool Belted(ref FractionatorComponent c){return c.belt0>0 || c.belt1>0 || c.belt2>0;}
        public static void Read(ref FractionatorComponent c,Machine x){
            x.Served[0]=c.fluidInputCount;x.Spray[0]=c.fluidInputInc;x.Produced[0]=c.productOutputCount;x.Running=c.isWorking;
        }
        public static void Write(ref FractionatorComponent c,Machine x,int stack){
            c.productOutputCount=x.Produced[0];
            if(c.fluidInputCount==x.Served[0] && c.fluidInputInc==x.Spray[0])return;
            c.fluidInputCount=x.Served[0];c.fluidInputInc=x.Spray[0];c.fluidInputCargoCount=(float)c.fluidInputCount/stack;
        }
        public static void Turn(ref FractionatorComponent c,int stack){
            if(c.fluidOutputCount<=0)return;
            c.fluidInputCount+=c.fluidOutputCount;c.fluidInputInc+=c.fluidOutputInc;c.fluidOutputCount=0;c.fluidOutputInc=0;
            c.fluidInputCargoCount=(float)c.fluidInputCount/stack;
        }
        // Products per minute at full power. Proliferator raises the chance.
        public static double PerMinute(ref FractionatorComponent c,int stack){
            int level=c.fluidInputCount<=0?0:Math.Min(c.fluidInputInc/c.fluidInputCount,Cargo.accTableMilli.Length-1);
            return 60.0*Belt*stack*c.produceProb*(1+Cargo.accTableMilli[Math.Max(0,level)]);
        }
    }
}
