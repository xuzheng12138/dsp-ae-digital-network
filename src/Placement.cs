using System;
using System.Collections.Generic;
using UnityEngine;

namespace AE {
    public sealed partial class Plugin {
        static bool Sandbox {get{return GameMain.data!=null && GameMain.data.gameDesc!=null && GameMain.data.gameDesc.isSandboxMode;}}
        int waitingBuild=-1,readyFrame;
        readonly List<PlanetFactory> tracked=new List<PlanetFactory>();
        readonly List<Action<int>> callbacks=new List<Action<int>>();
        readonly long[] notices=new long[4096];
        int readNotice,noticeCount;
        int review,atId=1;
        void ForgetFactories(){
            for(int i=0;i<tracked.Count;i++)tracked[i].onBuild-=callbacks[i];
            tracked.Clear();callbacks.Clear();lock(notices){readNotice=noticeCount=0;}
            review=0;atId=1;waitingBuild=-1;
        }
        void Watch(PlanetFactory f){
            if(f==null || tracked.Contains(f))return;
            int world=f.planetId;
            Action<int> fn=delegate(int id){
                if(id>0)lock(notices){
                    if(noticeCount<notices.Length) {
                        notices[(readNotice+noticeCount)%notices.Length]=((long)world<<32)|(uint)id;
                        noticeCount++;
                    }
                }
            };
            tracked.Add(f);callbacks.Add(fn);f.onBuild+=fn;
        }
        Port Detect(PlanetFactory f,int id){
            if(!placedReady || deviceError!="" || f==null||id<1||id>=f.entityCursor||id>=f.entityPool.Length)return null;
            var e=f.entityPool[id];
            if(e.id!=id || !Devices.IsUnit(e.protoId))return null;
            Device d=Devices.ByItem(e.protoId);
            if(e.modelIndex!=d.Model)return null;
            Port p=main.Locate(f.planetId,id);
            if(p!=null)return p;
            // The statistics panel reads the networks on another thread.
            lock(sync)return Admit(f,id,e,d);
        }
        Port Admit(PlanetFactory f,int id,EntityData e,Device d){
            int before=main.Others.Count;var own=NetAt(f.planetId)??main.Open(f.planetId);
            if(own.Home==0)own.Home=f.planetId;
            if(own.Nodes.Count>=1024)return null;
            if(main.Others.Count>before)UIRealtimeTip.Popup("AE  "+PlanetName(f.planetId)+"使用独立的网络和库存",false,0);
            var p=new Port{Kind=d.Kind,Proto=d.Item,Tier=d.Level,Planet=f.planetId,Id=id,
                X=e.pos.x,Y=e.pos.y,Z=e.pos.z,Mode=d.IsRack?1:0};
            // Nothing on the ground tells the player that a second controller only stands by.
            if(d.Kind==Kind.Core)foreach(var other in own.Nodes)
                if(other.Kind==Kind.Core && other.Planet==f.planetId && other.Tier>=d.Level){
                    UIRealtimeTip.Popup("AE  本星球已有控制器，这台只作备用。扩大范围请放网络接入点",false,0);break;
                }
            own.Nodes.Add(p);cullAt=0;Refresh(f.planetId);return p;
        }
        void Discover(){
            if(!placedReady || deviceError!="")return;
            var data=GameMain.data;
            if(data.factories!=null && tracked.Count!=data.factoryCount)
                for(int i=0;i<data.factoryCount && i<data.factories.Length;i++)Watch(data.factories[i]);
            Watch(GameMain.mainPlayer.factory);
            // The vanilla dismantle tool returns the building itself. Never return
            // a second copy of its recipe, and never destroy the pooled contents.
            foreach(var own in main.All())for(int i=own.Nodes.Count-1;i>=0;i--){
                var p=own.Nodes[i];if(!Devices.IsUnit(p.Proto))continue;
                var f=Factory(p.Planet);EntityData found;
                if(f==null||f.entityPool==null||f.entityCursor<1)continue;
                if(!Host(f,p,out found)){own.Nodes.RemoveAt(i);cullAt=0;continue;}
                // Drives in 0.3 had a second, idle inventory. Their slots now feed the network.
                if(p.Kind==Kind.Drive && p.Mode==0)p.Mode=1;
            }
            for(int n=0;n<512;n++){
                long key;lock(notices){
                    if(noticeCount==0)break;
                    key=notices[readNotice];readNotice=(readNotice+1)%notices.Length;noticeCount--;
                }
                Detect(Factory((int)(key>>32)),(int)key);
            }
            // Bound the recovery pass for old saves, upgrades and imported blueprints.
            if(tracked.Count==0)return;
            var factory=tracked[review];
            int stop=Math.Min(atId+1024,Math.Min(factory.entityCursor,factory.entityPool.Length));
            for(;atId<stop;atId++)if(Devices.IsUnit(factory.entityPool[atId].protoId))Detect(factory,atId);
            if(atId>=factory.entityCursor || atId>=factory.entityPool.Length){review=(review+1)%tracked.Count;atId=1;}
        }
        bool GiveSample(Device d,int limit){
            if(!Sandbox || !Ready || !placedReady || deviceError!="" || conflict || fault!="")return false;
            var player=GameMain.mainPlayer;
            int n=player.package.GetItemCount(d.Item);
            if(!GameMain.history.RecipeUnlocked(d.Recipe))GameMain.history.UnlockRecipe(d.Recipe);
            if(n<limit){int remaining;player.package.AddItem(d.Item,limit-n,0,out remaining,false);}
            return player.package.GetItemCount(d.Item)>0;
        }
        void PlaceNext(){
            if(waitingBuild<0 || Time.frameCount<readyFrame)return;
            Device d=Devices.All[waitingBuild];waitingBuild=-1;
            try{
                var player=GameMain.mainPlayer;
                if(!Ready || !placedReady || deviceError!="" || conflict || fault!="" || player.factory==null)return;
                if(player.inhandItemCount>0){visible=true;note="请先放回手上物品，再选择建筑";return;}
                if(Sandbox && !GiveSample(d,5)){visible=true;note="请腾出一个背包空格";return;}
                if(!Known(d.Gate)){JumpToTech(d.Gate);return;}
                if(player.package.GetItemCount(d.Item)<=0)SupplyBuilding(d.Item);
                if(player.package.GetItemCount(d.Item)<=0){
                    UIRoot.instance.uiGame.FocusOnReplicate(d.Item);return;
                }
                player.SetHandItems(d.Item,0,0);
            }catch(Exception ex){Logger.LogWarning("AE build selection: "+ex);note="请从背包或原版建造栏选取设备";visible=true;}
        }
    }
}
