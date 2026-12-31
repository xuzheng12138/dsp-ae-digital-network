using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace AE {
    public sealed partial class Plugin : ITerminal {
        bool visible,resetUI,uiWarning,pinned,bagOpen;
        Dock inventoryLink,terminal;
        TerminalView view;
        float nextUI;
        readonly HashSet<int> unique=new HashSet<int>();
        static readonly string[] portsCN={"控制器","盘柜","矿机","生产设备","研究站","研究站","网络接入点","物资交换端口","物流运输站"};
        void HideUI(){
            if(buildStrip!=null && buildStrip.activeSelf)buildStrip.SetActive(false);
            if(terminal!=null)terminal.Show(false);if(netMenu!=null)netMenu.Show(false);
            if(inventoryLink!=null)inventoryLink.Show(false);
            HideEquipment();
        }
        void ClearUI(){
            FreeTrays();
            RemoveStrip();
            if(terminal!=null)terminal.Remove();if(inventoryLink!=null)inventoryLink.Remove();
            if(netMenu!=null)netMenu.Remove();netMenu=null;
            if(equipment!=null)equipment.Remove();if(fuelMenu!=null)fuelMenu.Remove();terminal=inventoryLink=equipment=fuelMenu=null;fuelOpen=false;view=null;
        }
        void ResetUI(){
            ClearUI();ClearModels();
            visible=pinned=bagOpen=false;waitingBuild=-1;nextUI=0;uiWarning=false;
        }
        int startTab;
        void OpenNetwork(int target){
            var ui=UIRoot.instance.uiGame;
            if(!ui.inventoryWindow.active)ui.OpenPlayerInventory();
            viewing=null;netsOpen=false;Use(Near);
            visible=pinned=true;startTab=target;note="";nextUI=0;
            if(view!=null)view.Go(target);
        }
        // Hides the panel. It returns with the backpack unless the player closed it.
        void CloseNetwork(){
            visible=netsOpen=false;if(terminal!=null)terminal.Show(false);if(netMenu!=null)netMenu.Show(false);
        }
        void Dismiss(){pinned=false;CloseNetwork();}
        void Toggle(){if(visible)Dismiss();else OpenNetwork(0);}
        bool Inspecting(){
            var c=GameMain.mainPlayer.controller;
            return c!=null && c.actionInspect!=null && c.actionInspect.inspectType!=EObjectType.None && c.actionInspect.inspectId>0;
        }
        void InterfaceTick(){
            try{
                if(UIRoot.instance==null || UIRoot.instance.uiGame==null)return;
                var ui=UIRoot.instance.uiGame;
                var window=ui.inventoryWindow;
                if(window!=null)TickStrip(ui);
                if(window==null||window.windowTrans==null)return;
                RefreshTrays(ui);
                if(ui.techTree!=null && ui.techTree.active){CloseNetwork();HideUI();return;}
                bool typing=terminal!=null && terminal.Root!=null && visible && terminal.Typing();
                if(!typing && !VFInput.inputing && Input.GetKeyDown(key.Value))Toggle();
                if(!typing && !VFInput.inputing && Input.GetKeyDown(bind.Value))SelectHost();
                if(visible&&Input.GetKeyDown(KeyCode.Escape)){Dismiss();VFInput.UseEscape();}
                if(window.active && !bagOpen && pinned && !visible && !Inspecting()){visible=true;nextUI=0;}
                bagOpen=window.active;
                if(!window.active){
                    CloseNetwork();if(inventoryLink!=null)inventoryLink.Show(false);
                }else{
                    if(inventoryLink==null || inventoryLink.Root==null || inventoryLink.Owner!=window.windowTrans){
                        if(inventoryLink!=null)inventoryLink.Remove();
                        inventoryLink=new Dock(window.windowTrans,78,22,Frame.None);
                        inventoryLink.Begin();inventoryLink.ActionAt(0,0,78,22,"AE  "+key.Value,Toggle,false);inventoryLink.End();
                    }
                    inventoryLink.Show(true);inventoryLink.PinToTitle();
                    if(visible){
                        if(terminal==null || terminal.Root==null || terminal.Owner!=window.windowTrans){
                            if(terminal!=null)terminal.Remove();
                            terminal=new Dock(window.windowTrans,TerminalSize.Width,TerminalSize.Height,Frame.Window);
                            view=new TerminalView(terminal,this);view.Go(startTab);
                            nextUI=0;
                        }
                        if(Time.unscaledTime>=nextUI){
                            nextUI=Time.unscaledTime+.25f;
                            lock(sync){terminal.Begin();view.Paint();terminal.End();}
                        }
                        terminal.Align(true);PaintNetworks();
                    }else if(terminal!=null)terminal.Show(false);
                }
                On(Near,delegate{EquipmentTick(ui);});
            }catch(Exception e){
                if(!uiWarning){Logger.LogError("AE native UI: "+e);uiWarning=true;}
                HideUI();
            }
        }
        Action Command(Action cmd){
            return delegate{
                if(!Ready || conflict || fault!="")return;
                try{lock(sync){cmd();nextUI=0;}}
                catch(Exception ex){Logger.LogWarning("AE terminal: "+ex);note="操作未完成，请检查日志";}
            };
        }
        Action ITerminal.Command(Action action){return Command(action);}
        string ITerminal.Fault {get{return conflict?"检测到冲突的自动搬运模组，AE 已停用。":fault!=""?fault:deviceError!=""?deviceError:techFault;}}
        string ITerminal.Message {get{return note!=""?note:router.Status;}}
        int ITerminal.MessageTone {get{return note!=""?1:net.CanRun && net.Stock.Free>0 && router.Missing.Count==0?0:2;}}
        string ITerminal.Machines {get{return net.Cores==0?"控制器未上线":"接入机器  "+net.Machines+" 台";}}
        bool ITerminal.Paused {get{return net.Paused;}}
        int ITerminal.Used {get{return net.Stock.Used;}}
        int ITerminal.Limit {get{return net.Stock.Limit;}}
        int ITerminal.DefaultCap {get{return net.DefaultCap;}}
        bool ITerminal.CanCarry {get{return Known(Research.Restock);}}
        bool ITerminal.Samples {get{return Sandbox;}}
        void ITerminal.ClearNote(){note="";}
        void ITerminal.TogglePause(){net.Paused=!net.Paused;note="";}
        void ITerminal.Close(){Dismiss();}
        string ITerminal.Hand {
            get{var p=GameMain.mainPlayer;return p.inhandItemId>0 && p.inhandItemCount>0?Label(p.inhandItemId)+" ×"+p.inhandItemCount:"";}
        }
        int ITerminal.StackOf(int item){
            var p=LDB.items.Select(item);return p==null||p.StackSize<1?100:p.StackSize;
        }
        bool CanStore(){
            if(net.Cores==0){note="控制器未上线";return false;}
            if(net.Paused){note="网络已暂停，恢复后才能存入";return false;}
            if(net.Stock.Free==0){note="存储已满，请放置更多盘柜";return false;}
            return true;
        }
        void ITerminal.StoreHand(){
            var p=GameMain.mainPlayer;int id=p.inhandItemId;
            if(id<=0 || p.inhandItemCount<=0 || !CanStore())return;
            int n=HandStore.Put(net.Stock,p);
            if(n<=0)return;
            note="已存入  "+Label(id)+" ×"+n;
        }
        void ITerminal.Store(int item){
            if(!CanStore())return;
            int n=Deposit(GameMain.mainPlayer.package,item,int.MaxValue);
            note=n>0?"已存入  "+Label(item)+" ×"+n:"背包里没有这种物品";
        }
        // Materials only. Buildings, ammo, fuel rods, warpers, filtered cells and the
        // backpack minimum all stay with the player.
        static bool Bulk(ItemProto p){
            return p!=null && !p.CanBuild && p.AmmoType==EAmmoType.None && p.BombType==EBombType.None && p.ID!=1210 &&
                (p.FuelType==0 || p.Type==EItemType.Resource || p.Type==EItemType.Material) &&
                (p.Type==EItemType.Resource || p.Type==EItemType.Material || p.Type==EItemType.Component || p.Type==EItemType.Product || p.Type==EItemType.Matrix);
        }
        void ITerminal.StoreAll(){
            if(!CanStore())return;
            var bag=GameMain.mainPlayer.package;var keep=new HashSet<int>();unique.Clear();
            for(int i=0;i<bag.size && i<bag.grids.Length;i++){
                var g=bag.grids[i];
                if(g.filter>0)keep.Add(g.filter);
                else if(g.count>0 && Bulk(LDB.items.Select(g.itemId)))unique.Add(g.itemId);
            }
            int kinds=0,total=0;
            foreach(int id in unique){
                if(keep.Contains(id))continue;
                int spare=bag.GetItemCount(id)-net.CarryOf(id);
                int n=spare>0?Deposit(bag,id,spare):0;
                if(n>0){kinds++;total+=n;}
            }
            note=total>0?"已存入 "+kinds+" 种物资，共 "+total.ToString("N0")+" 件":"背包里没有可存入的物资";
        }
        void ITerminal.Take(int item,int count){
            if(net.Cores==0){note="控制器未上线";return;}
            // The backpack accepts what fits, the remainder never leaves the network.
            int n=Withdraw(item,Math.Min(count,net.Stock.Get(item)));
            note=n>0?"已取出  "+Label(item)+" ×"+n:"背包没有足够空间";
        }
        void ITerminal.QuickTake(int item){
            var me=(ITerminal)this;
            if(VFInput.control)me.Take(item,int.MaxValue);
            else if(VFInput.shift)me.Take(item,me.StackOf(item));
        }
        void ITerminal.StepCap(int item,int direction){net.SetCap(item,Net.Step(net.CapOf(item),direction));note="";}
        void ITerminal.ResetCap(int item){net.SetCap(item,-1);note="已恢复默认上限";}
        void ITerminal.ToggleVent(int item){
            bool on=!net.Vents(item);net.SetVent(item,on);
            note=on?"堵住生产时，销毁超出上限的"+Label(item):"已关闭自动排空";
        }
        void ITerminal.ToggleSpray(int item){
            Line l;bool productive=router.Lines.TryGetValue(item,out l) && l.Productive;
            if(!net.Spray){net.Spray=true;note="自动喷涂已开启";if(net.Sprays(item,productive))return;}
            bool on=!net.Sprays(item,productive);net.SetSpray(item,on,productive);
            note=on?SprayStock()>0?"生产"+Label(item)+"时喷涂原料":"网络里没有增产剂，存入后生效":"生产"+Label(item)+"时不再喷涂";
        }
        void ITerminal.StepCarry(int item,int direction){net.SetCarry(item,Net.Step(net.CarryOf(item),direction));nextCarry=0;note="";}
        void ITerminal.StepDefault(int direction){net.DefaultCap=Math.Max(50,Net.Step(net.DefaultCap,direction));note="";}
        void ITerminal.AddOrder(int item,int count){
            foreach(var o in net.Orders)if(o.Item==item){
                count=Math.Min(count,Net.MaxCap-o.Amount);o.Amount+=count;o.Left+=count;
                note="已加做  "+Label(item)+" ×"+count;return;
            }
            if(net.Orders.Count>=Net.MaxOrders){note="加做项目已满";return;}
            net.Orders.Add(new Order{Item=item,Amount=count,Left=count});note="已加做  "+Label(item)+" ×"+count;
        }
        void ITerminal.CancelOrder(int item){
            net.Orders.RemoveAll(delegate(Order o){return o.Item==item;});note="已取消，机器内的原料会继续完成";
        }
        void ITerminal.ClaimSamples(){
            int got=0;foreach(var unit in AE.Devices.All)if(GiveSample(unit,1))got++;
            note="已备齐 "+got+" / 10 款样机";
        }
        List<StockRow> ITerminal.Stock(){
            unique.Clear();foreach(int id in net.Stock.Keys)unique.Add(id);
            foreach(var r in net.Rules)if(r.Value.Carry>0)unique.Add(r.Key);
            var rows=new List<StockRow>(unique.Count);var bag=GameMain.mainPlayer.package;
            int tier=BestTier();
            foreach(int id in unique)rows.Add(new StockRow{Fuel=view!=null && view.Selected==id?FuelChoice(id,tier):0,Item=id,Name=Label(id),Stock=net.Stock.Get(id),
                Bag=view!=null && view.Selected==id?bag.GetItemCount(id):0,Cap=net.CapOf(id),Custom=net.Custom(id),
                Carry=net.CarryOf(id)});
            return rows;
        }
        // Planets whose machines belong to the shown network.
        IEnumerable<FactoryProductionStat> Books(){
            var all=GameMain.statistics.production.factoryStatPool;
            foreach(var w in worlds.Values)if(w.Net==net && w.Factory!=null && w.Factory.index>=0 && w.Factory.index<all.Length && all[w.Factory.index]!=null)yield return all[w.Factory.index];
        }
        int SeenNow(int item){long n=0;foreach(var s in Books())n+=StockStat.Now(s,item,true);return (int)Math.Min(1000000000L,n);}
        double SeenMost(int item,bool made){var steps=new long[600];foreach(var s in Books())StockStat.Hourly(s,item,made,steps);return StockStat.Best(steps);}
        static int Ordered(Net net,int item){int n=0;foreach(var o in net.Orders)if(o.Item==item)n+=o.Left;return n;}
        List<ProductRow> ITerminal.Products(){
            var rows=new List<ProductRow>();
            foreach(var l in router.Lines.Values)rows.Add(Product(l));
            foreach(var o in net.Orders)if(!router.Lines.ContainsKey(o.Item))rows.Add(Product(new Line{Item=o.Item}));
            return rows;
        }
        List<LoadRow> ITerminal.Loads(int selected){
            var rows=new List<LoadRow>();if(!net.CanRun)return rows;
            foreach(var l in router.Capacity(net,SeenMost)){
                var r=new LoadRow{Item=l.Item,Name=Label(l.Item),Make=l.Make,Use=l.Use,Good=!l.Short,MakeSeen=l.MakeSeen,UseSeen=l.UseSeen};
                router.Rate.TryGetValue(l.Item,out r.Rate);
                // Only the surplus of such a building reaches the network, the game knows all of it.
                if(l.Own)r.Rate=Math.Max(r.Rate,SeenNow(l.Item));
                r.State=l.Use<=0?"无消耗":l.Open?"另有外部供货":l.Make<=0?"没有机器生产":l.MakeSeen || l.UseSeen?"实测，仅供参考":
                    l.Short?"缺 "+TerminalView.Speed(l.Use-l.Make)+(l.More>0?"  加 "+l.More+" 台":""):l.Make-l.Use<.05?"刚好够用":"富余 "+TerminalView.Speed(l.Make-l.Use);
                if(l.Item==selected){
                    var users=new List<KeyValuePair<int,double>>(l.Users);
                    users.Sort(delegate(KeyValuePair<int,double> a,KeyValuePair<int,double> b){return b.Value.CompareTo(a.Value);});
                    r.Detail=users.Count==0?r.Name+"没有被接入的机器消耗":"消耗去向  ";
                    for(int i=0;i<users.Count && i<4;i++)r.Detail+=(i>0?"   ·   ":"")+Label(users[i].Key)+" "+TerminalView.Speed(users[i].Value);
                    if(users.Count>4)r.Detail+="   等 "+users.Count+" 种";
                }
                rows.Add(r);
            }
            return rows;
        }
        ProductRow Product(Line l){
            int rate,item=l.Item;router.Rate.TryGetValue(item,out rate);
            var r=new ProductRow{Item=item,Name=Label(item),Stock=net.Stock.Get(item),Cap=net.CapOf(item),Custom=net.Custom(item),
                Goal=router.Goal(net,item),Machines=l.Machines,Working=l.Working,Rate=rate,Ordered=Ordered(net,item),Shared=l.Shared,Vent=net.Vents(item),CanSpray=l.Coat,Spray=net.Sprays(item,l.Productive)};
            int gone;router.VentRate.TryGetValue(item,out gone);
            r.Good=true;
            if(l.Machines==0){r.State="没有机器";r.Good=false;}
            else if(net.Paused)r.State="已暂停";
            else if(r.Vent && gone>0)r.State="排空 "+TerminalView.Short(gone)+"/分";
            else if(r.Goal==0)r.State="已停产";
            else if(r.Stock>=r.Goal)r.State="已达上限";
            else if(net.Stock.Free==0){r.State="存储已满";r.Good=false;}
            else if(l.Lack!=0){r.State="缺 "+Label(l.Lack);r.Good=false;}
            else if(l.Working>0)r.State=r.Ordered>0?"加做中":"生产中";
            else if(l.Full!=0){r.State=Label(l.Full)+"已满";r.Good=false;}
            else r.State="待机";
            return r;
        }
        string ITerminal.DeviceSummary {
            get{
                int belts=0,nodes=0;
                foreach(var w in worlds.Values)if(w.Net==net){belts+=w.Belted;nodes+=w.Zones.Count-1;}
                return "接入点 "+nodes+"   ·   保留分拣器的机器 "+belts+" 台";
            }
        }
        void Inspect(PlanetFactory f,int id,Vector3 pos){
            var player=GameMain.mainPlayer;
            if(player.factory!=f || !Same(f,id,pos))return;
            CloseNetwork();player.controller.actionInspect.SetInspectee(EObjectType.Entity,id);
        }
        List<DeviceRow> ITerminal.Devices(){
            var rows=new List<DeviceRow>();var here=GameMain.mainPlayer.factory;
            foreach(var w in worlds.Values)if(w.Net==net)foreach(var m in w.Members){
                // Only machines the player probably expected to join.
                if(m.Linked || m.Belted || m.Kind==Kind.Station && m.Fixed=="未接入")continue;
                var f=w.Factory;int id=m.Entity;var pos=m.Pos;if(!Same(f,id,pos))continue;
                bool off=m.Fixed=="已断开";var kind=m.Kind;
                rows.Add(new DeviceRow{Icon=f.entityPool[id].protoId,Name=Label(f.entityPool[id].protoId),Place=f.planet.displayName,
                    State=m.Reason,Button=off?"接入":"查看",
                    Command=off?(Action)delegate{if(Same(f,id,pos))SetLinked(f,id,kind,true);}:f==here?delegate{Inspect(f,id,pos);}:(Action)null});
            }
            var own=new List<DeviceRow>();
            foreach(var p in net.Nodes){
                var port=p;var f=Factory(p.Planet);EntityData e;bool exists=Host(f,p,out e);
                var r=new DeviceRow{Icon=p.Proto,Name=AE.Devices.IsUnit(p.Proto)?AE.Devices.ByItem(p.Proto).Title:portsCN[(int)p.Kind]+" 模块",
                    Place=f==null?"?":f.planet.displayName,State=p.Online?p.Busy?"搬运中":"在线":p.Reason,Good=p.Online || p.Reason=="备用控制器",Button="查看"};
                if(!exists && f!=null && !AE.Devices.IsUnit(p.Proto)){r.Button="回收";r.Command=delegate{Detach(port);};}
                else if(exists && f==here)r.Command=delegate{Inspect(f,port.Id,new Vector3(port.X,port.Y,port.Z));};
                if(r.Good)own.Add(r);else rows.Insert(0,r);
            }
            rows.AddRange(own);return rows;
        }
        Action BuildStep(Device unit){
            return delegate{
                if(!Known(unit.Gate)){JumpToTech(unit.Gate);return;}
                if(GameMain.mainPlayer.factory==null){note="请先降落到行星";return;}
                waitingBuild=unit.Index;readyFrame=Time.frameCount+2;
                CloseNetwork();UIRoot.instance.uiGame.ShutPlayerInventory();
            };
        }
        string StepName(Device unit){
            return !Known(unit.Gate)?"查看科技":Sandbox || GameMain.mainPlayer.package.GetItemCount(unit.Item)>0 || Stored(unit.Item)>0?"放置":"去制作";
        }
        List<GuideRow> ITerminal.Guide(){
            if(net.Cores>0 && net.Stock.Limit>0)return null;
            var core=AE.Devices.All[0];var drive=AE.Devices.All[4];
            bool known=Known(Research.Start),disk=false;string trouble="";
            foreach(var p in net.Nodes){
                if(p.Kind==Kind.Core && !p.Online)trouble=p.Reason;
                if(p.Kind==Kind.Drive)disk=true;
            }
            var rows=new List<GuideRow>();
            rows.Add(new GuideRow{Done=known,Title="研究“数字网络”",Detail="解锁控制器 I 和 4K 盘柜",Button=known?null:"查看科技",Command=delegate{JumpToTech(Research.Start);}});
            rows.Add(new GuideRow{Done=net.Cores>0,Title="放置控制器并通电",Detail=net.Cores>0?"控制器已在线":trouble!=""?"已放置，"+trouble:"靠近电塔放置，会自动接入电网",
                Button=net.Cores>0?null:trouble!=""?"查看设备":StepName(core),Command=trouble!=""?delegate{view.Go(3);}:BuildStep(core)});
            rows.Add(new GuideRow{Done=disk,Title="放置盘柜",Detail=disk?"盘柜已放置，等待控制器上线":"提供存储空间，放在同一行星任意位置",
                Button=disk?null:StepName(drive),Command=BuildStep(drive)});
            rows.Add(new GuideRow{Title="存入物资",Detail="网络上线后，这里会变成库存页"});
            rows.Add(new GuideRow{Title="让机器自动工作",Detail="研究“自动采集”“自动加工”，在范围内放置机器"});
            return rows;
        }
    }
}
