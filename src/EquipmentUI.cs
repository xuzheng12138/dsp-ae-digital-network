using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace AE {
    public sealed partial class Plugin {
        Dock equipment,fuelMenu;
        bool fuelOpen,fuelAll;
        int selectedEntity=-1;
        float nextEquipment;
        int compactButton;
        HeaderLayout header;
        readonly List<ItemAction> actions=new List<ItemAction>(6);
        void SelectHost(){
            var player=GameMain.mainPlayer;
            var inspect=player.controller==null?null:player.controller.actionInspect;
            if(inspect==null || player.factory==null)return;
            int id=inspect.hoveringEntityId;
            if(id<=0 || id>=player.factory.entityCursor)return;
            CloseNetwork();
            inspect.SetInspectee(EObjectType.Entity,id);
            nextEquipment=0;
        }
        RectTransform FindOwner(UIGame ui,EntityData e,out Text font){
            font=null;
            if(e.assemblerId>0){
                var w=ui.assemblerWindow;
                if(w!=null && w.active && w.assemblerId==e.assemblerId){font=w.titleText;return w.windowTrans;}
            }else if(e.labId>0){
                var w=ui.labWindow;
                if(w!=null && w.active && w.labId==e.labId){font=w.titleText;return w.windowTrans;}
            }else if(e.powerGenId>0){
                var w=ui.generatorWindow;
                if(w!=null && w.active && w.generatorId==e.powerGenId){font=w.titleText;return w.rectTransform;}
            }else if(e.ejectorId>0){
                var w=ui.ejectorWindow;
                if(w!=null && w.active && w.ejectorId==e.ejectorId){font=w.titleText;return w.windowTrans;}
            }else if(e.siloId>0){
                var w=ui.siloWindow;
                if(w!=null && w.active && w.siloId==e.siloId){font=w.titleText;return w.windowTrans;}
            }else if(e.fractionatorId>0){
                var w=ui.fractionatorWindow;
                if(w!=null && w.active && w.fractionatorId==e.fractionatorId){font=w.titleText;return (RectTransform)w.transform;}
            }else if(e.stationId>0){
                var w=ui.stationWindow;
                if(w!=null && w.active && w.stationId==e.stationId){font=w.titleText;return w.windowTrans;}
            }else if(e.minerId>0){
                var w=ui.minerWindow;
                if(w!=null && w.active && w.minerId==e.minerId){font=w.titleText;return w.windowTrans;}
            }else if(e.storageId>0){
                var w=ui.storageWindow;
                if(w!=null && w.active && w.storageId==e.storageId){font=w.titleText;return w.windowTrans;}
            }else if(e.powerNodeId>0){
                var w=ui.nodeWindow;
                if(w!=null && w.active && w.nodeId==e.powerNodeId){font=w.titleText;return w.windowTrans;}
            }
            return null;
        }
        void EquipmentTick(UIGame ui) {
            if(!visible && !conflict && fault=="" && GameMain.mainPlayer.controller!=null){
                var a=GameMain.mainPlayer.controller.actionInspect;var f=GameMain.mainPlayer.factory;
                if(a!=null&&f!=null&&a.inspectType==EObjectType.Entity && a.inspectId>0 && a.inspectId<f.entityCursor){
                    int id=a.inspectId;
                    var e=f.entityPool[id];
                    if(e.id==id && (Devices.IsUnit(e.protoId) || main.Locate(f.planetId,id)!=null || MemberAt(f.planetId,id)!=null)){
                        Text t;var host=FindOwner(ui,e,out t);
                        if(host!=null && host.gameObject.activeInHierarchy){
                            if(id!=selectedEntity){
                                selectedEntity=id;nextEquipment=0;fuelOpen=false;compactButton=0;
                                if(OpenDrive(f,e))return;
                            }
                            // A click anywhere else closes the fuel list, like a native drop-down.
                            if(fuelOpen && Input.GetMouseButtonDown(0) && fuelMenu!=null && !fuelMenu.Hovered() && !(equipment!=null && equipment.Hovered())){fuelOpen=false;fuelMenu.Show(false);}
                            if(Time.unscaledTime>=nextEquipment || equipment==null || equipment.Root==null || equipment.Owner!=host){
                                nextEquipment=Time.unscaledTime+.24f;
                                header=new HeaderLayout(Mathf.FloorToInt(host.rect.width),t==null?92:Mathf.CeilToInt(t.preferredWidth),e.storageId>0?28:0);
                                if(header.Width==0){if(equipment!=null)equipment.Show(false);if(fuelMenu!=null)fuelMenu.Show(false);return;}
                                if(equipment==null || equipment.Root==null || equipment.Owner!=host){
                                    if(equipment!=null)equipment.Remove();
                                    equipment=new Dock(host,header.Width,HeaderLayout.Height,Frame.None);
                                }
                                equipment.Root.sizeDelta=new Vector2(header.Width,HeaderLayout.Height);
                                equipment.Root.anchoredPosition=new Vector2(header.X,-header.Y);
                                equipment.Begin();PaintEquipment(f,e);equipment.End();PaintFuel(host,f,e);
                            }
                            return;
                        }
                    }
                }
            }
            HideEquipment();
        }
        void HideEquipment(){
            if(equipment!=null)equipment.Show(false);
            if(fuelMenu!=null)fuelMenu.Show(false);
            selectedEntity=-1;nextEquipment=0;fuelOpen=false;
        }
        void PaintFuel(RectTransform host,PlanetFactory f,EntityData e){
            var m=fuelOpen?MemberAt(f.planetId,e.id):null;
            if(m==null || !m.Linked || m.Kind!=Kind.Generator){fuelOpen=false;if(fuelMenu!=null)fuelMenu.Show(false);return;}
            if(fuelMenu==null || fuelMenu.Root==null || fuelMenu.Owner!=host){
                if(fuelMenu!=null)fuelMenu.Remove();
                fuelMenu=new Dock(host,FuelGrid.Width,100,Frame.Popup);
            }
            var needs=Fuels(f,f.powerSystem.genPool[e.powerGenId].fuelMask);var rows=FuelList(needs);
            int chosen=BurnerChoice(f,e.id,needs);
            fuelMenu.Begin();fuelMenu.Root.sizeDelta=new Vector2(FuelGrid.Width,FuelGrid.Height(rows.Count));
            FuelMenu.Paint(fuelMenu,rows,chosen,m.Reason!=""?m.Reason:chosen==0?"先烧超出上限最多的":"有多少烧多少",Alike(f,m).Count,fuelAll,
                delegate(int item){PickFuel(f,m,item);fuelOpen=false;},delegate{fuelAll=!fuelAll;},delegate{fuelOpen=false;},
                delegate(Action a){return OnDevice(f,e,a);});
            fuelMenu.End();fuelMenu.Drop(host.rect.width-FuelGrid.Width-12,header.Y+HeaderLayout.Height+12);
        }
        Action OnDevice(PlanetFactory f,EntityData e,Action process){
            return delegate{
                if(!Ready || conflict || fault!="" || GameMain.mainPlayer.factory!=f || e.id>=f.entityCursor)return;
                var fresh=f.entityPool[e.id];
                if(fresh.id!=e.id || fresh.protoId!=e.protoId || (fresh.pos-e.pos).sqrMagnitude>.16f)return;
                try{
                    lock(sync)On(NetAt(f.planetId),delegate{
                        if(selectedEntity!=e.id || equipment==null || !equipment.Root.gameObject.activeInHierarchy)return;
                        note="";process();nextEquipment=0;nextUI=0;
                        if(note!="" && !visible)UIRealtimeTip.Popup(note,false,2);
                    });
                }catch(Exception ex){Logger.LogError(ex);UIRealtimeTip.Popup("操作未完成，请检查日志",false,2);}
            };
        }
        // A drive is only capacity. Opening one shows the network stock, unless
        // something physical is still waiting in its slots.
        bool OpenDrive(PlanetFactory f,EntityData e){
            var d=Devices.ByItem(e.protoId);
            if(d==null || d.Kind!=Kind.Drive || e.storageId<=0)return false;
            var p=net.Find(f.planetId,e.id);var box=f.factoryStorage.storagePool[e.storageId];
            if(p==null || !p.Online || p.Mode==2 || box==null || !box.isEmpty)return false;
            HideEquipment();
            GameMain.mainPlayer.controller.actionInspect.InspectNothing();
            UIRoot.instance.uiGame.ShutStorageWindow();
            OpenNetwork(0);return true;
        }
        void AddControl(string caption,int width,Action handler,bool active=false){
            actions.Add(new ItemAction{Text=caption,Width=width,Active=active,Handler=handler});
        }
        void PaintEquipment(PlanetFactory f,EntityData e){
            actions.Clear();
            var p=net.Find(f.planetId,e.id);
            var dev=Devices.ByItem(e.protoId);
            if(dev!=null && !registered)return;
            if(p==null && dev!=null)p=Detect(f,e.id);
            string state;bool good;
            if(p!=null)PaintNode(p,dev,out state,out good);
            else{
                var m=MemberAt(f.planetId,e.id);if(m==null)return;
                PaintMember(f,m,out state,out good);
            }
            AddControl("库存",45,delegate{OpenNetwork(0);});
            HeaderBar.Paint(equipment,header.Width,actions,state,good,Devices.All[0].Item,compactButton,
                delegate(Action a){return OnDevice(f,e,a);},delegate{compactButton=(compactButton+1)%Math.Max(1,actions.Count);});
        }
        void PaintMember(PlanetFactory f,Member m,out string state,out bool good){
            int id=m.Entity;var kind=m.Kind;good=m.Linked;
            state=m.Linked?m.Reason!=""?m.Reason:"已接入":m.Reason;
            if(m.Belted)return;
            if(m.Fixed!="" && !Known(Research.Gate(kind))){int gate=Research.Gate(kind);AddControl("研究",46,delegate{JumpToTech(gate);});return;}
            if(kind==Kind.Station || m.Fixed=="已断开"){
                bool on=kind==Kind.Station?m.Fixed=="":false;
                AddControl(on?"断开":"接入",46,delegate{SetLinked(f,id,kind,!on);});return;
            }
            if(m.Linked && m.Product>0 && kind!=Kind.Research && !Consumes(kind)){
                int item=m.Product;
                if(m.Machine!=null){
                    if(m.Machine.Full!=0)state=Label(m.Machine.Full)+"已满";
                    else if(m.Machine.Lack!=0)state="缺 "+Label(m.Machine.Lack);
                    else if(m.Machine.Busy)state="生产中";
                    else if(net.Stock.Get(item)>=router.Goal(net,item))state="已达上限";
                    good=m.Machine.Full==0 && m.Machine.Lack==0;
                }else if(net.Stock.Get(item)>=router.Goal(net,item))state="已达上限";
                // The limit belongs to the product, so every machine making it follows.
                AddControl("−",23,delegate{net.SetCap(item,Net.Step(net.CapOf(item),-1));});
                int cap=net.CapOf(item);
                AddControl(cap==0?"停产":Short(cap),48,delegate{note=Label(item)+" 库存上限  "+cap.ToString("N0");},net.Custom(item));
                AddControl("+",23,delegate{net.SetCap(item,Net.Step(net.CapOf(item),1));});
            }
            if(m.Linked && Consumes(kind))good=m.Reason=="";
            if(m.Linked && kind==Kind.Generator){
                int fuel=BurnerChoice(f,id,Fuels(f,f.powerSystem.genPool[f.entityPool[id].powerGenId].fuelMask));
                string text=fuel==0?"燃料 自动":"只烧 "+Label(fuel);
                AddControl(text,text.Length*14+8,delegate{fuelOpen=!fuelOpen;},fuel>0 || fuelOpen);
            }
            AddControl("断开",46,delegate{SetLinked(f,id,kind,false);});
        }
        static string Short(int n){return TerminalView.Short(n);}
        void PaintNode(Port p,Device dev,out string state,out bool good){
            state=p.Online?"在线":p.Reason;good=p.Online;
            if(p.Kind==Kind.Core){
                World w;
                if(p.Online && worlds.TryGetValue(p.Planet,out w))state="机器 "+w.Used+" 台";
                if(p.Online && p.Tier>=Net.SprayTier)AddControl("喷涂",46,delegate{
                    net.Spray=!net.Spray;int left=SprayStock();
                    note=!net.Spray?"已关闭自动喷涂":left>0?"自动喷涂已开启，网络里有增产剂 "+left.ToString("N0"):"自动喷涂已开启，请把增产剂存入网络";
                },net.Spray);
                AddControl("设备",46,delegate{OpenNetwork(3);});
            }else if(p.Kind==Kind.Node){
                World w;
                if(p.Online && worlds.TryGetValue(p.Planet,out w) && w.Core!=null)
                    state=Net.Range[w.Core.Tier]>=Net.Global?"已覆盖全球":"覆盖 "+Net.NodeRange[w.Core.Tier]+" 米";
                AddControl("设备",46,delegate{OpenNetwork(3);});
            }else{
                if(p.Online)state=Short(net.Stock.Used)+" / "+Short(net.Stock.Limit);
                if(p.Kind==Kind.Exchange || dev==null || p.Mode==2){
                    if(dev==null)AddControl("独立",42,delegate{p.Mode=0;},p.Mode==0);
                    AddControl("入库",42,delegate{p.Mode=1;},p.Mode==1);
                    AddControl("供货",42,delegate{p.Mode=2;note="为格子设置筛选后，会自动补满该物品";},p.Mode==2);
                }
            }
            // Modules from 0.1 and 0.2 that still sit on vanilla towers and depots.
            if(dev!=null)return;
            if(p.Tier<4){
                int gate=Research.For(p.Kind,p.Tier+1,false);
                AddControl(Known(gate)?"升级":"研究",43,delegate{if(Known(gate))Upgrade(p);else JumpToTech(gate);});
            }
            AddControl("卸下",42,delegate{Detach(p);});
        }
    }
}
