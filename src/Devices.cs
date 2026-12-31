using System;
using System.Collections.Generic;
namespace AE {
    public sealed class Device {
        public readonly int Index,Level,Gate;
        public readonly Kind Kind;
        public readonly string Title,English;
        public int Item {get{return Devices.FirstItem+Index;}}
        public int Model {get{return Devices.FirstModel+Index;}}
        public int Recipe {get{return Devices.FirstRecipe+Index;}}
        public string Key {get{return "AE_Device_"+Item;}}
        public bool IsRack {get{return Kind==Kind.Drive || Kind==Kind.Exchange;}}
        public string Effect {
            get{
                if(Kind==Kind.Core)return new[]{"","自动接入机器","自动供能","自动喷涂","自动发射"}[Level]+"  /  "+(Net.Range[Level]>=Net.Global?"覆盖整颗星球":"半径 "+Net.Range[Level]+" 米");
                if(Kind==Kind.Drive)return Net.Capacity[Level].ToString("N0")+" 件数字容量";
                if(Kind==Kind.Node)return "扩展接入范围  /  半径 "+Net.NodeRange[1]+" 到 "+Net.NodeRange[3]+" 米，随控制器等级提升";
                return "传送带入库  /  按筛选格供货";
            }
        }
        public Device(int idx,Kind kind,int level,int gate,string title,string english){
            Index=idx;Level=level;Gate=gate;Kind=kind;Title=title;English=english;
        }
        public int[] Materials(){
            if(Kind==Kind.Node)return new[]{1301,8,1203,4,1104,8};
            if(Kind==Kind.Exchange)return new[]{1301,4,1202,2,1101,6};
            var price=Costs.For(Kind,Level,false);
            if(Level==1)return price;
            var full=new int[price.Length+2];full[0]=Item-1;full[1]=1;
            Array.Copy(price,0,full,2,price.Length);return full;
        }
    }
    public static class Devices {
        // Saves store these numbers. OrbitalRing owns recipes 401-429, so its edition uses 460-472.
#if RING
        public const int FirstRecipe=460;
#else
        public const int FirstRecipe=410;
#endif
        public const int FirstItem=10940,FirstCard=FirstRecipe+10,FirstModel=724;
        public static readonly Device[] All={
            new Device(0,Kind.Core,1,Research.Start,"控制器 I","Controller I"),
            new Device(1,Kind.Core,2,Research.Core2,"控制器 II","Controller II"),
            new Device(2,Kind.Core,3,Research.Core3,"控制器 III","Controller III"),
            new Device(3,Kind.Core,4,Research.Core4,"控制器 IV","Controller IV"),
            new Device(4,Kind.Drive,1,Research.Start,"4K 盘柜","4K Drive"),
            new Device(5,Kind.Drive,2,Research.Disk2,"32K 盘柜","32K Drive"),
            new Device(6,Kind.Drive,3,Research.Disk3,"256K 盘柜","256K Drive"),
            new Device(7,Kind.Drive,4,Research.Disk4,"1M 盘柜","1M Drive"),
            new Device(8,Kind.Node,1,Research.Pattern,"网络接入点","Access Node"),
            new Device(9,Kind.Exchange,1,Research.Restock,"物资交换端口","Transfer Port")
        };
        // Interface parts from 0.3. Kept registered so old saves load, then recycled.
        public const int ChipBase=10950;
        public static int Chip(Kind kind){return kind==Kind.Import?ChipBase:kind==Kind.Craft?ChipBase+1:kind==Kind.Lab?ChipBase+2:0;}
        public static readonly Kind[] Sockets={Kind.Import,Kind.Craft,Kind.Lab};
        public static readonly string[] Cards={"采集接口","加工接口","矩阵接口"};
        public static bool IsUnit(int id){return id>=FirstItem && id<FirstItem+All.Length;}
        public static Device ByItem(int id){return IsUnit(id)?All[id-FirstItem]:null;}
        public static bool Allow(bool sandbox,bool known){return sandbox||known;}
        public static int NextSlot(HashSet<int> occupied,int preferred){
            foreach(int page in new[]{preferred,2,1,4,5,3,6,7}){
                if(page<1 || page>12)continue;
                for(int slot=12;slot>=1;slot--){
                    int key=page*100+slot;
                    if(!occupied.Contains(key))return key;
                }
            }
            return 0;
        }
    }
}
