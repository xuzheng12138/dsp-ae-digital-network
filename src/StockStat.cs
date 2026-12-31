using System.Collections.Generic;

namespace AE {
    // Adds network stock to the storage column of the vanilla statistics panel.
    public static class StockStat {
        // The game keeps 600 steps per level, made goods first, used goods 3600 further on.
        // Level 1 covers the last minute, level 3 the last hour in steps of six seconds.
        const int Steps=600,Group=3600,Used=7,Minute=1,Hour=3,StepsPerMinute=10;
        static ProductStat Find(FactoryProductionStat stat,int item){
            if(stat==null || stat.productIndices==null || item<=0 || item>=stat.productIndices.Length)return null;
            int at=stat.productIndices[item];return at<=0 || stat.productPool==null || at>=stat.productPool.Length?null:stat.productPool[at];
        }
        // Pieces of the last minute, whether they reached the network or not.
        public static long Now(FactoryProductionStat stat,int item,bool made){
            var p=Find(stat,item);int k=Minute+(made?0:Used);
            return p==null || p.total==null || k>=p.total.Length?0:p.total[k];
        }
        // Adds the last hour of one planet, oldest step first.
        public static void Hourly(FactoryProductionStat stat,int item,bool made,long[] into){
            var p=Find(stat,item);int from=Hour*Steps+(made?0:Group),k=Hour+(made?0:Group/Steps);
            if(p==null || p.count==null || p.cursor==null || from+Steps>p.count.Length || k>=p.cursor.Length)return;
            int next=((p.cursor[k]%Steps)+Steps)%Steps;
            for(int i=0;i<Steps && i<into.Length;i++)into[i]+=p.count[from+(next+i)%Steps];
        }
        // The best full minute.
        public static long Best(long[] steps){
            long sum=0,best=0;
            for(int i=0;i<steps.Length;i++){sum+=steps[i];if(i>=StepsPerMinute)sum-=steps[i-StepsPerMinute];if(sum>best)best=sum;}
            return best;
        }
        public static void Add(FactoryProductionStat stat,Vault stock,bool details){
            if(stat==null || stat.productIndices==null)return;
            foreach(int item in stock.Keys){
                // Adding an unknown item would create a permanent row in the save.
                if(item>=stat.productIndices.Length || stat.productIndices[item]<=0)continue;
                int n=stock.Get(item);
                stat.AddStorageCount_ThreadSafe(item,n);
                if(details)stat.AddDetailedStorageCount_ThreadSafe(item,EDetailedStorageCountType.Storage,n);
            }
        }
    }
}
