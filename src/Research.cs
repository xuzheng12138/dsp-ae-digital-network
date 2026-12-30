using System;
using System.Collections.Generic;

namespace AE {
    // The stable numeric IDs are stored by the game's normal technology history.
    public sealed class Topic {
        public readonly int Id, Parent, Column, Row, Colors, Price, IconItem;
        public readonly string Title, English, Detail, EnglishDetail;
        public string Key { get {return "AE_Tech_"+Id;} }
        public long Hash {get{return 360L*Price;}}
        public Topic(int id,int parent,int column,int row,int colors,int price,int icon,string title,string english,string detail,string enDetail) {
            Id=id;Parent=parent;Column=column;Row=row;Colors=colors;Price=price;IconItem=icon;
            Title=title;English=english;Detail=detail;EnglishDetail=enDetail;
        }
    }
    public static class Research {
        public const int Start=1760, Mine=1761, Pattern=1762, Restock=1763, Labs=1764, Remote=1765;
        public const int Disk2=1766, Disk3=1767, Disk4=1768, Core2=1769, Core3=1770, Core4=1771;
        public static readonly Topic[] All={
            new Topic(Start,-1,0,1,1,20,2202,"数字网络","Digital Network",
                "解锁控制器 I 和 4K 盘柜。控制器供电后，盘柜即可存放物品，打开背包就能存取。",
                "Unlock Controller I and the 4K drive. Power the controller, then store and withdraw items beside your inventory."),
            new Topic(Mine,Start,1,0,1,35,2301,"自动采集","Automatic Extraction",
                "控制器范围内没有接传送带的矿机、抽水站和油井自动入库，达到库存上限后停止。",
                "Miners, pumps and oil extractors in range without a belt deliver into the network up to the stock limit."),
            new Topic(Pattern,Start,1,1,1,50,2303,"自动加工","Automatic Production",
                "范围内没有接分拣器的生产设备和研究站按当前配方持续生产，包括矩阵，直到产物达到库存上限。解锁网络接入点。",
                "Machines and labs in range without sorters keep running their current recipe, matrices included, up to the stock limit. Unlocks the Access Node."),
            new Topic(Restock,Mine,2,0,1,60,2101,"物资调配","Supply Routing",
                "解锁物资交换端口和背包常备，并可接入物流运输站：需求栏位入库，供应栏位由网络补货。",
                "Unlock the Transfer Port and backpack minimums. Linked logistics stations deliver demands and receive supplies."),
            new Topic(Labs,Pattern,2,2,2,80,2901,"自动研究","Automatic Research",
                "范围内处于研究模式的研究站自动从网络领取矩阵，支持堆叠。制造矩阵由“自动加工”解锁。",
                "Labs in research mode draw matrices from the network, stacks included. Producing matrices belongs to Automatic Production."),
            new Topic(Remote,Restock,3,0,4,180,2104,"星间互联","Interplanetary Link",
                "每颗行星的 AE 原本各自独立。掌握星际物流后，它们会自动合并，共用库存、上限和加做。每颗行星仍需自己的控制器和电力。",
                "Every planet runs its own AE. After interstellar logistics they merge and share stock, limits and orders. Each planet still needs its own powered controller."),
            new Topic(Disk2,Start,1,3,2,60,2102,"32K 存储盘","32K Storage",
                "解锁 32K 盘柜。用 4K 盘柜和硬件制作，每台可容纳 32,768 件。",
                "Unlock the 32K drive, built from a 4K drive and hardware. Each holds 32,768 items."),
            new Topic(Disk3,Disk2,2,3,3,150,1303,"256K 存储盘","256K Storage",
                "解锁 256K 盘柜，每台可容纳 262,144 件。所有在线盘柜合计容量。",
                "Unlock the 256K drive with 262,144 items. Online drives pool their capacity."),
            new Topic(Disk4,Disk3,3,3,5,360,1305,"1M 存储盘","1M Storage",
                "解锁 1M 盘柜，每台可容纳 1,048,576 件。",
                "Unlock the 1M drive with 1,048,576 items."),
            new Topic(Core2,Pattern,2,1,2,90,1203,"网络扩展 II","Network Expansion II",
                "解锁控制器 II：用网络里多余的燃料自动给发电机供能，覆盖半径 80 米。网络接入点的半径提升到 60 米。",
                "Unlock Controller II: feeds generators with spare fuel from the network, within 80 metres. Access Nodes reach 60 metres."),
            new Topic(Core3,Core2,3,1,3,200,1205,"网络扩展 III","Network Expansion III",
                "解锁控制器 III：用网络里的增产剂给原料自动喷涂，覆盖半径 140 米。网络接入点的半径提升到 100 米。",
                "Unlock Controller III: sprays ingredients with proliferator from the network, within 140 metres. Access Nodes reach 100 metres."),
            new Topic(Core4,Core3,4,1,5,400,1209,"网络扩展 IV","Network Expansion IV",
                "解锁控制器 IV：自动为弹射器和发射井装填太阳帆和火箭，覆盖整颗星球，不再需要网络接入点。",
                "Unlock Controller IV: loads ejectors and silos with sails and rockets, anywhere on the planet.")
        };
        public static Topic Get(int id){return All[id-Start];}
        public static int For(Kind kind,int tier,bool remote){
            if(tier<1 || tier>4)throw new ArgumentOutOfRangeException("tier");
            if(kind==Kind.Core)return tier==1?(remote?Remote:Start):Core2+tier-2;
            if(kind==Kind.Drive)return tier==1?Start:Disk2+tier-2;
            if(kind==Kind.Import)return Mine;
            if(kind==Kind.Lab)return Labs;
            return Pattern;
        }
        // Machines that join through coverage. Everything needed to make a matrix must be
        // reachable with cheaper colours, or the network could never produce it.
        public static int Gate(Kind kind){
            return kind==Kind.Station?Restock:kind==Kind.Research?Labs:kind==Kind.Import?Mine:Pattern;
        }
        public static int Collision(IEnumerable<int> inUse) {
            foreach(int id in inUse)if(id>=Start && id<=Core4)return id;
            return 0;
        }
    }
}
