using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace AE {
    // Every visible part of the interface is a copy of an object the game itself uses.
    // Nothing here draws a shape of its own.
    internal static class Skin {
        static GameObject hold;
        // Copies are made below an inactive object, so they wake up only when ready.
        static Transform Hold {
            get{
                if(hold==null){hold=new GameObject("AE-Skin");hold.SetActive(false);UnityEngine.Object.DontDestroyOnLoad(hold);}
                return hold.transform;
            }
        }
        static UIGame Game {get{return UIRoot.instance.uiGame;}}
        static Transform Part(Component window,string path){
            var t=window==null?null:window.transform.Find(path);
            if(t==null)throw new InvalidOperationException("Native interface part missing: "+(window==null?"window":window.name)+"/"+path);
            return t;
        }
        static T Need<T>(T part,string name) where T:Component{
            if(part==null)throw new InvalidOperationException("Native interface part missing: "+name);
            return part;
        }
        // The game's crafting window has the plain frame with a single close button.
        static Transform Window(string path){return Part(Game.replicator,path);}
        static Transform Picker(string path){return Part(Game.itemPicker,path);}
        static Transform Storage(string path){return Part(Game.storageWindow,path);}
        // Fails before anything has been created.
        internal static void Check(){
            Window("shadow");Window("panel-bg/title-text");Window("panel-bg/btn-box/close-wnd-btn");
            foreach(string s in new[]{"shadow","bg","border","title-text","x","content/bg","content/sel-img"})Picker(s);
            Storage("storage/bg");Storage("storage/icon-bg");
            Need(Game.assemblerWindow,"assembler window");Need(Game.assemblerWindow.copyButton,"copy button");Need(Game.replicator.sandboxAddUsefulItemButton,"button");Need(Game.assemblerWindow.stateText,"state text");
            Need(Game.stationWindow,"station window");Need(Game.stationWindow.stationSettingTabBtn,"tab");
            Need(Game.statWindow,"statistics window");Need(Game.statWindow.horProUIBtn,"list button");Need(Game.statWindow.productNameInputField,"search field");
        }
        internal static RectTransform Copy(Component source,Transform parent,string name){
            var go=UnityEngine.Object.Instantiate(source.gameObject,Hold,false);go.name="AE-"+name;
            // The text, the drag handler and the actions belong to the original.
            foreach(var x in go.GetComponentsInChildren<Localizer>(true))UnityEngine.Object.DestroyImmediate(x);
            foreach(var x in go.GetComponentsInChildren<EventTrigger>(true))UnityEngine.Object.DestroyImmediate(x);
            foreach(var x in go.GetComponentsInChildren<Button>(true))x.onClick=new Button.ButtonClickedEvent();
            var from=source.GetComponentsInChildren<UIButton>(true);var to=go.GetComponentsInChildren<UIButton>(true);
            for(int i=0;i<to.Length && i<from.Length;i++){
                to[i].highlighted=false;to[i].eventReceiver=null;
                to[i].tips.itemId=0;to[i].tips.tipTitle="";to[i].tips.tipText="";
                if(to[i].transitions==null)continue;
                // The original may be under the mouse or switched on at this moment.
                for(int k=0;k<to[i].transitions.Length;k++){
                    var t=to[i].transitions[k];Color c=from[i].transitions[k].normalColor;
                    if(t.target!=null && c!=Color.clear)t.target.color=c;
                }
            }
            foreach(var t in go.GetComponentsInChildren<Transform>(true))t.gameObject.layer=parent.gameObject.layer;
            go.transform.SetParent(parent,false);go.SetActive(true);
            return (RectTransform)go.transform;
        }
        static void Fill(RectTransform r,float grow){
            r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.pivot=new Vector2(.5f,.5f);
            r.offsetMin=new Vector2(-grow,-grow);r.offsetMax=new Vector2(grow,grow);
        }
        // The native window picture has a transparent margin of this width.
        const float Margin=14;
        internal static void WindowFrame(RectTransform root,out Text title,out Button close){
            var shadow=Copy(Window("shadow"),root,"shadow");Fill(shadow,Margin);
            var panel=Copy(Window("panel-bg"),root,"panel");Fill(panel,Margin);
            title=panel.Find("title-text").GetComponent<Text>();
            var box=panel.Find("btn-box");close=box.Find("close-wnd-btn").GetComponent<Button>();
            box.Find("close-wnd-btn").gameObject.SetActive(true);
        }
        internal static void PopupFrame(RectTransform root,out Text title,out Button close){
            Copy(Picker("shadow"),root,"shadow");Copy(Picker("bg"),root,"panel");Copy(Picker("border"),root,"border");
            title=Copy(Picker("title-text"),root,"title").GetComponent<Text>();
            close=Copy(Picker("x"),root,"close").GetComponent<Button>();
        }
        // Panel and border without shadow, title and close button.
        internal static void Backing(RectTransform root){
            var bg=Copy(Picker("bg"),root,"panel");Copy(Picker("border"),root,"border");
            foreach(var g in bg.GetComponentsInChildren<Graphic>(true))g.raycastTarget=false;
        }
        internal static RectTransform GridWell(Transform root){return Copy(Storage("storage/bg"),root,"well");}
        internal static RectTransform PickerWell(Transform root){return Copy(Picker("content/bg"),root,"well");}
        internal static RectTransform Mark(Transform root){
            var r=Copy(Picker("content/sel-img"),root,"mark");r.GetComponent<Image>().raycastTarget=false;return r;
        }
        // The storage window's cell picture. One image covers a whole block of cells.
        internal static Image Cells(Transform root){
            var r=Copy(Storage("storage/icon-bg"),root,"cells");var im=r.GetComponent<Image>();
            // The stock material reads the item list of the storage window.
            im.material=Game.itemPicker.typeButton1.GetComponent<Image>().material;
            im.type=Image.Type.Tiled;im.raycastTarget=false;return im;
        }
        internal static Text Label(Transform root){
            var t=Copy(Game.assemblerWindow.stateText,root,"label").GetComponent<Text>();
            t.raycastTarget=false;t.supportRichText=false;t.gameObject.SetActive(true);
            foreach(Transform c in t.transform)c.gameObject.SetActive(false);
            return t;
        }
        internal static Material Glow {get{return Window("panel-bg/btn-box/close-wnd-btn/x-icon").GetComponent<Image>().material;}}
        // The assembler's copy button. Its hover and disabled colours are in its Button part.
        internal static UIButton Button(Transform root){return Copy(Game.assemblerWindow.copyButton,root,"button").GetComponent<UIButton>();}
        // It has no "on" state, so it takes the plate colour of the replicator's cyan button.
        internal static void Lit(Button b,bool on){
            var source=on?Game.replicator.sandboxAddUsefulItemButton.transitions[0].mouseoverColor:Plate;
            if(b.image.color!=source)b.image.color=source;
            var tint=b.colors;var normal=on?Color.white:Game.assemblerWindow.copyButton.GetComponent<Button>().colors.normalColor;
            if(tint.normalColor!=normal){tint.normalColor=tint.selectedColor=normal;b.colors=tint;}
        }
        static Color Plate {get{return Game.assemblerWindow.copyButton.GetComponent<Image>().color;}}
        internal static UIButton Tab(Transform root){return Copy(Game.stationWindow.stationSettingTabBtn,root,"tab").GetComponent<UIButton>();}
        internal static UIButton Row(Transform root){
            var b=Copy(Game.statWindow.horProUIBtn,root,"row").GetComponent<UIButton>();
            foreach(var t in b.GetComponentsInChildren<Text>(true))t.gameObject.SetActive(false);
            return b;
        }
        internal static InputField Field(Transform root){
            var f=Copy(Game.statWindow.productNameInputField,root,"field").GetComponent<InputField>();
            f.onValueChanged=new InputField.OnChangeEvent();f.onEndEdit=new InputField.EndEditEvent();f.SetTextWithoutNotify("");
            return f;
        }
    }
}
