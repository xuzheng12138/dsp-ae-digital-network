using System;

namespace AE {
    // Fills vanilla generators and launchers from stock. The game burns and fires.
    public static class Supply {
        public const int Off=1,Surplus=2,Always=3;
        // How much of a fuel may burn. Surplus leaves the limit in stock, always leaves nothing.
        public static int Spare(int stock,int goal,int mode){
            return mode==Surplus?Math.Max(0,stock-goal):mode==Always?stock:0;
        }
        // A generator holds one kind of fuel. Another one may follow once it is used up.
        public static int Refuel(ref PowerGeneratorComponent g,Vault stock,int item,int most,int hold){
            if(item<=0 || g.fuelCount>0 && g.fuelId!=item)return 0;
            int inc,got=stock.Take(item,Math.Min(most,hold-g.fuelCount),out inc);
            if(got<=0)return 0;
            if(g.fuelCount<=0)g.SetNewFuel(item,(short)got,(short)inc);
            else{g.fuelCount+=(short)got;g.fuelInc+=(short)inc;}
            return got;
        }
        // Hands the waiting fuel back before a change. The unit already burning stays.
        public static bool Unload(ref PowerGeneratorComponent g,Vault stock){
            if(g.fuelCount<=0)return true;
            int inc=StationShare(g.fuelInc,Math.Min(g.fuelCount,stock.Free),g.fuelCount),n=stock.Put(g.fuelId,Math.Min(g.fuelCount,stock.Free),inc);
            g.fuelCount-=(short)n;g.fuelInc-=(short)inc;
            if(g.fuelCount>0)return false;
            g.fuelId=0;g.fuelInc=0;return true;
        }
        static int StationShare(int points,int part,int whole){return whole<=0 || part<=0?0:points*part/whole;}
        // Items per minute at full power, by the same terms as the vanilla miner.
        public static double MineRate(ref MinerComponent m,VeinData[] veins,double scale){
            double rate=m.period<=0?0:3600.0*m.speed*scale/m.period;
            if(m.type==EMinerType.Vein)return rate*m.veinCount;
            if(m.type!=EMinerType.Oil)return rate;
            int v=m.veinCount>0 && m.veins!=null?m.veins[0]:0;
            return v>0 && veins!=null && v<veins.Length?rate*veins[v].amount*VeinData.oilSpeedMultiplier:0;
        }
        // Shots per minute while the launcher always has a target.
        public static double FireRate(int charge,int cold){return charge+cold<=0?0:36000000.0/((double)charge+cold);}
        static readonly int[] one=new int[1],add=new int[1];
        public static int Load(Vault stock,int item,ref int count,ref int points,int hold,Sprayer sprayer){
            if(item<=0 || count>=hold)return 0;
            int inc,got=stock.Take(item,hold-count,out inc);
            if(got<=0)return 0;
            if(sprayer!=null){one[0]=got;add[0]=inc;sprayer.Coat(stock,one,add,1,null);inc=add[0];}
            count+=got;points+=inc;return got;
        }
    }
}
