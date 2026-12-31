using System;
using System.IO;
using System.Reflection;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using UnityEngine;
using UnityEngine.UI;
using Color=UnityEngine.Color;
using Font=System.Drawing.Font;
using FontStyle=System.Drawing.FontStyle;
using Graphics=System.Drawing.Graphics;
using D=System.Drawing.Color;
namespace AE {
    class Runner {
        public static void Main(string[] args){
            AppDomain.CurrentDomain.AssemblyResolve+=delegate(object s,ResolveEventArgs e){
                string path=Path.Combine(args[0],new AssemblyName(e.Name).Name+".dll");
                return File.Exists(path)?Assembly.LoadFrom(path):null;
            };
            try{Assembly.GetExecutingAssembly().GetType("AE.Sheet").GetMethod("Preview").Invoke(null,null);}
            catch(Exception ex){Console.Error.WriteLine(ex);Environment.ExitCode=1;}
        }
    }
    static class Mathf{
        public static int Clamp(int i,int a,int b){return Math.Min(b,Math.Max(a,i));}
        public static float Clamp01(float t){return Math.Min(1,Math.Max(0,t));}
        public static int RoundToInt(float v){return (int)Math.Round(v);}
    }
    class Dock {
        public Graphics g;
        public static readonly Color Ice=new Color(.83f,.94f,1),Muted=new Color(.61f,.76f,.83f),Active=new Color(.40f,.94f,1f),Gold=new Color(1,.77f,.4f),Orange=new Color(1,.58f,.36f);
        public byte[] icons=File.ReadAllBytes("build/Icons.bin");
        public static D Tone(Color c){return D.FromArgb((int)(255*c.a),(int)(255*c.r),(int)(255*c.g),(int)(255*c.b));}
        // Only the layout is previewed. The game shows its own panel pictures here.
        static readonly Color panel=new Color(.05f,.13f,.17f,.96f),well=new Color(.03f,.07f,.09f,.9f),slot=new Color(.16f,.25f,.29f,1),mark=new Color(.4f,.85f,1,.5f);
        public void Panel(int w,int h){Art(0,0,w,h,null,panel);}
        public void Title(string text,Action close){Label(plain?18:36,plain?10:6,150,plain?25:36,text,Ice,plain?16:18);if(close!=null)Label(plain?FuelGrid.Width-40:494,plain?12:1,plain?21:40,plain?21:30,"×",Muted,18,TextAnchor.MiddleCenter);}
        public bool plain;
        public void Cells(int fuels,int selected){
            Art(FuelGrid.WellX,FuelGrid.WellY,FuelGrid.WellWidth,FuelGrid.WellHeight(fuels),null,well);
            for(int i=0;i<=fuels;i++)Art(FuelGrid.X(i),FuelGrid.Y(i),FuelGrid.Tile,FuelGrid.Tile,null,i==selected?mark:slot);
        }
        public void InventoryTray(int s){
            var t=SlotLayout.Stock;Art(t.Left-4,t.Top-4,t.Width+8,t.Height+8,null,well);
            for(int i=0;i<t.Count;i++)Art(t.X(i),t.Y(i),t.Tile,t.Tile,null,i==s?mark:slot);
        }
        public void ListTray(ListLayout t){
            Art(ListLayout.Left,t.Top-4,ListLayout.Width,t.Height,null,well);
            for(int i=0;i<t.Used;i++)Art(ListLayout.SlotX,t.SlotY(i),t.Slot,t.Slot,null,slot);
        }
        public void Label(int x,int y,int w,int h,string text,Color c,int size=15,TextAnchor align=TextAnchor.MiddleLeft){
            using(var f=new Font("Microsoft YaHei UI",size,size>=16?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel))
            using(var b=new SolidBrush(Tone(c)))using(var fmt=new StringFormat()){
                fmt.Alignment=align==TextAnchor.MiddleLeft?StringAlignment.Near:align==TextAnchor.MiddleRight?StringAlignment.Far:StringAlignment.Center;
                fmt.LineAlignment=StringAlignment.Center;
                g.DrawString(text,f,b,new RectangleF(x,y,w,h),fmt);
            }
        }
        public void Art(int x,int y,int w,int h,object art,Color color){using(var b=new SolidBrush(Tone(color)))g.FillRectangle(b,x,y,w,h);}
        public void Field(int x,int y,int w,int h,string value,bool num,Action<string> cb){
            Art(x,y,w,h,null,new Color(.12f,.205f,.245f,.94f));Label(x+6,y,w-12,h,value,Ice);
        }
        public void ActionAt(int x,int y,int w,int h,string text,Action cmd,bool on=false,bool cell=false,bool tab=false){
            if(cell){if(on && w>100)Art(x,y,w,h,null,new Color(.65f,.91f,1,.32f));return;}
            if(tab){Label(x,y,w,h-4,text,on?Ice:Muted,16,TextAnchor.MiddleCenter);if(on)Art(x,y+h-3,w,2,null,Ice);return;}
            Art(x,y,w,h,null,on?new Color(.27f,.61f,.72f,.9f):new Color(.36f,.5f,.55f,.55f));
            Label(x+2,y,w-4,h,text,cmd==null?Muted:Ice,h<=24?12:13,TextAnchor.MiddleCenter);
        }
        public bool Tipped(){return false;}
        public void ItemAt(int x,int y,int size,int id,Action cmd){Icon(x,y,size,id);}
        public void Icon(int x,int y,int size,int id){
            if(id==1001){
                using(var state=new GraphicsStateScope(g)){
                    g.TranslateTransform(x,y);g.ScaleTransform(size/44f,size/44f);
                    foreach(int[] blob in new[]{new[]{4,17,14},new[]{18,7,15},new[]{23,23,13}}){
                        int a=blob[0],b=blob[1],r=blob[2];
                        using(var br=new LinearGradientBrush(new Rectangle(a,b,r,r),D.FromArgb(193,233,248),D.FromArgb(43,89,127),65f))
                            g.FillPolygon(br,new[]{new Point(a,b+r/3),new Point(a+r/3,b),new Point(a+r,b+r/4),new Point(a+r*4/5,b+r),new Point(a+r/8,b+r*4/5)});
                    }
                }return;
            }
            if(id<10940){
                // Neutral stand-ins. Real icons come from the game.
                int hue=id*47%6;D[] tint={D.FromArgb(214,150,92),D.FromArgb(150,190,214),D.FromArgb(120,206,150),D.FromArgb(214,120,130),D.FromArgb(180,150,224),D.FromArgb(224,206,120)};
                using(var br=new LinearGradientBrush(new Rectangle(x,y,size,size),tint[hue],D.FromArgb(46,66,84),65f))
                    g.FillPolygon(br,new[]{new Point(x+size/2,y+size/8),new Point(x+size*7/8,y+size/3),new Point(x+size*7/8,y+size*2/3),new Point(x+size/2,y+size*7/8),new Point(x+size/8,y+size*2/3),new Point(x+size/8,y+size/3)});
                return;
            }
            using(var m=new Bitmap(80,80)){
                for(int k=0;k<6400;k++){int n=(id-10940)*25600+k*4;m.SetPixel(k%80,79-k/80,D.FromArgb(icons[n+3],icons[n],icons[n+1],icons[n+2]));}
                g.DrawImage(m,x,y,size,size);
            }
        }
    }
    sealed class GraphicsStateScope:IDisposable {
        Graphics g; GraphicsState s;
        public GraphicsStateScope(Graphics gr){g=gr;s=g.Save();}
        public void Dispose(){g.Restore(s);}
    }
    // Same view code as the game, fed with fixed example data.
    class Sample:ITerminal {
        public string Fault{get{return "";}} public string Message{get;set;} public int MessageTone{get;set;}
        public string Machines{get;set;} public bool Paused{get{return false;}}
        public int Used{get;set;} public int Limit{get;set;} public int DefaultCap{get{return 400;}}
        public bool CanCarry{get{return true;}} public string Hand{get;set;}
        public string DeviceSummary{get{return "接入点 2   ·   保留分拣器的机器 12 台";}} public bool Samples{get{return false;}}
        public bool Setup;
        public string Place{get;set;} public void ChoosePlace(){}
        public Action Command(Action a){return a;}
        public void ClearNote(){} public void TogglePause(){} public void Close(){} public void StoreAll(){} public void StoreHand(){}
        public void Store(int i){} public void Take(int i,int n){} public void QuickTake(int i){} public int StackOf(int i){return 100;}
        public void StepCap(int i,int d){} public void ResetCap(int i){} public void ToggleVent(int i){} public void ToggleSpray(int i){} public void StepFuel(int i){} public void StepCarry(int i,int d){} public void StepDefault(int d){}
        public void AddOrder(int i,int n){} public void CancelOrder(int i){} public void ClaimSamples(){}
        static readonly string[] names={"铁矿","铜矿","铁块","铜块","磁铁","齿轮","磁线圈","电路板","电动机","玻璃","钢材","高纯硅块","传送带","电磁矩阵"};
        static readonly int[] ids={1001,1002,1101,1104,1102,1201,1202,1301,1203,1110,1103,1105,2001,6001};
        public List<StockRow> Stock(){
            var l=new List<StockRow>();
            for(int i=0;i<ids.Length;i++)l.Add(new StockRow{Item=ids[i],Name=names[i],Stock=i==6?1862:i==0?12400:400-i*23,Bag=ids[i]==1202?57:0,
                Cap=ids[i]==1202?2000:400,Custom=ids[i]==1202,Carry=ids[i]==1202?200:0,Fuel=ids[i]==1202?2:0});
            return l;
        }
        public List<ProductRow> Products(){
            return new List<ProductRow>{
                new ProductRow{Item=1001,Name="铁矿",Stock=400,Goal=400,Cap=400,Machines=4,Working=0,Rate=126,State="已达上限",Good=true},
                new ProductRow{Item=1101,Name="铁块",Stock=312,Goal=400,Cap=400,Machines=6,Working=6,Rate=348,State="生产中",Good=true},
                new ProductRow{Item=1201,Name="齿轮",Stock=180,Goal=230,Cap=100,Custom=true,Machines=2,Working=2,Rate=90,State="加做中",Good=true,Ordered=50},
                new ProductRow{Item=1301,Name="电路板",Stock=36,Goal=400,Cap=400,Machines=3,Working=0,Rate=0,State="缺 铜块"},
                new ProductRow{Item=1120,Name="氢",Stock=640,Goal=400,Cap=400,Machines=2,Working=2,State="排空 96/分",Good=true,Shared=true,Vent=true,CanSpray=true,Spray=true},
                new ProductRow{Item=1203,Name="电磁涡轮驱动装置",Stock=0,Goal=0,Cap=0,Custom=true,Machines=1,State="已停产",Good=true}};
        }
        public List<LoadRow> Loads(int selected){
            return new List<LoadRow>{
                new LoadRow{Item=1104,Name="铜块",Make=240,Use=390,Rate=236,State="缺 150  加 3 台",Detail="消耗去向  磁线圈 180   ·   电路板 120   ·   电动机 90"},
                new LoadRow{Item=1203,Name="电磁涡轮驱动装置",Use=7.5,State="没有机器生产"},
                new LoadRow{Item=1102,Name="磁铁",Make=11200,Use=20900,Rate=11100,State="缺 9.7k  加 8 台"},
                new LoadRow{Item=1101,Name="铁块",Make=360,Use=345,Rate=348,State="富余 15",Good=true},
                new LoadRow{Item=1120,Name="氢",Make=96,MakeSeen=true,Use=120,Rate=90,State="另有外部供货",Good=true},
                new LoadRow{Item=6001,Name="电磁矩阵",Make=45,Rate=40,State="无消耗",Good=true}};
        }
        public List<DeviceRow> Devices(){
            Action go=delegate{};
            return new List<DeviceRow>{
                new DeviceRow{Icon=2303,Name="制造台 Mk.I",Place="起始行星",State="未设配方",Button="查看",Command=go},
                new DeviceRow{Icon=2302,Name="电弧熔炉",Place="起始行星",State="已断开",Button="接入",Command=go},
                new DeviceRow{Icon=2301,Name="采矿机",Place="起始行星",State="已接传送带",Button="查看",Command=go},
                new DeviceRow{Icon=10941,Name="控制器 II",Place="起始行星",State="在线",Good=true,Button="查看",Command=go},
                new DeviceRow{Icon=10948,Name="网络接入点",Place="起始行星",State="在线",Good=true,Button="查看",Command=go},
                new DeviceRow{Icon=10944,Name="4K 盘柜",Place="起始行星",State="在线",Good=true,Button="查看",Command=go},
                new DeviceRow{Icon=10949,Name="物资交换端口",Place="起始行星",State="搬运中",Good=true,Button="查看",Command=go}};
        }
        public List<GuideRow> Guide(){
            if(!Setup)return null;Action go=delegate{};
            return new List<GuideRow>{
                new GuideRow{Done=true,Title="研究“数字网络”",Detail="解锁控制器 I 和 4K 盘柜"},
                new GuideRow{Title="放置控制器并通电",Detail="已放置，电网未供电",Button="查看设备",Command=go},
                new GuideRow{Title="放置盘柜",Detail="提供存储空间，放在同一行星任意位置",Button="放置",Command=go},
                new GuideRow{Title="存入物资",Detail="网络上线后，这里会变成库存页"},
                new GuideRow{Title="让机器自动工作",Detail="研究“自动采集”“自动加工”，在范围内放置机器"}};
        }
    }
    class Sheet {
        public static void Preview(){
            string[] titles={"01    First steps","02    Stock and per-item settings","03    Continuous production","04    Capacity against demand","05    Devices that need attention first"};
            using(var image=new Bitmap(1180,1668))using(var g=Graphics.FromImage(image)){
                g.Clear(D.FromArgb(25,43,53));g.SmoothingMode=SmoothingMode.AntiAlias;g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
                for(int i=0;i<5;i++){
                    var d=new Dock{g=g};
                    var s=new Sample{Setup=i==0,Hand="",Place=i==1?"天鹅座 θ - 3号星":null,Used=i==0?0:16384,Limit=i==0?0:36864,
                        Machines=i==0?"控制器未上线":"接入机器  18 台",Message=i==0?"控制器未上线":i==2?"14 台机器生产中":i==1?"已取出  磁线圈 ×100":"库存已满足",MessageTone=i==0?2:i==1?1:0};
                    var v=new TerminalView(d,s){Tab=i<2?0:i-1};
                    v.Selected=i==1?1202:i==2?1120:i==3?1104:0;
                    g.ResetTransform();g.TranslateTransform(25+580*(i%2),59+538*(i/2));
                    d.Label(5,-52,535,44,titles[i],Dock.Ice,18);
                    d.Panel(TerminalSize.Width,TerminalSize.Height);
                    v.Paint();
                }
                g.ResetTransform();g.TranslateTransform(610,1190);
                var menu=new Dock{g=g};menu.Label(0,-83,535,44,"06    Generator title rows and fuel picker",Dock.Ice,18);
                Func<Action,Action> same=delegate(Action a){return a;};int row=0;
                foreach(var sample in new[]{new object[]{336,"已接入"},new object[]{198,"已接入"},new object[]{140,"已接入"}}){
                    int wide=(int)sample[0];g.ResetTransform();g.TranslateTransform(610+row*0,1150+row*34);row++;
                    menu.Art(0,-6,wide+12,34,null,new Color(.06f,.13f,.17f,1));g.TranslateTransform(6,0);
                    var bar=new List<ItemAction>{new ItemAction{Text="只烧 精炼油",Width=92,Active=true},new ItemAction{Text="断开",Width=46},new ItemAction{Text="库存",Width=45}};
                    for(int i=0;i<bar.Count;i++){var one=bar[i];one.Handler=delegate{};bar[i]=one;}
                    HeaderBar.Paint(menu,wide,bar,(string)sample[1],true,10940,0,same,delegate{});
                }
                g.ResetTransform();g.TranslateTransform(610,1270);
                var fuels=new List<FuelRow>();int[] burn={1006,1007,1030,1031,1109,1114,1120};string[] called={"煤矿","原油","木材","植物燃料","高能石墨","精炼油","氢"};
                for(int i=0;i<burn.Length;i++)fuels.Add(new FuelRow{Item=burn[i],Name=called[i],Stock=i==4?0:120+i*i*340});
                menu.plain=true;menu.Panel(FuelGrid.Width,FuelGrid.Height(fuels.Count));
                FuelMenu.Paint(menu,fuels,1114,"有多少烧多少",12,true,delegate{},delegate{},delegate{},same);
                g.ResetTransform();
                new Dock{g=g}.Label(28,1634,1120,29,"AE 0.12.1    /    Terminal preview with example data. Fonts and icons differ in the game.",Dock.Muted,13);
                image.Save("build/AE-Terminal.png",ImageFormat.Png);
            }
        }
    }
}
