using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace AE {
    internal enum Frame {None,Window,Popup}
    // Places copies of native controls (see Skin). Every panel is parented to the
    // vanilla window it belongs to, so visibility, scale and dragging follow it.
    internal sealed class Dock {
        // Text colours of the vanilla windows. Their text material brightens them.
        internal static readonly Color Ice=new Color(.588f,.588f,.588f,1),Muted=new Color(.40f,.40f,.40f,.80f),
            Active=new Color(.38f,.85f,1,.78f),Gold=new Color(.99f,.59f,.37f,.76f),Orange=Gold;
        static readonly Color Picture=new Color(.588f,.588f,.588f,1),Caption=new Color(.51f,.52f,.56f,1);
        internal readonly RectTransform Root,Owner;
        readonly Text title;
        readonly Button close;
        Action closing;
        readonly List<Text> texts=new List<Text>();
        readonly List<Image> images=new List<Image>(),cells=new List<Image>();
        readonly List<InputField> inputs=new List<InputField>();
        readonly List<Target>[] targets={new List<Target>(),new List<Target>(),new List<Target>()};
        readonly int[] used=new int[3];
        int nt,ni,nf,nc;
        RectTransform well,mark;
        bool wellOn,markOn;
        sealed class Target{public UIButton widget;public Button button;public Text text;public Action command;}

        static void At(RectTransform r,float x,float y,float w,float h){
            if(!r.gameObject.activeSelf)r.gameObject.SetActive(true);
            r.anchorMin=r.anchorMax=r.pivot=new Vector2(0,1);r.localScale=Vector3.one;
            r.anchoredPosition=new Vector2(x,-y);r.sizeDelta=new Vector2(w,h);
        }
        static void Stretch(RectTransform r,float side){
            r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=new Vector2(side,0);r.offsetMax=new Vector2(-side,0);
        }
        public Dock(RectTransform host,int width,int height,Frame frame){
            Skin.Check();
            var go=new GameObject("AE-network",typeof(RectTransform));go.layer=host.gameObject.layer;
            Owner=host;Root=(RectTransform)go.transform;Root.SetParent(host,false);At(Root,0,0,width,height);
            if(frame==Frame.Window)Skin.WindowFrame(Root,out title,out close);
            else if(frame==Frame.Popup)Skin.PopupFrame(Root,out title,out close);
            if(close!=null){
                close.onClick.AddListener(delegate{if(closing!=null)closing();});
                if(frame==Frame.Window)close.transform.parent.gameObject.SetActive(false);else close.gameObject.SetActive(false);
            }
        }
        public void PinToTitle(){
            if(Owner==null||Root==null)return;
            Root.anchoredPosition=new Vector2(Mathf.Clamp(Owner.rect.width*.46f,95f,Mathf.Max(95,Owner.rect.width-215)), -32);
        }
        public void Show(bool on){if(Root!=null && Root.gameObject.activeSelf!=on)Root.gameObject.SetActive(on);}
        public void Remove(){if(Root!=null)UnityEngine.Object.Destroy(Root.gameObject);}
        // Opens at a point of the owner and stays on the screen.
        public void Drop(float x,float y){
            float left,right,top,bottom;Root.SetAsLastSibling();
            if(ScreenEdges(out left,out right,out top,out bottom)){
                x=Mathf.Clamp(x,left,Mathf.Max(left,right-Root.sizeDelta.x));
                y=Mathf.Clamp(y,top,Mathf.Max(top,bottom-Root.sizeDelta.y));
            }
            Root.anchoredPosition=new Vector2(x,-y);
        }
        public bool Hovered(){
            if(Root==null || !Root.gameObject.activeInHierarchy)return false;
            var canvas=Root.GetComponentInParent<Canvas>();if(canvas==null)return false;canvas=canvas.rootCanvas;
            return RectTransformUtility.RectangleContainsScreenPoint(Root,Input.mousePosition,canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:canvas.worldCamera);
        }
        // The visible area in the owner's own units, measured from its top left corner.
        bool ScreenEdges(out float left,out float right,out float top,out float bottom){
            left=right=top=bottom=0;
            Canvas canvas=Owner.GetComponentInParent<Canvas>();
            if(canvas==null)return false;
            var parent=canvas.rootCanvas.transform as RectTransform;if(parent==null)return false;
            var rect=parent.rect;
            Vector3 lo=Owner.InverseTransformPoint(parent.TransformPoint(new Vector3(rect.xMin,rect.yMin,0)));
            Vector3 hi=Owner.InverseTransformPoint(parent.TransformPoint(new Vector3(rect.xMax,rect.yMax,0)));
            left=lo.x-Owner.rect.xMin+10;right=hi.x-Owner.rect.xMin-10;
            top=Owner.rect.yMax-hi.y+8;bottom=Owner.rect.yMax-lo.y-8;
            return true;
        }
        // The picture of a native window starts this far inside its rectangle.
        const float Edge=14;
        // Coordinates are in the native panel's reference units, not OS pixels.
        public void Align(bool beside){
            if(Owner==null||Root==null)return;
            float left,right,top,bottom;if(!ScreenEdges(out left,out right,out top,out bottom))return;
            float w=Root.sizeDelta.x,h=Root.sizeDelta.y;
            float ow=Owner.rect.width,oh=Owner.rect.height;
            float scale=Mathf.Min(1,Mathf.Min((right-left)/w,(bottom-top)/h));
            if(scale<=.01f || float.IsNaN(scale))return;
            float x=Edge,y=oh-8;
            if(beside || bottom-y<h*scale){
                float roomRight=right-ow-10,roomLeft=-left-10;
                if(Mathf.Max(roomRight,roomLeft)>w*.70f)scale=Mathf.Min(scale,Mathf.Max(roomRight,roomLeft)/w);
                x=roomRight>=roomLeft?ow-6:-w*scale+6;
                y=Edge;
                if(!beside && roomRight<w*.70f && roomLeft<w*.70f)y=-h*scale+8;
            }
            x=Mathf.Clamp(x,left,Mathf.Max(left,right-w*scale));
            y=Mathf.Clamp(y,top,Mathf.Max(top,bottom-h*scale));
            Root.anchoredPosition=new Vector2(x,-y);Root.localScale=Vector3.one*scale;
        }
        // Fills the place of the owner window: a little smaller when the screen is narrow, then the owner moves aside.
        public Vector2 Cover(float least){
            float left,right,top,bottom;if(Owner==null || Root==null || !ScreenEdges(out left,out right,out top,out bottom))return Vector2.zero;
            float w=Root.sizeDelta.x,h=Root.sizeDelta.y,scale=Mathf.Clamp(Mathf.Min((right-Edge)/w,(bottom-Edge)/h),least,1);
            Root.localScale=Vector3.one*scale;Root.anchoredPosition=new Vector2(Edge,-Edge);
            return new Vector2(Mathf.Min(0,right-Edge-w*scale),Mathf.Max(0,Edge+h*scale-bottom));
        }
        public void Begin(){nt=ni=nf=nc=0;used[0]=used[1]=used[2]=0;wellOn=markOn=false;Show(true);}
        static void Off(Component c){if(c.gameObject.activeSelf)c.gameObject.SetActive(false);}
        public void End(){
            for(int i=nt;i<texts.Count;i++)Off(texts[i]);
            for(int i=ni;i<images.Count;i++)Off(images[i]);
            for(int i=nc;i<cells.Count;i++)Off(cells[i]);
            for(int i=nf;i<inputs.Count;i++)Off(inputs[i]);
            for(int k=0;k<3;k++)for(int i=used[k];i<targets[k].Count;i++)Off(targets[k][i].widget);
            if(well!=null && !wellOn)well.gameObject.SetActive(false);
            if(mark!=null && !markOn)mark.gameObject.SetActive(false);
        }
        // The title and the close button are part of the native frame.
        public void Title(string text,Action click){
            if(title!=null && title.text!=text)title.text=text;
            closing=click;if(close==null)return;
            var box=close.transform.parent==Root?close.gameObject:close.transform.parent.gameObject;
            if(box.activeSelf!=(click!=null))box.SetActive(click!=null);
        }
        void Well(bool picker,float x,float y,float w,float h){
            if(well==null)well=picker?Skin.PickerWell(Root):Skin.GridWell(Root);
            At(well,x,y,w,h);well.SetAsLastSibling();wellOn=true;
        }
        void Block(float x,float y,float w,float h,bool tiled){
            if(nc==cells.Count)cells.Add(Skin.Cells(Root));
            var im=cells[nc++];im.type=tiled?Image.Type.Tiled:Image.Type.Simple;
            At(im.rectTransform,x,y,w,h);im.rectTransform.SetAsLastSibling();
        }
        void Mark(float x,float y,float s){
            if(mark==null)mark=Skin.Mark(Root);
            At(mark,x,y,s,s);mark.SetAsLastSibling();markOn=true;
        }
        // Cells of the fuel picker.
        public void Cells(int fuels,int selected){
            Well(true,FuelGrid.WellX,FuelGrid.WellY,FuelGrid.WellWidth,FuelGrid.WellHeight(fuels));
            for(int i=0;i<=fuels;i++)Block(FuelGrid.X(i),FuelGrid.Y(i),FuelGrid.Tile,FuelGrid.Tile,false);
            if(selected>=0)Mark(FuelGrid.X(selected),FuelGrid.Y(selected),FuelGrid.Tile);
        }
        public void PickerTray(float x,float y,float w,float h){Well(true,x,y,w,h);}
        public void InventoryTray(int selected){
            var g=SlotLayout.Stock;
            Well(false,g.Left-4,g.Top-4,g.Width+8,g.Height+8);Block(g.Left,g.Top,g.Width,g.Height,true);
            if(selected>=0)Mark(g.X(selected)-1,g.Y(selected)-1,g.Tile+2);
        }
        public void ListTray(ListLayout g){
            Well(false,ListLayout.Left,g.Top-4,ListLayout.Width,g.Height);
            for(int i=0;i<g.Used;i++)Block(ListLayout.SlotX,g.SlotY(i),g.Slot,g.Slot,false);
        }
        public void Label(int x,int y,int w,int h,string s,Color c,int px=15,TextAnchor anchor=TextAnchor.MiddleLeft){
            if(nt==texts.Count)texts.Add(Skin.Label(Root));
            var t=texts[nt++];At(t.rectTransform,x,y-4,w,h+8);Write(t,s,c,px,anchor);t.rectTransform.SetAsLastSibling();
        }
        static void Write(Text t,string s,Color c,int px,TextAnchor anchor){
            t.text=s??"";t.color=c==Color.white?Ice:c;t.fontSize=px;t.alignment=anchor;
            t.horizontalOverflow=HorizontalWrapMode.Wrap;t.verticalOverflow=VerticalWrapMode.Truncate;
            t.resizeTextForBestFit=true;t.resizeTextMinSize=Math.Min(px,10);t.resizeTextMaxSize=px;
        }
        public void Art(int x,int y,int w,int h,Sprite art,Color color){
            if(ni==images.Count){
                var go=new GameObject("AE-art",typeof(RectTransform));go.layer=Root.gameObject.layer;go.transform.SetParent(Root,false);
                var fresh=go.AddComponent<Image>();fresh.raycastTarget=false;images.Add(fresh);
            }
            var im=images[ni++];At(im.rectTransform,x,y,w,h);im.sprite=art;im.preserveAspect=art!=null;
            im.color=color;im.material=art!=null?Skin.Glow:null;im.rectTransform.SetAsLastSibling();
        }
        public void Icon(int x,int y,int size,int item){
            var p=LDB.items.Select(item);if(p!=null && p.iconSprite!=null)Art(x,y,size,size,p.iconSprite,Picture);
        }
        // A picture that opens the game's own item window under the mouse. A click goes to the row behind it.
        public void ItemAt(int x,int y,int size,int item,Action click){
            ActionAt(x-3,y-3,size+6,size+6,"",click,false,true,false,item);Icon(x,y,size,item);
        }
        public bool Tipped(){foreach(var t in targets[2])if(t.widget.tips.itemId>0 && t.widget.isActiveAndEnabled && t.widget.tipShowing)return true;return false;}
        static void Tip(UIButton b,int item){
            if(b.tips.itemId==item)return;
            b.CloseTip();b.tips.itemId=item;b.tips.itemCount=0;b.tips.itemInc=0;b.tips.type=UIButton.ItemTipType.Item;
            b.tips.corner=3;b.tips.delay=.2f;b.tips.offset=Vector2.zero;
        }
        // Three native controls: the small window button, the tab and the list row.
        public void ActionAt(int x,int y,int w,int h,string caption,Action click,bool active=false,bool cell=false,bool tab=false,int item=0){
            int kind=cell?2:tab?1:0;var list=targets[kind];
            if(used[kind]==list.Count){
                var t=new Target();
                t.widget=kind==0?Skin.Button(Root):kind==1?Skin.Tab(Root):Skin.Row(Root);
                t.button=t.widget.GetComponent<Button>();t.text=t.widget.GetComponentInChildren<Text>(kind!=2);
                if(kind==2)t.text=null;
                if(t.button!=null)t.button.onClick.AddListener(delegate{if(t.command!=null)t.command();});
                else t.widget.onClick+=delegate(int data){if(t.command!=null)t.command();};
                list.Add(t);
            }
            var target=list[used[kind]++];target.command=click;Tip(target.widget,item);
            var r=(RectTransform)target.widget.transform;At(r,x,y,w,h);r.SetAsLastSibling();
            if(target.button!=null)target.button.interactable=click!=null;
            if(kind==0)Skin.Lit(target.button,active);else target.widget.highlighted=active;
            if(target.text==null)return;
            Stretch(target.text.rectTransform,2);
            var color=target.text.color;
            // The tab's own colour change is part of the native control.
            if(kind==0)color=click==null?new Color(Caption.r,Caption.g,Caption.b,.35f):active?Ice:Caption;
            Write(target.text,caption,color,kind==1?16:h<=24?12:13,TextAnchor.MiddleCenter);
        }
        public void Field(int x,int y,int w,int h,string text,bool numeric,Action<string> changed){
            if(nf==inputs.Count){
                var input=Skin.Field(Root);
                input.lineType=InputField.LineType.SingleLine;
                input.contentType=numeric?InputField.ContentType.IntegerNumber:InputField.ContentType.Standard;
                input.characterLimit=numeric?5:36;input.onValueChanged.AddListener(delegate(string s){changed(s);});
                Stretch(input.textComponent.rectTransform,6);input.textComponent.alignment=TextAnchor.MiddleLeft;
                inputs.Add(input);
            }
            var f=inputs[nf++];At((RectTransform)f.transform,x,y,w,h);f.transform.SetAsLastSibling();
            if(!f.isFocused && f.text!=text)f.SetTextWithoutNotify(text);
        }
        public bool Typing(){foreach(var field in inputs)if(field.isActiveAndEnabled && field.isFocused)return true;return false;}
    }
}
