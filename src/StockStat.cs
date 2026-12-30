using System.Collections.Generic;

namespace AE {
    // Adds network stock to the storage column of the vanilla statistics panel.
    public static class StockStat {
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
