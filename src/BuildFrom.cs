using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace AE {
    public sealed partial class Plugin {
        BuildSupply supply;
        static FieldInfo buildBar;
        bool supplyFailed;
        int prebuildCheck,recentItem,recentUntil;
        readonly Dictionary<int,int> pending=new Dictionary<int,int>();
        readonly HashSet<int> building=new HashSet<int>();
        void HookBuilding(){
            try{
                buildBar=AccessTools.Field(typeof(UIBuildMenu),"protos");
                var click=AccessTools.Method(typeof(UIBuildMenu),"OnChildButtonClick");
                var update=AccessTools.Method(typeof(UIBuildMenu),"_OnUpdate");
                if(buildBar==null || click==null || update==null)throw new MissingMethodException("build menu interface changed");
                hooks.Patch(click,prefix:new HarmonyMethod(typeof(Plugin),"LendToBuild"));
                hooks.Patch(update,postfix:new HarmonyMethod(typeof(Plugin),"ShowBuildStock"));
                Logger.LogInfo("AE | build menu linked to network stock");
            }catch(Exception e){Logger.LogError("AE building supply: "+e);}
        }
        BuildSupply Supplying(){
            if(supplyFailed || !Ready || conflict || fault!="")return null;
            var player=GameMain.mainPlayer;
            if(player.package==null || player.factory==null)return null;
            var shelf=Shelf();
            if(supply==null || supply.Bag!=player.package || !((Shelves)supply.Stock).Same(shelf)){
                if(supply!=null && supply.Bag==player.package)supply.Settle(new int[0]);
                supply=shelf.Count==0?null:new BuildSupply(new Shelves(shelf),player.package);
            }
            return supply;
        }
        bool SupplyBuilding(int item){
            lock(sync){
                var s=Supplying();if(s==null || item<=0)return false;
                recentItem=item;recentUntil=Time.frameCount+5;
                int n=s.Lend(item,BuildSupply.Stack(item));
                if(n>0)GameMain.mainPlayer.packageUtility.Count();
                return n>0;
            }
        }
        static ItemProto InBuildBar(int category,int index){
            var bar=buildBar==null?null:buildBar.GetValue(null) as ItemProto[,];
            return bar==null || category<0 || index<0 || category>=bar.GetLength(0) || index>=bar.GetLength(1)?null:bar[category,index];
        }
        static void LendToBuild(UIBuildMenu __instance,int index){
            if(live==null)return;
            try{
                var item=InBuildBar(__instance.currentCategory,index);
                if(item!=null && GameMain.mainPlayer.inhandItemCount==0)live.SupplyBuilding(item.ID);
            }catch(Exception e){live.StopSupply(e);}
        }
        void StopSupply(Exception e){supplyFailed=true;Logger.LogError("AE building supply stopped: "+e);}
        // Runs every frame, outside the simulation.
        void SupplyTick(){
            if(supplyFailed)return;
            try{
                lock(sync){
                    var s=Supplying();if(s==null)return;
                    var player=GameMain.mainPlayer;
                    bool changed=false;
                    if(Time.frameCount>=prebuildCheck){prebuildCheck=Time.frameCount+20;CountPending(player.factory);}
                    building.Clear();
                    foreach(var p in pending){
                        building.Add(p.Key);
                        changed|=s.Lend(p.Key,Math.Min(p.Value,BuildSupply.Stack(p.Key)))>0;
                    }
                    // An item id without a count is a building chosen for placement.
                    int chosen=player.inhandItemCount==0?player.inhandItemId:0;
                    if(chosen>0 && chosen<StorageComponent.itemStackCount.Length){
                        building.Add(chosen);changed|=s.Lend(chosen,BuildSupply.Stack(chosen))>0;
                    }
                    if(Time.frameCount<recentUntil)building.Add(recentItem);
                    s.Settle(building);
                    if(changed)player.packageUtility.Count();
                }
            }catch(Exception e){StopSupply(e);}
        }
        // Blueprint parts wait in the world until the player carries them.
        void CountPending(PlanetFactory f){
            pending.Clear();
            if(f.prebuildCount<=0)return;
            var pool=f.prebuildPool;
            for(int i=1;i<f.prebuildCursor && i<pool.Length;i++){
                if(pool[i].id!=i || pool[i].itemRequired<=0 || pool[i].protoId<=0)continue;
                int n;pending.TryGetValue(pool[i].protoId,out n);pending[pool[i].protoId]=n+pool[i].itemRequired;
            }
        }
        // The game writes backpack counts below its buttons. Add the network to them.
        static void ShowBuildStock(UIBuildMenu __instance){
            if(live==null || live.supplyFailed || __instance.childButtons==null || __instance.childNumTexts==null)return;
            try{
                lock(live.sync){
                    if(live.Supplying()==null)return;
                    var player=GameMain.mainPlayer;
                    for(int i=0;i<__instance.childButtons.Length && i<__instance.childNumTexts.Length;i++){
                        var button=__instance.childButtons[i];var text=__instance.childNumTexts[i];
                        int slot;
                        if(button==null || text==null || !button.name.StartsWith("button-") || !Int32.TryParse(button.name.Substring(7),out slot))continue;
                        var item=InBuildBar(__instance.currentCategory,slot);
                        int stored=item==null?0:live.Stored(item.ID);
                        if(stored==0 || !GameMain.history.ItemUnlocked(item.ID))continue;
                        string sum=((long)player.packageUtility.GetPackageItemCountIncludeHandItem(item.ID)+stored).ToString();
                        if(text.text!=sum)text.text=sum;
                        if(button.button!=null && !button.button.interactable)button.button.interactable=true;
                    }
                }
            }catch(Exception e){live.StopSupply(e);}
        }
    }
}
