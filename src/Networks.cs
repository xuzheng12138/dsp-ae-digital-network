using System;
using System.Collections.Generic;
using UnityEngine;

namespace AE {
    // Every planet runs its own network until "Interplanetary Link" merges them. The code
    // of a pass, a panel or a click works on "net" and "router", which Use() selects.
    public sealed partial class Plugin {
        Net main=new Net(),net;
        Router router;
        readonly Dictionary<Net,Router> routers=new Dictionary<Net,Router>();
        // Chosen in the network list. Null follows the player.
        Net viewing,shown;
        int lastHere;
        bool netsOpen;
        Dock netMenu;

        void Use(Net n){
            if(n==null || n!=main && !main.Others.Contains(n))n=main;
            net=n;if(!routers.TryGetValue(n,out router)){router=new Router();routers.Add(n,router);}
        }
        void On(Net n,Action work){
            var before=net;Use(n);
            try{work();}finally{Use(before);}
        }
        void StartNetworks(Net loaded){
            main=loaded;routers.Clear();viewing=shown=null;lastHere=0;netsOpen=false;supply=null;Use(main);
        }
        bool TreeReady {get{return treeRegistered && techFault=="" && checkedHistory==GameMain.history;}}
        bool Linked {get{return Sandbox || Known(Research.Remote) && GameMain.history.interstellarStationUnlocked;}}
        Net NetAt(int planet){return main.For(planet)??(Linked?main:null);}
        static int Here {get{var f=GameMain.mainPlayer.factory;return f==null?0:f.planetId;}}
        // The network of the ground under the player, or the main one.
        Net Near {get{int here=Here;return (here==0?null:NetAt(here))??main;}}
        void Follow(){
            int here=Here;if(here!=lastHere){lastHere=here;viewing=null;netsOpen=false;}
            Use(viewing!=null && (viewing==main || main.Others.Contains(viewing))?viewing:Near);
            if(shown==net)return;
            if(shown!=null){nextUI=0;if(view!=null)view.Go(view.Tab);}
            shown=net;
        }
        void Arrange(){
            if(!TreeReady)return;
            bool linked=Linked;if(main.Sorted(linked))return;
            // Open loans must find their way back before a stock moves.
            if(supply!=null)supply.Settle(new int[0]);
            supply=null;
            int joined=linked?main.Others.Count:0;
            main.Arrange(linked);
            foreach(var n in new List<Net>(routers.Keys))if(n!=main && !main.Others.Contains(n))routers.Remove(n);
            cullAt=0;Logger.LogInfo("AE | networks "+main.All().Count+", linked "+linked);
            if(joined>0)UIRealtimeTip.Popup("AE  星间互联已生效，"+(joined+1)+" 颗星球的库存已合并",false,0);
        }
        // What the player can reach by hand: the nearest stock first, then every other planet.
        List<Vault> Shelf(bool running=false){
            var list=new List<Vault>();var near=Near;
            if(running?near.CanRun:near.Cores>0)list.Add(near.Stock);
            foreach(var n in main.All())if(n!=near && (running?n.CanRun:n.Cores>0))list.Add(n.Stock);
            return list;
        }
        int Stored(int item){int sum=0;foreach(var v in Shelf())sum+=v.Get(item);return sum;}

        static string PlanetName(int id){
            var g=GameMain.data.galaxy;var p=g==null || id==0?null:g.PlanetById(id);return p==null?"未知星球":p.displayName;
        }
        // Null while there is nothing to tell apart.
        string ITerminal.Place {
            get{
                int here=Here;
                return main.Others.Count>0 || here!=0 && main.Home!=0 && NetAt(here)==null?PlanetName(net.Home):null;
            }
        }
        void ITerminal.ChoosePlace(){netsOpen=!netsOpen;}
        const int MenuWidth=420,MenuTop=46,MenuPitch=38;
        void PaintNetworks(){
            if(netsOpen && netMenu!=null && Input.GetMouseButtonDown(0) && !netMenu.Hovered() && !terminal.Hovered())netsOpen=false;
            if(!netsOpen){if(netMenu!=null)netMenu.Show(false);return;}
            var all=main.All();int height=MenuTop+all.Count*MenuPitch+14;
            if(netMenu==null || netMenu.Root==null || netMenu.Owner!=terminal.Owner){
                if(netMenu!=null)netMenu.Remove();
                netMenu=new Dock(terminal.Owner,MenuWidth,height,Frame.Popup);
            }
            netMenu.Begin();netMenu.Root.sizeDelta=new Vector2(MenuWidth,height);
            netMenu.Title("选择网络",Command(delegate{netsOpen=false;}));
            netMenu.PickerTray(8,MenuTop-6,MenuWidth-16,all.Count*MenuPitch+12);
            int here=Here;
            for(int i=0;i<all.Count;i++){
                var n=all[i];int y=MenuTop+i*MenuPitch;bool on=n==net;
                netMenu.ActionAt(12,y,MenuWidth-24,MenuPitch,"",Command(delegate{viewing=n;netsOpen=false;note="";}),on,true);
                netMenu.Label(24,y+4,150,30,PlanetName(n.Home),on?Dock.Active:Dock.Ice,14);
                netMenu.Label(176,y+4,56,30,n.Home==here?"所在":"",Dock.Active,13);
                netMenu.Label(214,y+4,178,30,n.Cores==0?"控制器未上线":n.Machines+" 台   "+TerminalView.Short(n.Stock.Used)+" / "+TerminalView.Short(n.Stock.Limit),
                    n.Cores==0?Dock.Gold:Dock.Ice,13,TextAnchor.MiddleRight);
            }
            netMenu.End();
            var at=terminal.Root.anchoredPosition;float s=terminal.Root.localScale.x;
            netMenu.Drop(at.x+146*s,-at.y+44*s);
        }
    }
}
