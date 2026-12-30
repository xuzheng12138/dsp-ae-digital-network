using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using CommonAPI.Systems;
using CommonAPI.Systems.ModLocalization;
using UnityEngine;
using xiaoye97;

namespace AE {
    public sealed partial class Plugin {
        readonly List<TechProto> owned=new List<TechProto>();
        GameHistoryData checkedHistory;
        string techFault="";
        bool treeRegistered;
        int jumpTo,jumpFrames;
        void SetupTech(){
            try {
                foreach(var t in Research.All){
                    string desc=t.Detail;
                    string en=t.EnglishDetail;
                    LocalizationModule.RegisterTranslation(t.Key,"AE · "+t.English,NativeTree.Prefix+t.Title,"");
                    LocalizationModule.RegisterTranslation(t.Key+"_D",en,desc,"");
                    LocalizationModule.RegisterTranslation(t.Key+"_C","AE · "+t.English+"\n"+en,NativeTree.Prefix+t.Title+"\n"+desc,"");
                }
                LDBTool.PreAddDataAction+=RegisterBranch;
            }catch(Exception ex){ReportTreeFailure(ex);}
        }
        void ReportTreeFailure(Exception ex){
            techFault="AE 科技未就绪，请查看 LogOutput.log";
            Logger.LogError("AE research: "+ex);
        }
        // LDBTool v3 has no public pending-list accessor. This optional read-only
        // check is not used to register or edit any other mod's prototypes.
        void InspectPending(List<TechProto> all) {
            try{
                var field=typeof(LDBTool).GetField("TotalDict",BindingFlags.Static|BindingFlags.NonPublic);
                var lists=field==null?null:field.GetValue(null) as IEnumerable;
                if(lists!=null)foreach(IEnumerable group in lists)foreach(object p in group)
                    if(p is TechProto)all.Add((TechProto)p);
            }catch(Exception ex){Logger.LogWarning("AE pending tech check: "+ex.Message);}
        }
        void RegisterBranch(){
            if(treeRegistered || techFault!="")return;
            try{
                var all=new List<TechProto>(LDB.techs.dataArray);InspectPending(all);
                var ids=new List<int>();foreach(var t in all)if(t!=null)ids.Add(t.ID);
                int collision=Research.Collision(ids);
                if(collision!=0)throw new InvalidOperationException("Tech ID already in use: "+collision);
                var anchor=NativeTree.Anchor(all);
                var gates=NativeTree.VanillaGates(LDB.techs.dataArray,LDB.recipes.dataArray);
                var icons=new Dictionary<int,string>();
                foreach(var item in LDB.items.dataArray)if(item!=null && !String.IsNullOrEmpty(item.IconPath))icons[item.ID]=item.IconPath;
                using(ProtoRegistry.StartModLoad("local.ae.factory.network")){
                    foreach(var topic in Research.All){
                        string icon;
                        if(!icons.TryGetValue(topic.IconItem,out icon))icon="Icons/Tech/1001";
                        var t=NativeTree.Add(topic,anchor,icon,NativeTree.Required(topic,gates),ProtoRegistry.RegisterTech);
                        if(!NativeTree.IsOurTech(t,topic)){
                            // Keep the data graph internally consistent if an old CustomID file remaps us.
                            Logger.LogWarning("AE fixed research IDs required. Ignoring ID override for "+topic.Key);
                            t.ID=topic.Id;
                        }
                        owned.Add(t);
                    }
                    RegisterBuildings();
                }
                treeRegistered=true;
                Logger.LogInfo("AE | registered "+owned.Count+" techs (1760-1771) on T page, anchor "+anchor.x+", "+anchor.y);
            }catch(Exception ex){ReportTreeFailure(ex);}
        }
        void CheckTree(){
            if(checkedHistory==GameMain.history || techFault!="")return;
            try{
                if(!treeRegistered || owned.Count!=Research.All.Length)throw new InvalidOperationException("Technology load callback missing.");
                var table=LDB.techs;var other=new List<TechProto>();
                foreach(var p in table.dataArray){
                    if(p==null || owned.Contains(p))continue;
                    if(p.ID>=Research.Start && p.ID<=Research.Core4)throw new InvalidOperationException("Duplicate technology ID "+p.ID);
                    if(p.Published && p.page==0)other.Add(p);
                }
                bool move=false;
                foreach(var t in owned){
                    if(!object.ReferenceEquals(t,table.Select(t.ID)) || !NativeTree.IsOurTech(t,Research.Get(t.ID)) || t.page!=0)
                        throw new InvalidOperationException("Invalid technology binding "+t.ID);
                    foreach(var u in other)
                        if(Math.Abs(t.Position.x-u.Position.x)<3.9f && Math.Abs(t.Position.y-u.Position.y)<3.9f)move=true;
                }
                if(move){
                    var anchor=NativeTree.Anchor(other);
                    foreach(var t in owned){
                        var topic=Research.Get(t.ID);t.Position=new Vector2(anchor.x+6*topic.Column,anchor.y-4*topic.Row);
                    }
                    Logger.LogWarning("AE moved branch to avoid overlapping techs.");
                }
                foreach(var t in owned){
                    // Some loader combinations populate forward links in both Preload2
                    // and CommonAPI's post-load callback. Deduplicate our own rows only.
                    if(t.postTechArray!=null && t.postTechArray.Length>1){
                        var ids=new HashSet<int>();var links=new List<TechProto>();
                        foreach(var child in t.postTechArray)if(child!=null && ids.Add(child.ID))links.Add(child);
                        if(links.Count!=t.postTechArray.Length)t.postTechArray=links.ToArray();
                    }
                }
                NativeTree.FillMissingStates(GameMain.history.techStates,owned.ToArray());
                checkedHistory=GameMain.history;
                ValidateBuildings();
                Logger.LogInfo("AE | 12 technology bindings verified, current network nodes: "+net.Nodes.Count);
                try {
                    Logger.LogInfo("AE | root "+owned[0].name+"; unlocked="+GameMain.history.TechUnlocked(Research.Start)+
                        "; can enqueue="+GameMain.history.CanEnqueueTech(Research.Start));
                } catch(Exception ex){Logger.LogWarning("AE queue check: "+ex.Message);}
            }catch(Exception ex){ReportTreeFailure(ex);}
        }
        bool Known(int id){
            return treeRegistered && techFault=="" && checkedHistory==GameMain.history && Devices.Allow(Sandbox,GameMain.history.TechUnlocked(id));
        }
        string LockReason(int id) {
            if(techFault!="")return techFault;
            return Known(id)?"":"需要研究  AE · "+Research.Get(id).Title;
        }
        void JumpToTech(int id){
            if(!treeRegistered || techFault!=""){note=techFault;return;}
            jumpTo=id;jumpFrames=0;visible=false;
        }
        void FollowJump(){
            if(jumpTo==0)return;
            try {
                if(++jumpFrames>90){jumpTo=0;return;}
                var ui=UIRoot.instance==null?null:UIRoot.instance.uiGame;
                if(ui==null || ui.techTree==null)return;
                var tree=ui.techTree;
                if(!tree.active){if(jumpFrames==1)ui.OpenTechTree();return;}
                if(tree.page!=0){tree.page=0;return;}
                if(tree.nodes==null || !tree.nodes.ContainsKey(jumpTo))return;
                tree.SelectTech(jumpTo);
                tree.centerViewNode=tree.nodes[jumpTo];
                jumpTo=0;
            }catch(Exception ex){jumpTo=0;Logger.LogWarning("AE tech navigation: "+ex.Message);}
        }
    }
}
