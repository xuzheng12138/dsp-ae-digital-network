using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;

namespace AE {
    public sealed partial class Plugin {
        // Extra row belongs to the game's existing build menu. No interception of F1..F12.
        sealed class BuildKey {
            public UIButton widget;
            public Text count;
            public Image icon;
            public bool available;
        }
        readonly BuildKey[] keys=new BuildKey[10];
        static readonly string[] shortNames={"I","II","III","IV","4K","32K","256K","1M","接入点","端口"};
        GameObject buildStrip;
        UIBuildMenu buildOwner;
        int storageCategory;
        bool stripFailed;
        float stripRefresh;
        void RemoveStrip(){
            if(buildStrip!=null)Destroy(buildStrip);
            buildStrip=null;buildOwner=null;stripFailed=false;stripRefresh=0;
            Array.Clear(keys,0,keys.Length);
        }
        static T Part<T>(Transform t,string name) where T:Component{
            var child=t.Find(name);
            return child==null?null:child.GetComponent<T>();
        }
        // Panel and border of the native item picker behind each group of five keys.
        static void AddBank(RectTransform parent,StripLayout row,float side){
            var go=new GameObject("AE-KeyBank",typeof(RectTransform));
            go.layer=parent.gameObject.layer;
            var rect=(RectTransform)go.transform;
            rect.SetParent(parent,false);
            rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(.5f,.5f);
            rect.sizeDelta=new Vector2(row.Pitch*5+8,row.Height+4);
            rect.anchoredPosition=new Vector2(side*row.BankCenter,0);
            Skin.Backing(rect);
        }
        void CreateStrip(UIGame ui){
            var menu=ui.buildMenu;
            Transform parent=menu.childGroup.transform;
            Transform source=parent.Find("button-1");
            if(source==null && menu.childButtons!=null)
                foreach(var c in menu.childButtons)if(c!=null){source=c.transform;break;}
            if(source==null)throw new InvalidOperationException("Native build button missing");
            var pos=source.localPosition;
            Transform second=parent.Find("button-2");
            float step=second==null?52:second.localPosition.x-pos.x;
            if(step<40||step>85)step=52;
            var group=new GameObject("AE-BuildStrip",typeof(RectTransform));
            buildStrip=group;buildOwner=menu;group.layer=parent.gameObject.layer;
            group.SetActive(false);
            var box=(RectTransform)group.transform;
            box.SetParent(parent,false);box.pivot=box.anchorMin=box.anchorMax=new Vector2(.5f,.5f);
            var src=(RectTransform)source;
            var picture=Part<Image>(src,"icon");
            var visual=picture==null?src:picture.rectTransform;
            Vector3 first=parent.InverseTransformPoint(visual.TransformPoint(visual.rect.center));
            var title=ui.generalTips==null?null:ui.generalTips.modeText;
            float textWidth=title==null?108f:Mathf.Clamp(title.preferredWidth,108f,232f);
            var row=new StripLayout(step,Mathf.Clamp(src.rect.height,step-6f,step+10f),textWidth);
            box.sizeDelta=new Vector2(step*10+row.Gap+4,row.Height);
            box.localPosition=first+new Vector3(step*4.5f,row.Lift,0);
            AddBank(box,row,-1);AddBank(box,row,1);
            for(int i=0;i<keys.Length;i++){
                int k=StripLayout.Order[i];var item=units[k];
                var native=UnityEngine.Object.Instantiate(source.gameObject,box,false);
                native.name="AE-Build-"+k;
                var rt=(RectTransform)native.transform;
                // Changing the parent must not stretch an anchored vanilla button.
                Vector2 wh=((RectTransform)source).rect.size;
                rt.anchorMin=rt.anchorMax=new Vector2(.5f,.5f);
                if(wh.x>0 && wh.y>0)rt.sizeDelta=wh;
                rt.localPosition=pos-first+new Vector3(row.Offset(i),0,0);
                var widget=native.GetComponent<UIButton>();
                var btn=native.GetComponent<Button>();
                if(widget==null||btn==null)throw new InvalidOperationException("Unexpected vanilla button structure");
                // A fresh event also removes the persistent stock build action.
                btn.onClick=new Button.ButtonClickedEvent();
                btn.onClick.AddListener(delegate{SelectFromStrip(k);});
                btn.interactable=true;widget.button=btn;widget.enabled=true;
                widget.tips.type=UIButton.ItemTipType.Item;widget.tips.itemId=item.ID;widget.tips.itemCount=1;
                widget.tips.tipTitle="";widget.tips.tipText="";
                // The game fills these in when it first paints the original; a copy made before that would never show its window.
                widget.tips.corner=8;widget.tips.delay=.2f;widget.tips.offset=Vector2.zero;
                var art=Part<Image>(rt,"icon");var num=Part<Text>(rt,"count");var label=Part<Text>(rt,"text");
                if(art==null)throw new InvalidOperationException("Missing vanilla item image");
                art.sprite=pictures[k]!=null?pictures[k]:item.iconSprite;
                art.gameObject.SetActive(true);art.enabled=true;
                if(label!=null){label.text=shortNames[k];label.gameObject.SetActive(true);label.fontSize=11;label.alignment=TextAnchor.MiddleRight;label.rectTransform.sizeDelta=new Vector2(48,30);label.rectTransform.anchoredPosition=new Vector2(-27,-5);}
                if(num!=null)num.gameObject.SetActive(true);
                var cg=native.GetComponent<CanvasGroup>();
                if(cg!=null){cg.alpha=1;cg.interactable=true;cg.blocksRaycasts=true;}
                native.SetActive(true);
                keys[k]=new BuildKey{widget=widget,icon=art,count=num};
            }
            Logger.LogInfo("AE | build strip: 5+5, category="+storageCategory+", pitch="+step+", lift="+row.Lift+", center gap="+row.Gap);
        }
        int pressedKey=-1;float pressedAt;
        void SelectFromStrip(int k){
            if(!Ready || !placedReady || conflict || fault!="" || deviceError!="" || k<0||k>=keys.Length)return;
            var player=GameMain.mainPlayer;var dev=Devices.All[k];
            if(player.factory==null)return;
            try{
                if(!Known(dev.Gate)){JumpToTech(dev.Gate);return;}
                // As on a vanilla key, a double click opens the crafting window at this building.
                bool twice=pressedKey==k && Time.unscaledTime-pressedAt<.4f;pressedKey=twice?-1:k;pressedAt=Time.unscaledTime;
                if(twice){
                    waitingBuild=-1;if(player.inhandItemId==dev.Item && player.inhandItemCount==0)player.SetHandItems(0,0,0);
                    CloseNetwork();UIRoot.instance.uiGame.FocusOnReplicate(dev.Item);return;
                }
                if(player.inhandItemCount>0){UIRealtimeTip.Popup("请先放回手中的物品",false,2);return;}
                if(player.inhandItemId==dev.Item){
                    player.SetHandItems(0,0,0);return;
                }
                CloseNetwork();waitingBuild=k;readyFrame=Time.frameCount+1;stripRefresh=0;
            }catch(Exception ex){Logger.LogWarning("AE toolbar click: "+ex);}
        }
        void TickStrip(UIGame ui){
            if(stripFailed || !placedReady || deviceError!="" || conflict || fault!="" || storageCategory<1)return;
            try{
                var menu=ui.buildMenu;
                if(buildOwner!=null && buildOwner!=menu)RemoveStrip();
                bool show=menu!=null && menu.active && menu.currentCategory==storageCategory &&
                    menu.childGroup!=null && menu.childGroup.activeInHierarchy &&
                    !menu.isDismantleMode && !menu.isUpgradeMode && GameMain.mainPlayer.factory!=null &&
                    (ui.techTree==null || !ui.techTree.active) && (Sandbox||Known(Research.Start));
                if(!show){if(buildStrip!=null && buildStrip.activeSelf)buildStrip.SetActive(false);return;}
                if(buildStrip==null)CreateStrip(ui);
                if(!buildStrip.activeSelf){buildStrip.SetActive(true);stripRefresh=0;}
                if(Time.unscaledTime<stripRefresh)return;
                stripRefresh=Time.unscaledTime+.15f;
                var player=GameMain.mainPlayer;
                for(int i=0;i<keys.Length;i++){
                    var b=keys[i];var d=Devices.All[i];
                    bool enabled=Known(d.Gate);int n=player.package.GetItemCount(d.Item)+Stored(d.Item);
                    b.available=enabled;
                    b.widget.highlighted=player.inhandItemId==d.Item;
                    b.icon.color=enabled?new Color(.588f,.588f,.588f,.85f):new Color(.588f,.588f,.588f,.25f);
                    if(b.count!=null)b.count.text=enabled?(Sandbox?"∞":n.ToString()):"—";
                }
            }catch(Exception e){
                if(buildStrip!=null)buildStrip.SetActive(false);
                stripFailed=true;Logger.LogWarning("AE toolbar (other entry points remain available): "+e);
                FallbackSlots();
            }
        }
        // If a third-party UI removes the original child-group, use free native
        // build entries, inspecting actual occupants before writing any cell.
        void FallbackSlots(){
            try{
                var field=typeof(UIBuildMenu).GetField("protos",BindingFlags.NonPublic|BindingFlags.Static);
                var bars=field==null?null:field.GetValue(null) as ItemProto[,];if(bars==null)return;
                var used=new HashSet<int>();
                for(int y=1;y<bars.GetLength(0);y++)for(int x=1;x<bars.GetLength(1);x++)
                    if(bars[y,x]!=null)used.Add(100*y+x);
                foreach(var d in Devices.All){
                    int slot=Devices.NextSlot(used,storageCategory);
                    if(slot==0||slot/100>=bars.GetLength(0)||slot%100>=bars.GetLength(1))continue;
                    var item=units[d.Index];if(item==null)continue;
                    if(bars[slot/100,slot%100]==null){
                        item.BuildIndex=slot;bars[slot/100,slot%100]=item;used.Add(slot);
                    }
                }
            }catch(Exception e){Logger.LogWarning("AE alternate slots: "+e.Message);}
        }
    }
}
