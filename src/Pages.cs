using System;
using System.Collections.Generic;
using UnityEngine;

namespace AE {
    internal sealed class StockRow {
        public int Item,Stock,Bag,Cap,Carry,Fuel;
        public string Name;
        public bool Custom;
    }
    internal sealed class ProductRow {
        public int Item,Stock,Goal,Cap,Machines,Working,Rate,Ordered;
        public string Name,State;
        public bool Custom,Good,Shared,Vent,CanSpray,Spray;
    }
    internal sealed class LoadRow {
        public int Item,Rate;
        public double Make,Use;
        public string Name,State,Detail;
        public bool Good,MakeSeen,UseSeen;
    }
    internal sealed class DeviceRow {
        public int Icon;
        public string Name,Place,State,Button;
        public bool Good;
        public Action Command;
    }
    internal sealed class GuideRow {
        public bool Done;
        public string Title,Detail,Button;
        public Action Command;
    }
    // Everything the view needs from the game. The offline preview implements it too.
    internal interface ITerminal {
        string Fault {get;}
        string Message {get;}
        // 0 running, 1 plain feedback, 2 needs attention.
        int MessageTone {get;}
        string Machines {get;}
        // Planet whose network is shown, null while there is only one.
        string Place {get;}
        void ChoosePlace();
        bool Paused {get;}
        int Used {get;}
        int Limit {get;}
        int DefaultCap {get;}
        bool CanCarry {get;}
        string Hand {get;}
        string DeviceSummary {get;}
        bool Samples {get;}
        List<StockRow> Stock();
        List<ProductRow> Products();
        // Detail is only filled in for the selected item.
        List<LoadRow> Loads(int selected);
        List<DeviceRow> Devices();
        // Null once the network can store items.
        List<GuideRow> Guide();
        Action Command(Action action);
        void ClearNote();
        void TogglePause();
        void Close();
        void StoreAll();
        void StoreHand();
        void Store(int item);
        void Take(int item,int count);
        void QuickTake(int item);
        int StackOf(int item);
        void StepCap(int item,int direction);
        void ResetCap(int item);
        void ToggleVent(int item);
        void ToggleSpray(int item);
        void StepFuel(int item);
        void StepCarry(int item,int direction);
        void StepDefault(int direction);
        void AddOrder(int item,int count);
        void CancelOrder(int item);
        void ClaimSamples();
    }

    internal sealed class TerminalView {
        internal static readonly string[] Tabs={"库存","生产","产能","设备"};
        public int Tab,Page,Selected;
        public bool ByCount;
        List<int> order=new List<int>();
        public string Search="",Amount="100";
        readonly Dock d;readonly ITerminal host;
        const int RowTop=122,RowPitch=36,Rows=6;
        ListLayout Tray(int top,int pitch,int rows,int used,int selected){var g=new ListLayout(top,pitch,rows,used,selected);d.ListTray(g);return g;}
        public TerminalView(Dock dock,ITerminal terminal){d=dock;host=terminal;}
        public void Go(int tab){Tab=tab;Page=0;Selected=0;Search="";host.ClearNote();}
        internal static string Short(int n){
            return n>=1000000?(n/1000000f).ToString("0.#")+"M":n>=10000?(n/1000f).ToString("0.#")+"k":n.ToString();
        }
        internal static string Speed(double n){return n<=0?"-":n<100?n.ToString("0.#"):Short((int)Math.Min(1000000000,Math.Round(n)));}
        int Count(){int n;return int.TryParse(Amount,out n)?Mathf.Clamp(n,0,99999):0;}
        Action Do(Action action){return host.Command(action);}
        bool Match(string name,int id){
            return Search=="" || name.IndexOf(Search,StringComparison.OrdinalIgnoreCase)>=0 || id.ToString()==Search;
        }
        public void Paint(){
            d.Title("AE 数字网络",host.Close);
            string place=host.Place;
            if(place!=null)d.ActionAt(146,20,150,22,place+"  ›",Do(host.ChoosePlace));
            d.Label(place==null?212:304,20,place==null?216:128,22,host.Machines,Dock.Muted,14);
            d.ActionAt(436,20,50,22,host.Paused?"恢复":"暂停",Do(host.TogglePause),host.Paused);
            if(host.Fault!=""){d.Label(24,64,500,65,host.Fault,Dock.Orange);return;}
            for(int i=0;i<Tabs.Length;i++){
                int t=i,x=23+i*104;
                d.ActionAt(x,48,102,31,Tabs[t],Do(delegate{Go(t);}),Tab==t,false,true);
            }
            if(Tab==0)StockPage();else if(Tab==1)ProductPage();else if(Tab==2)LoadPage();else DevicePage();
            float ratio=Mathf.Clamp01(host.Used/(float)Math.Max(1,host.Limit));
            bool tight=host.Limit-host.Used<64;
            d.Label(23,429,190,22,"容量  "+host.Used.ToString("N0")+" / "+host.Limit.ToString("N0"),tight?Dock.Gold:Dock.Ice,13);
            d.Art(24,453,177,3,null,new Color(.18f,.27f,.32f,.95f));
            if(ratio>0)d.Art(24,453,Math.Max(1,Mathf.RoundToInt(177*ratio)),3,null,tight?Dock.Gold:Dock.Active);
            d.Label(214,431,312,27,host.Message,host.MessageTone==0?Dock.Active:host.MessageTone==1?Dock.Ice:Dock.Gold,14,TextAnchor.MiddleRight);
        }
        void Pager(int total,int size){
            int n=Math.Max(1,(total+size-1)/size);Page=Mathf.Clamp(Page,0,n-1);
            d.ActionAt(416,89,27,26,"‹",Page>0?Do(delegate{Page--;}):null);
            d.Label(443,89,57,26,(Page+1)+" / "+n,Dock.Muted,14,TextAnchor.MiddleCenter);
            d.ActionAt(500,89,27,26,"›",Page+1<n?Do(delegate{Page++;}):null);
        }
        void SearchBox(int width){
            d.Label(24,88,36,28,"搜索",Dock.Muted,14);
            d.Field(61,89,width,26,Search,false,delegate(string s){Search=s;Page=0;});
        }
        // Label, minus, value, plus. Clicking the value restores the default.
        void Stepper(int x,int y,string label,int labelWidth,string value,Action down,Action reset,Action up,bool on){
            d.Label(x,y,labelWidth,26,label,Dock.Muted,14);
            x+=labelWidth;
            d.ActionAt(x,y,26,26,"−",down==null?null:Do(down));
            d.ActionAt(x+28,y,76,26,value,reset==null?null:Do(reset),on);
            d.ActionAt(x+106,y,26,26,"+",up==null?null:Do(up));
        }
        static string CapText(int cap,bool custom){return cap==0?"停产":cap.ToString("N0")+(custom?"":" 默认");}

        void StockPage(){
            var guide=host.Guide();
            if(guide!=null){GuidePage(guide);return;}
            SearchBox(118);
            d.ActionAt(187,89,88,26,ByCount?"按数量":"按种类",Do(delegate{ByCount=!ByCount;Page=0;}));
            d.ActionAt(281,89,118,26,"一键存入",Do(host.StoreAll),true);
            var list=new List<StockRow>();
            foreach(var r in host.Stock())if(Match(r.Name,r.Item))list.Add(r);
            if(ByCount)list.Sort(delegate(StockRow a,StockRow b){int order=b.Stock.CompareTo(a.Stock);return order!=0?order:a.Item.CompareTo(b.Item);});
            else list.Sort(delegate(StockRow a,StockRow b){return a.Item.CompareTo(b.Item);});
            var grid=SlotLayout.Stock;Pager(list.Count,grid.Count);
            int at=list.FindIndex(delegate(StockRow r){return r.Item==Selected;});
            int first=Page*grid.Count;
            d.InventoryTray(at>=first && at<first+grid.Count?at-first:-1);
            bool holding=host.Hand!="";
            // Empty cells accept the item in the player's hand, like a native grid.
            if(holding)d.ActionAt(grid.Left,grid.Top,grid.Width,grid.Height,"",Do(host.StoreHand),false,true);
            for(int i=0;i<grid.Count && first+i<list.Count;i++){
                var r=list[first+i];int x=grid.X(i),y=grid.Y(i);
                d.ActionAt(x,y,grid.Tile,grid.Tile,"",Do(delegate{
                    if(host.Hand!=""){host.StoreHand();return;}
                    Selected=r.Item;host.ClearNote();host.QuickTake(r.Item);
                }),r.Item==Selected,true);
                d.Icon(x+3,y+1,40,r.Item);
                d.Label(x+1,y+29,43,17,Short(r.Stock),r.Stock==0?Dock.Gold:Dock.Ice,12,TextAnchor.MiddleRight);
            }
            if(holding){
                d.Label(24,344,502,30,"点击格子存入手中的  "+host.Hand,Dock.Active,16,TextAnchor.MiddleCenter);
                return;
            }
            if(list.Count==0){
                d.Label(24,344,502,34,Search!=""?"没有匹配的物品，请换一个名称。":"网络里还没有物品。点“一键存入”，或拿起背包物品放进格子。",Dock.Muted,15,TextAnchor.MiddleCenter);
                if(Search!="")d.ActionAt(206,384,138,28,"清空搜索",Do(delegate{Search="";Page=0;}));
                return;
            }
            if(at<0){
                d.Label(24,336,502,26,"单击  查看与设置上限",Dock.Muted,14,TextAnchor.MiddleCenter);
                d.Label(24,362,502,26,"Shift + 单击  取一组          Ctrl + 单击  取到装满",Dock.Muted,14,TextAnchor.MiddleCenter);
                d.Label(24,388,502,26,"拿起背包物品，再点格子即可存入",Dock.Muted,14,TextAnchor.MiddleCenter);
                return;
            }
            var c=list[at];int id=c.Item,n=Count(),stack=host.StackOf(id);
            d.Icon(24,333,28,id);
            d.Label(58,332,182,30,c.Name,Color.white,16);
            d.Label(240,333,144,28,"库存  "+c.Stock.ToString("N0"),Dock.Active,14,TextAnchor.MiddleRight);
            d.Label(390,333,136,28,"背包  "+c.Bag.ToString("N0"),Dock.Ice,14,TextAnchor.MiddleRight);
            d.Field(24,364,66,26,Amount,true,delegate(string s){Amount=s;});
            d.ActionAt(94,364,58,26,"取出",n>0&&c.Stock>0?Do(delegate{host.Take(id,n);}):null,true);
            d.ActionAt(156,364,74,26,"一组 "+stack,c.Stock>0?Do(delegate{host.Take(id,stack);}):null);
            d.ActionAt(234,364,58,26,"装满",c.Stock>0?Do(delegate{host.Take(id,int.MaxValue);}):null);
            if(c.Fuel>0)d.ActionAt(297,364,88,26,c.Fuel==1?"发电  关":c.Fuel==2?"发电  余量":"发电  常烧",Do(delegate{host.StepFuel(id);}),c.Fuel>1);
            d.ActionAt(390,364,136,26,"存入背包中的",c.Bag>0?Do(delegate{host.Store(id);}):null);
            Stepper(24,395,"库存上限",68,CapText(c.Cap,c.Custom),delegate{host.StepCap(id,-1);},c.Custom?(Action)delegate{host.ResetCap(id);}:null,delegate{host.StepCap(id,1);},c.Custom);
            if(host.CanCarry)Stepper(290,395,"背包常备",68,c.Carry==0?"关":c.Carry.ToString("N0"),c.Carry>0?(Action)delegate{host.StepCarry(id,-1);}:null,null,delegate{host.StepCarry(id,1);},c.Carry>0);
            else d.Label(290,395,236,26,"背包常备需研究“物资调配”",Dock.Muted,13,TextAnchor.MiddleRight);
        }
        void GuidePage(List<GuideRow> guide){
            d.Label(24,88,502,28,"按顺序完成下面几步，网络就能运转。",Dock.Ice,15);
            bool current=true;
            var tray=Tray(122,58,guide.Count,guide.Count,guide.FindIndex(delegate(GuideRow r){return !r.Done;}));
            for(int i=0;i<guide.Count;i++){
                var g=guide[i];int y=tray.Y(i)+3;bool next=!g.Done && current;if(next)current=false;
                d.Label(ListLayout.SlotX,tray.SlotY(i),tray.Slot,tray.Slot,g.Done?"✓":(i+1).ToString(),g.Done?Dock.Active:next?Color.white:Dock.Muted,18,TextAnchor.MiddleCenter);
                d.Label(80,y+4,300,24,g.Title,g.Done?Dock.Active:Dock.Ice,15);
                d.Label(80,y+26,330,22,g.Detail,Dock.Muted,13);
                if(g.Button!=null && g.Command!=null)d.ActionAt(414,y+12,104,28,g.Button,Do(g.Command),next);
            }
        }
        void ProductPage(){
            SearchBox(100);
            Stepper(178,89,"默认上限",66,host.DefaultCap.ToString("N0"),delegate{host.StepDefault(-1);},null,delegate{host.StepDefault(1);},false);
            var list=new List<ProductRow>();
            foreach(var r in host.Products())if(Match(r.Name,r.Item))list.Add(r);
            Pager(list.Count,Rows);
            if(list.Count==0){
                d.Label(24,176,502,34,Search!=""?"没有匹配的产物。":"还没有机器在生产。",Dock.Ice,16,TextAnchor.MiddleCenter);
                if(Search=="")d.Label(24,212,502,56,"把机器放在控制器范围内，设好配方，不接分拣器，就会自动出现在这里。",Dock.Muted,14,TextAnchor.MiddleCenter);
                return;
            }
            ProductRow chosen=null;int first=Page*Rows,mark=list.FindIndex(delegate(ProductRow r){return r.Item==Selected;})-first;
            Tray(RowTop,RowPitch,Rows,list.Count-first,mark);
            for(int i=first;i<list.Count && i<first+Rows;i++){
                var r=list[i];int y=RowTop+i%Rows*RowPitch;
                if(r.Item==Selected)chosen=r;
                d.ActionAt(25,y,500,RowPitch,"",Do(delegate{Selected=r.Item;host.ClearNote();}),r.Item==Selected,true);
                d.Icon(31,y+5,26,r.Item);
                d.Label(66,y+2,122,31,r.Name,Dock.Ice,14);
                d.Label(172,y+2,116,25,Short(r.Stock)+" / "+(r.Goal==0?"停产":Short(r.Goal)),r.Stock>=r.Goal?Dock.Active:Dock.Ice,13,TextAnchor.MiddleRight);
                d.Art(192,y+28,96,2,null,new Color(.18f,.27f,.32f,.95f));
                int bar=Mathf.RoundToInt(96*Mathf.Clamp01(r.Stock/(float)Math.Max(1,r.Goal)));
                if(bar>0)d.Art(192,y+28,bar,2,null,Dock.Active);
                d.Label(294,y+2,62,31,r.Working+"/"+r.Machines+" 台",Dock.Muted,13,TextAnchor.MiddleRight);
                d.Label(358,y+2,62,31,r.Rate>0?Short(r.Rate)+"/分":"",Dock.Muted,13,TextAnchor.MiddleRight);
                d.Label(420,y+2,98,31,r.State,r.Good?Dock.Active:Dock.Gold,13,TextAnchor.MiddleRight);
            }
            if(chosen==null){
                d.Label(24,358,502,30,"单击一行，设置它的库存上限或临时加做。",Dock.Muted,14,TextAnchor.MiddleCenter);return;
            }
            int id=chosen.Item,n=Count();
            d.Icon(24,346,28,id);d.Label(58,345,136,30,chosen.Name,Color.white,16);
            if(chosen.Shared || chosen.Vent)d.ActionAt(198,347,84,26,chosen.Vent?"排空  开":"排空  关",Do(delegate{host.ToggleVent(id);}),chosen.Vent);
            Stepper(290,347,"库存上限",68,CapText(chosen.Cap,chosen.Custom),delegate{host.StepCap(id,-1);},chosen.Custom?(Action)delegate{host.ResetCap(id);}:null,delegate{host.StepCap(id,1);},chosen.Custom);
            d.Label(24,386,66,26,"临时加做",Dock.Muted,14);
            d.Field(92,386,66,26,Amount,true,delegate(string s){Amount=s;});
            d.ActionAt(162,386,74,26,"加做",n>0?Do(delegate{host.AddOrder(id,n);}):null,true);
            if(chosen.CanSpray)d.ActionAt(242,386,84,26,chosen.Spray?"喷涂  开":"喷涂  关",Do(delegate{host.ToggleSpray(id);}),chosen.Spray);
            int left=chosen.CanSpray?332:242;
            if(chosen.Ordered>0){
                d.Label(left,386,432-left,26,"还差  "+chosen.Ordered.ToString("N0")+"  件",Dock.Active,14,TextAnchor.MiddleRight);
                d.ActionAt(442,386,84,26,"取消加做",Do(delegate{host.CancelOrder(id);}));
            }else d.Label(left,386,526-left,26,chosen.CanSpray?"中间产物也会优先生产":"会连同所需的中间产物一起优先生产",Dock.Muted,13,TextAnchor.MiddleRight);
        }
        void LoadPage(){
            SearchBox(118);
            d.Label(190,88,222,28,"缺口大的排在最前",Dock.Muted,13);
            var list=new List<LoadRow>();
            foreach(var r in host.Loads(Selected))if(Match(r.Name,r.Item))list.Add(r);
            // Rows keep their places while an item window is open, so it does not lose its item.
            if(d.Tipped())list.Sort(delegate(LoadRow a,LoadRow b){int x=order.IndexOf(a.Item),y=order.IndexOf(b.Item);return x<0 && y<0?a.Item.CompareTo(b.Item):x<0?1:y<0?-1:x.CompareTo(y);});
            order.Clear();foreach(var r in list)order.Add(r.Item);
            Pager(list.Count,Rows);
            if(list.Count==0){
                d.Label(24,176,502,34,Search!=""?"没有匹配的物品。":"网络里还没有运转的机器。",Dock.Ice,16,TextAnchor.MiddleCenter);
                return;
            }
            d.Label(172,117,72,20,"最大产量",Dock.Muted,13,TextAnchor.MiddleRight);
            d.Label(250,117,72,20,"最大消耗",Dock.Muted,13,TextAnchor.MiddleRight);
            d.Label(328,117,66,20,"实际产量",Dock.Muted,13,TextAnchor.MiddleRight);
            d.Label(396,117,122,20,"每分钟",Dock.Muted,13,TextAnchor.MiddleRight);
            LoadRow chosen=null;int first=Page*Rows,mark=list.FindIndex(delegate(LoadRow r){return r.Item==Selected;})-first;
            var tray=Tray(142,RowPitch,Rows,list.Count-first,mark);
            for(int i=first;i<list.Count && i<first+Rows;i++){
                var r=list[i];int y=tray.Y(i-first);
                if(r.Item==Selected)chosen=r;
                d.ActionAt(25,y,500,RowPitch,"",Do(delegate{Selected=r.Item;host.ClearNote();}),r.Item==Selected,true);
                d.ItemAt(31,y+5,26,r.Item,Do(delegate{Selected=r.Item;host.ClearNote();}));
                d.Label(66,y+2,116,31,r.Name,Dock.Ice,14);
                d.Label(180,y+2,64,31,(r.MakeSeen?"≈":"")+Speed(r.Make),r.Good?Dock.Ice:Dock.Gold,14,TextAnchor.MiddleRight);
                d.Label(250,y+2,72,31,(r.UseSeen?"≈":"")+Speed(r.Use),Dock.Ice,14,TextAnchor.MiddleRight);
                d.Label(328,y+2,66,31,r.Rate>0?Short(r.Rate):"-",Dock.Muted,13,TextAnchor.MiddleRight);
                d.Label(396,y+2,122,31,r.State,r.Good?Dock.Active:Dock.Gold,13,TextAnchor.MiddleRight);
            }
            if(chosen==null)d.Label(24,370,502,24,"单击一行，查看它被谁消耗。",Dock.Muted,14,TextAnchor.MiddleCenter);
            else d.Label(24,370,502,24,chosen.Detail,Dock.Ice,13,TextAnchor.MiddleCenter);
            d.Label(24,395,502,24,"按接入的机器满速、满电计算，含增产剂。≈ 是近一小时实测的最高值。",Dock.Muted,13,TextAnchor.MiddleCenter);
        }
        void DevicePage(){
            var list=host.Devices();const int size=7;Pager(list.Count,size);
            d.Label(24,88,host.Samples?278:384,28,host.DeviceSummary,Dock.Muted,14);
            if(host.Samples)d.ActionAt(306,89,102,26,"领取样机",Do(host.ClaimSamples),true);
            if(list.Count==0)d.Label(24,200,502,40,"当前没有 AE 建筑。",Dock.Muted,15,TextAnchor.MiddleCenter);
            int first=Page*size;var tray=list.Count>0?Tray(124,42,size,list.Count-first,-1):default(ListLayout);
            for(int i=first;i<list.Count && i<first+size;i++){
                var r=list[i];int y=tray.Y(i-first)+4;
                d.Icon(31,y+1,32,r.Icon);
                d.Label(74,y,128,34,r.Name,Dock.Ice,14);
                d.Label(204,y,98,34,r.Place,Dock.Muted,13);
                d.Label(304,y,140,34,r.State,r.Good?Dock.Active:Dock.Gold,13,TextAnchor.MiddleRight);
                if(r.Button!=null)d.ActionAt(452,y+3,66,28,r.Button,r.Command==null?null:Do(r.Command));
            }
        }
    }
}
