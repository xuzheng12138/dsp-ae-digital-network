using System;
using System.Reflection;
using HarmonyLib;

namespace AE {
    public sealed partial class Plugin {
        static FieldInfo pickedRecipe;
        // Only a click on the craft button may move goods out of the network.
        static bool clickingCraft;
        // The open window asks for its craftable count constantly, so the answers are reused briefly.
        static readonly System.Collections.Generic.Dictionary<long,int> shownCounts=new System.Collections.Generic.Dictionary<long,int>();
        static int shownUntil;
        static bool ShowingCount(MechaForge forge){
            var root=UIRoot.instance;var window=root==null || root.uiGame==null?null:root.uiGame.replicator;
            return window!=null && window.active && !window.isInstantItem &&
                GameMain.mainPlayer!=null && GameMain.mainPlayer.mecha.forge==forge;
        }
        void HookReplicator(){
            try{
                pickedRecipe=AccessTools.Field(typeof(UIReplicatorWindow),"selectedRecipe");
                var click=AccessTools.Method(typeof(UIReplicatorWindow),"OnOkButtonClick");
                var predict=AccessTools.Method(typeof(MechaForge),"PredictTaskCount");
                var add=AccessTools.Method(typeof(MechaForge),"AddTask");
                if(pickedRecipe==null || click==null || predict==null || add==null)throw new MissingMethodException("replicator interface changed");
                hooks.Patch(predict,postfix:new HarmonyMethod(typeof(Plugin),"PredictWithNetwork"));
                hooks.Patch(add,prefix:new HarmonyMethod(typeof(Plugin),"LendToCraft"),finalizer:new HarmonyMethod(typeof(Plugin),"SettleCraft"));
                hooks.Patch(click,prefix:new HarmonyMethod(typeof(Plugin),"BeginCraftClick"),finalizer:new HarmonyMethod(typeof(Plugin),"EndCraftClick"));
                Logger.LogInfo("AE | replicator linked to network stock");
            }catch(Exception e){Logger.LogError("AE replicator: "+e);}
        }
        HandCraft Crafting(){
            if(!Ready || conflict || fault!="" || GameMain.mainPlayer.package==null)return null;
            var shelf=Shelf();if(shelf.Count==0)return null;
            return new HandCraft(new Shelves(shelf),GameMain.mainPlayer.package,GameMain.history);
        }
        static void BeginCraftClick(UIReplicatorWindow __instance,ref bool button_enable){
            clickingCraft=false;
            try{
                if(live==null || __instance.isInstantItem)return;
                lock(live.sync){
                    var craft=live.Crafting();if(craft==null)return;
                    clickingCraft=true;
                    if(!button_enable && craft.Max((RecipeProto)pickedRecipe.GetValue(__instance),1)>0)button_enable=true;
                }
            }catch(Exception e){clickingCraft=false;live.Logger.LogError("AE craft click: "+e);}
        }
        static void EndCraftClick(){clickingCraft=false;}
        static void PredictWithNetwork(MechaForge __instance,int recipeId,int maxShowing,ref int __result){
            if(live==null || __result>=maxShowing)return;
            try{
                if(!clickingCraft){
                    if(!ShowingCount(__instance))return;
                    int frame=UnityEngine.Time.frameCount;
                    if(frame>=shownUntil || shownUntil-frame>10){shownCounts.Clear();shownUntil=frame+10;}
                    long key=((long)recipeId<<32)|(uint)maxShowing;int known;
                    if(!shownCounts.TryGetValue(key,out known)){
                        lock(live.sync){
                            var plan=live.Crafting();
                            known=plan==null?0:plan.Max(LDB.recipes.Select(recipeId),Math.Min(maxShowing,1000));
                        }
                        shownCounts[key]=known;
                    }
                    __result=Math.Max(__result,known);
                    return;
                }
                lock(live.sync){
                    var craft=live.Crafting();if(craft==null)return;
                    __result=Math.Max(__result,craft.Max(LDB.recipes.Select(recipeId),Math.Min(maxShowing,1000)));
                }
            }catch(Exception e){live.Logger.LogError("AE craft count: "+e);}
        }
        static void LendToCraft(int recipeId,int count,ref HandCraft __state){
            if(!clickingCraft)return;
            try{
                lock(live.sync){
                    __state=live.Crafting();
                    if(__state!=null)__state.Lend(LDB.recipes.Select(recipeId),count);
                }
            }catch(Exception e){live.Logger.LogError("AE craft supply: "+e);}
        }
        static void SettleCraft(HandCraft __state){
            shownUntil=0;
            if(__state==null)return;
            try{
                lock(live.sync)__state.Settle();
                if(__state.Lent>0){
                    live.nextUI=0;
                    UIRealtimeTip.Popup("AE  已从网络取用材料 ×"+__state.Lent,false,0);
                }
            }catch(Exception e){live.Logger.LogError("AE craft return: "+e);}
        }
    }
}
