using System;
using HarmonyLib;

namespace AE {
    public sealed partial class Plugin {
        // The panel recounts on a worker thread. The network is counted once, on its
        // home planet, so totals over several planets stay correct.
        [ThreadStatic] static bool countingFactory;
        static bool statWarning;
        void HookStatistics(){
            try{
                var full=AccessTools.Method(typeof(ProductionExtraInfoCalculator),"CalculateFactory");
                var quick=AccessTools.Method(typeof(ProductionStatistics),"RefreshItemsStorageCountWithFactory");
                if(full==null || quick==null)throw new MissingMethodException("statistics interface changed");
                hooks.Patch(full,prefix:new HarmonyMethod(typeof(Plugin),"BeginFactoryCount"),
                    postfix:new HarmonyMethod(typeof(Plugin),"CountNetworkFull"),finalizer:new HarmonyMethod(typeof(Plugin),"EndFactoryCount"));
                hooks.Patch(quick,postfix:new HarmonyMethod(typeof(Plugin),"CountNetworkQuick"));
                Logger.LogInfo("AE | statistics panel linked to network stock");
            }catch(Exception e){Logger.LogError("AE statistics: "+e);}
        }
        static void BeginFactoryCount(){countingFactory=true;}
        static void EndFactoryCount(){countingFactory=false;}
        static void CountNetworkFull(GameData gameData,PlanetFactory factory){
            CountNetwork(gameData==null || gameData.statistics==null?null:gameData.statistics.production,factory,true);
        }
        static void CountNetworkQuick(ProductionStatistics __instance,PlanetFactory factory){
            if(!countingFactory)CountNetwork(__instance,factory,false);
        }
        static void CountNetwork(ProductionStatistics production,PlanetFactory factory,bool details){
            try{
                if(live==null || production==null || factory==null)return;
                lock(live.sync){
                    if(live.fault!="" )return;
                    var own=live.main.For(factory.planetId);
                    if(own!=null)StockStat.Add(production.factoryStatPool[factory.index],own.Stock,details);
                }
            }catch(Exception e){if(!statWarning){statWarning=true;live.Logger.LogError("AE statistics: "+e);}}
        }
    }
}
