using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.IO;
using BepInEx;
using CommonAPI.Systems;
using CommonAPI.Systems.ModLocalization;
using HarmonyLib;
using UnityEngine;
using xiaoye97;

namespace AE {
    // New ItemProto / ModelProto / RecipeProto IDs are deliberately stable across saves.
    public sealed partial class Plugin {
        readonly ItemProto[] units=new ItemProto[10];
        readonly RecipeProto[] blueprints=new RecipeProto[10];
        readonly ModelProto[] hulls=new ModelProto[10];
        readonly Sprite[] pictures=new Sprite[13];
        readonly ItemProto[] cards=new ItemProto[3];
        readonly RecipeProto[] cardRecipes=new RecipeProto[3];
        readonly Mesh[] bodies=new Mesh[10];
        readonly Material[] skins=new Material[10];
        string deviceError="";
        bool placedReady,registered;
        int tabId;
        static Plugin live;
        Harmony hooks;
        const string HarmonyId="local.ae.factory.network.buildings";
        static readonly BindingFlags Hidden=BindingFlags.Instance|BindingFlags.NonPublic;
        void SetupBuildings(){
            live=this;
            try{
                foreach(var d in Devices.All){
                    string cn="AE · "+d.Title, en="AE "+d.English;
                    string info=d.Effect+"。建成后自动上线，点击建筑查看状态。";
                    LocalizationModule.RegisterTranslation(d.Key,en,cn,"");
                    LocalizationModule.RegisterTranslation(d.Key+"Recipe",en,cn,"");
                    LocalizationModule.RegisterTranslation(d.Key+"_Info","Connects automatically. Click to inspect.",info,"");
                }
                string[] enNames={"Mining Interface","Processing Interface","Matrix Interface"};
                for(int j=0;j<3;j++){
                    string key="AE_Card_"+j;
                    LocalizationModule.RegisterTranslation(key,"AE "+enNames[j],"AE · "+Devices.Cards[j],"");
                    LocalizationModule.RegisterTranslation(key+"Recipe","AE "+enNames[j],"AE · "+Devices.Cards[j],"");
                    LocalizationModule.RegisterTranslation(key+"_D","Obsolete part. Carry it while the network is online to recover its materials.","旧版零件，已不再需要。网络在线时放入背包，会自动拆解并返还材料。","");
                }
                hooks=new Harmony(HarmonyId);
                hooks.Patch(AccessTools.Method(typeof(ModelProto),"Preload"),postfix:new HarmonyMethod(typeof(Plugin),"AfterModelLoad"));
                HookReplicator();HookStatistics();HookBuilding();
                tabId=TabSystem.RegisterTab("local.ae.factory.network:build",new TabData("AE","Icons/Tech/1002"));
                ProtoRegistry.onLoadingFinished+=FinishBuildings;
            }catch(Exception ex){BuildingFailure(ex);}
        }
        void BuildingFailure(Exception e){
            deviceError="建筑注册失败，请查看 LogOutput.log";
            Logger.LogError("AE buildings: "+e);
        }
        static Color32[] DrawChip(int k){
                var colors=new Color32[6400];int tone=Shape.Accent(new[]{0,1,2}[k]);
                for(int y=0;y<80;y++)for(int x=0;x<80;x++){
                    int dx=Math.Abs(x-40),dy=Math.Abs(y-40);
                    if(dx>31||dy>26||dx+dy>50)continue;
                    int co=dx>27||dy>22?0xa1b6c7:0x173242;
                    if(dy>20&&dx<=22 && x%6<3)co=0xe4b14f;
                    if(dx<22&&dy<15)co=0x081726;
                    if(dx<19&&dy<3 || dx<4&&dy<12 || dy<12 && (dx==17 || dx==18))co=tone;
                    if(y<22 && y>17 && x>20 && x<25+10*k)co=tone;
                    colors[y*80+x]=new Color32((byte)(co>>16),(byte)(co>>8),(byte)co,255);
                }
                return colors;
        }
        void LoadPictures(){
            byte[] data=null;
            try{
                using(var stream=typeof(Plugin).Assembly.GetManifestResourceStream("AE.icons")){
                    if(stream!=null)using(var r=new BinaryReader(stream))data=r.ReadBytes(IconPixels.Bytes*Devices.All.Length);
                }
            }catch(Exception ex){Logger.LogWarning("AE icon resource unavailable: "+ex.Message);}
            int loaded=0;
            for(int k=0;k<pictures.Length;k++){
                try{
                    Color32[] pixels=k<Devices.All.Length?IconPixels.Decode(data,k):DrawChip(k-Devices.All.Length);
                    if(pixels==null)continue;
                    var icon=IconSprite(pixels,k<10?Devices.All[k].Key:"AE_Card_"+(k-10));
                    pictures[k]=icon;loaded++;
                }catch(Exception ex){
                    Logger.LogWarning("AE icon "+k+" unavailable, keeping the built-in fallback: "+ex.Message);
                }
            }
            Logger.LogInfo("AE | icons "+loaded+"/"+pictures.Length+" (base layer loaded, mipmaps generated)");
        }
        void CardIcons(int j){
            if(pictures[10+j]==null)return;
            var f=typeof(ItemProto).GetField("_iconSprite",Hidden);
            var r=typeof(RecipeProto).GetField("_iconSprite",Hidden);
            if(f!=null)f.SetValue(cards[j],pictures[10+j]);
            if(r!=null)r.SetValue(cardRecipes[j],pictures[10+j]);
        }
        void ApplyIcons(int k){
            if(pictures[k]==null)return;
            var f=typeof(ItemProto).GetField("_iconSprite",Hidden);
            var r=typeof(RecipeProto).GetField("_iconSprite",Hidden);
            if(f!=null && units[k]!=null)f.SetValue(units[k],pictures[k]);
            if(r!=null && blueprints[k]!=null)r.SetValue(blueprints[k],pictures[k]);
            if(hulls[k]!=null)hulls[k].OverrideIconSprite(pictures[k]);
        }
        static void Occupied(Proto proto,HashSet<int> taken){
            if(proto==null)return;
            var item=proto as ItemProto;
            if(item!=null && item.BuildIndex>0)taken.Add(item.BuildIndex);
            bool clash=item!=null?(proto.ID>=Devices.FirstItem && proto.ID<Devices.FirstItem+13):
                proto is RecipeProto?(proto.ID>=Devices.FirstRecipe && proto.ID<Devices.FirstRecipe+13):
                proto is ModelProto && proto.ID>=Devices.FirstModel && proto.ID<Devices.FirstModel+10;
            if(clash)throw new InvalidOperationException("ID occupied: "+proto.GetType().Name+" "+proto.ID);
        }
        void RegisterBuildings(){
            if(deviceError!="" || registered)return;
            try{
                var occupied=new HashSet<int>();
                ItemProto depot=null,tower=null;
                foreach(var a in LDB.items.dataArray){
                    Occupied(a,occupied);
                    if(a==null)continue;
                    if(a.ID==2101)depot=a;
                    if(a.ID==2201)tower=a;
                }
                foreach(var a in LDB.recipes.dataArray)Occupied(a,occupied);
                foreach(var a in LDB.models.dataArray)Occupied(a,occupied);
                var pending=typeof(LDBTool).GetField("TotalDict",BindingFlags.Static|BindingFlags.NonPublic);
                var sets=pending==null?null:pending.GetValue(null) as IEnumerable;
                if(sets!=null)foreach(IEnumerable set in sets)foreach(object p in set)Occupied(p as Proto,occupied);
                if(depot==null || tower==null || tabId<1)throw new InvalidOperationException("Unknown construction catalogue");
                ModelProto source=null;
                foreach(var m in LDB.models.dataArray)if(m!=null && m.ID==depot.ModelIndex)source=m;
                if(source==null || String.IsNullOrEmpty(source.PrefabPath))throw new InvalidOperationException("Collision base unavailable");
                storageCategory=depot.BuildIndex/100;
                if(storageCategory<=0 || storageCategory>12)storageCategory=2;
                LoadPictures();LoadTopicIcons();ApplyTopicIcons();
                // Reserve room before any ItemProto.Preload can index the models. All
                // hosts have separate descriptors, using the game's depot placement rules.
                EnsureModelSpace();
                foreach(var d in Devices.All){
                    int i=d.Index;
                    int grid=ProtoRegistry.GetGridIndex(tabId,i%4+1,i/4+1);
                    // All devices share our extra row. Never claim the original shortcut cells.
                    const int slot=0;
                    ItemProto a=ProtoRegistry.RegisterItem(d.Item,d.Key,d.Key+"_Info",depot.IconPath,grid,20,EItemType.Logistics);
                    units[i]=a;
                    if(a.ID!=d.Item)throw new InvalidOperationException("AE device ID remapped "+a.ID);
                    var m=ProtoRegistry.RegisterModel(d.Model,a,source.PrefabPath,null,new int[0],slot);
                    hulls[i]=m;
                    if(m.ID!=d.Model)throw new InvalidOperationException("AE model ID remapped "+m.ID);
                    m.ObjectType=EObjectType.Entity;m.RendererType=0;m.RotSymmetry=d.IsRack?2:4;
                    m.HpMax=source.HpMax>0?source.HpMax:30000;m.OverrideName=d.Key;m.SID="";
                    m.RuinId=0;m.RuinCount=0;m.RuinLifeTime=0;m.RuinType=0;
                    a.Type=EItemType.Logistics;a.SID="";a.Grade=0;a.Upgrades=new int[0];a.HpMax=depot.HpMax;
                    a.IconTag="aeu"+i;a.BuildMode=1;a.UnlockKey=0;a.PreTechOverride=0;
                    a.ModelIndex=m.ID;a.ModelCount=1;a.IsEntity=true;a.CanBuild=true;a.Productive=false;
                    LDB.models.modelArray[m.ID]=m;
                    ApplyIcons(i);
                }
                foreach(var d in Devices.All){
                    int i=d.Index;int[] price=d.Materials();
                    int[] items=new int[price.Length/2],counts=new int[price.Length/2];
                    for(int j=0;j<items.Length;j++){items[j]=price[2*j];counts[j]=price[2*j+1];}
                    // Our technologies are still queued. Let the normal preload link recipes
                    // by UnlockRecipes; do not assign a foreign preTech or insert twice.
                    var recipe=ProtoRegistry.RegisterRecipe(d.Recipe,ERecipeType.Assemble,60*(d.Level+1),items,counts,new[]{d.Item},new[]{1},d.Key+"_Info",0,units[i].GridIndex);
                    blueprints[i]=recipe;
                    if(recipe.ID!=d.Recipe)throw new InvalidOperationException("AE recipe ID remapped "+recipe.ID);
                    recipe.Handcraft=true;recipe.NonProductive=true;recipe.Explicit=true;recipe.IconTag="aeb"+i;
                    var tech=owned[d.Gate-Research.Start];var arr=new List<int>(tech.UnlockRecipes);
                    arr.Add(d.Recipe);tech.UnlockRecipes=arr.ToArray();
                    ApplyIcons(i);
                }
                for(int j=0;j<3;j++){
                    var kind=Devices.Sockets[j];int id=Devices.Chip(kind);
                    string key="AE_Card_"+j;int grid=ProtoRegistry.GetGridIndex(tabId,j+1,4);
                    var card=ProtoRegistry.RegisterItem(id,key,key+"_D",depot.IconPath,grid,100,EItemType.Component);
                    cards[j]=card;card.IconTag="aec"+j;card.Productive=false;
                    var price=Costs.For(kind,1,false);
                    var r=ProtoRegistry.RegisterRecipe(Devices.FirstCard+j,ERecipeType.Assemble,60,
                        new[]{price[0],price[2],price[4]},new[]{price[1],price[3],price[5]},new[]{id},new[]{1},key+"_D",0,grid);
                    if(card.ID!=id||r.ID!=Devices.FirstCard+j)throw new InvalidOperationException("AE card remapped");
                    cardRecipes[j]=r;r.Handcraft=true;r.Explicit=true;r.NonProductive=true;
                    // No technology unlocks these any more. See RecycleCards.
                    CardIcons(j);
                }
                registered=true;
                Logger.LogInfo("AE | queued 10 physical buildings; crafting tab "+tabId);
            }catch(Exception e){BuildingFailure(e);}
        }
        static void EnsureModelSpace(){
            int minSize=Devices.FirstModel+Devices.All.Length;
            var set=LDB.models;
            if(set.modelArray==null || set.modelArray.Length<minSize){
                var resized=new ModelProto[Math.Max(minSize+16,set.dataArray.Length+64)];
                if(set.modelArray!=null)Array.Copy(set.modelArray,resized,set.modelArray.Length);
                foreach(var m in set.dataArray)if(m!=null && m.ID>=0 && m.ID<resized.Length)resized[m.ID]=m;
                set.modelArray=resized;
            }
        }
        static void AfterModelLoad(ModelProto __instance){
            int k=__instance.ID-Devices.FirstModel;
            if(k<0||k>=10||live==null || !object.ReferenceEquals(live.hulls[k],__instance))return;
            try {
                EnsureModelSpace();LDB.models.modelArray[__instance.ID]=__instance;
                live.Customize(k);
            } catch(Exception ex) {live.Logger.LogWarning("AE model "+k+" will retry at postload: "+ex.Message);}
        }
        void FinishBuildings(){
            if(!registered || deviceError!="")return;
            try{
                EnsureModelSpace();
                foreach(var d in Devices.All){
                    int k=d.Index;var m=hulls[k];var a=units[k];var r=blueprints[k];
                    if(!object.ReferenceEquals(LDB.items.Select(d.Item),a) || !object.ReferenceEquals(LDB.models.Select(d.Model),m) ||
                        !object.ReferenceEquals(LDB.recipes.Select(d.Recipe),r))throw new InvalidOperationException("Unexpected building table mapping "+d.Title);
                    LDB.models.modelArray[m.ID]=m;
                    Customize(k);a.prefabDesc=m.prefabDesc;
                    a.preTech=owned[d.Gate-Research.Start];r.preTech=a.preTech;
                    ApplyIcons(k);
                }
                for(int j=0;j<3;j++){
                    cards[j].preTech=cardRecipes[j].preTech=owned[Research.For(Devices.Sockets[j],1,false)-Research.Start];CardIcons(j);
                }
                ApplyTopicIcons();
                ModelProto.InitMaxModelIndex();ModelProto.InitModelIndices();ModelProto.InitModelOrders();
                ItemProto.InitConstructableItems();
                placedReady=true;
                Logger.LogInfo("AE | 10 physical buildings and 3 cards loaded; models 724-733, items 10940-10952, recipes "+Devices.FirstRecipe+"-"+(Devices.FirstCard+2));
            }catch(Exception e){BuildingFailure(e);}
        }
        void ValidateBuildings(){
            if(!registered || deviceError!="")return;
            if(!placedReady)FinishBuildings();
            if(!placedReady)return;
            try{

                foreach(var d in Devices.All){
                    int k=d.Index;var a=units[k];var m=hulls[k];
                    if(a.prefabDesc==null || m.prefabDesc==null || m.prefabDesc.modelIndex!=m.ID || a.ModelIndex!=m.ID)
                        throw new InvalidOperationException("Missing AE model "+m.ID);
                    if(!object.ReferenceEquals(m.prefabDesc.mesh,bodies[k]))Customize(k);
                    a.prefabDesc=m.prefabDesc;
                    ApplyIcons(k);
                    if(!Sandbox && Known(d.Gate) && !GameMain.history.RecipeUnlocked(d.Recipe))GameMain.history.UnlockRecipe(d.Recipe);

                }
                ApplyTopicIcons();
                for(int j=0;j<3;j++){
                    CardIcons(j);
                    GameMain.history.recipeUnlocked.Remove(Devices.FirstCard+j);
                }
                Logger.LogInfo("AE | verified 10 buildings, build row on depot category "+storageCategory+"; sandbox="+Sandbox);
            }catch(Exception ex){BuildingFailure(ex);}
        }
    }
}
