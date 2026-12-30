using System;
using System.IO;
using System.Collections.Generic;

namespace AE {
    // No Unity references. The ledger and batch planner can run in a headless test.
    // Where goods for a manual action come from.
    public interface IStock {
        int Get(int id);
        int Take(int id,int amount,out int points);
        void Return(int id,int amount,int points);
        // The loan of this item is over, whatever is still out has been used.
        void Close(int id);
    }
    // Several vaults used as one, nearest first. Goods that come back go to the vault
    // they were borrowed from, so handling never moves stock between planets.
    public sealed class Shelves : IStock {
        readonly List<Vault> vaults;
        readonly Dictionary<int,int>[] debt;
        public Shelves(List<Vault> list){vaults=list;debt=new Dictionary<int,int>[list.Count];for(int i=0;i<debt.Length;i++)debt[i]=new Dictionary<int,int>();}
        public bool Same(List<Vault> list){
            if(list.Count!=vaults.Count)return false;
            for(int i=0;i<list.Count;i++)if(list[i]!=vaults[i])return false;
            return true;
        }
        public int Get(int id){long n=0;foreach(var v in vaults)n+=v.Get(id);return (int)Math.Min(1000000000L,n);}
        public int Take(int id,int amount,out int points){
            int got=0;points=0;
            for(int i=0;i<vaults.Count && got<amount;i++){
                int inc,n=vaults[i].Take(id,amount-got,out inc),old;if(n==0)continue;
                got+=n;points+=inc;debt[i].TryGetValue(id,out old);debt[i][id]=old+n;
            }
            return got;
        }
        public void Return(int id,int amount,int points){
            if(amount<=0)return;
            for(int i=vaults.Count-1;i>0;i--){
                int owed;if(amount==0 || !debt[i].TryGetValue(id,out owed) || owed==0)continue;
                int n=Math.Min(owed,amount),inc=(int)((long)points*n/amount);
                vaults[i].Return(id,n,inc);debt[i][id]=owed-n;amount-=n;points-=inc;
            }
            vaults[0].Return(id,amount,points);
        }
        public void Close(int id){foreach(var d in debt)d.Remove(id);}
    }
    public sealed class Vault : IStock {
        public int Limit, Used, Revision;
        readonly Dictionary<int,int> count = new Dictionary<int,int>(), inc = new Dictionary<int,int>();
        public IEnumerable<int> Keys { get { return count.Keys; } }
        public int Get(int id) { int a; return count.TryGetValue(id,out a)?a:0; }
        public int Bonus(int id) { int a; return inc.TryGetValue(id,out a)?a:0; }
        public int Free { get { return Math.Max(0,Limit-Used); } }
        public int Put(int id, int amount,int points) {
            if(id<=0 || amount<=0 || points<0) return 0;
            int add=Math.Min(Free,amount);
            if(add>0) { inc[id]=checked(Bonus(id)+(int)((long)points*add/amount)); count[id]=Get(id)+add; Used+=add; Revision++; }
            return add;
        }
        public int Take(int id,int amount,out int points) {
            int n=Get(id), got=Math.Min(n,Math.Max(0,amount));
            points=0; if(got==0) return 0;
            int total=Bonus(id); points=(int)((long)total*got/n);
            if(got==n){count.Remove(id);inc.Remove(id);}else{count[id]-=got;inc[id]-=points;}
            Used-=got;Revision++;return got;
        }
        public void Return(int id,int amount,int points) {
            if(amount<=0)return;
            int old=Limit;Limit=Math.Max(Limit,Used+amount);
            try{Put(id,amount,points);}finally{Limit=old;}
        }
        public void Close(int id){}
        public void Save(BinaryWriter w) {
            w.Write(count.Count);
            foreach(var pair in count){w.Write(pair.Key);w.Write(pair.Value);w.Write(Bonus(pair.Key));}
        }
        public static Vault Load(BinaryReader r) {
            var v=new Vault { Limit=1000000000 };
            for(int i=Net.Number(r,100000);i>0;i--){
                int id=Net.Number(r,1000000), n=Net.Number(r,1000000000), points=Net.Number(r,int.MaxValue);
                if(n<=0 || v.Get(id)>0 || v.Put(id,n,points)!=n)throw new InvalidDataException();
            }
            v.Limit=0;return v;
        }
    }
    public sealed class Pattern {
        public readonly int Id;
        public readonly int[] In, Need, Out, Yield;
        public Pattern(int id,int[] inputs,int[] needs,int[] outputs,int[] yields){
            Id=id; In=inputs;Need=needs;Out=outputs;Yield=yields;
        }
    }
    public enum Kind { Core, Drive, Import, Craft, Lab, Research, Node, Exchange, Station, Generator, Ejector, Silo, Fraction, Outside }
    public sealed class Port {
        public Kind Kind; public int Planet,Id,Proto,Tier=1;
        public float X,Y,Z;
        // Pending and Bound are only read from older saves.
        public int Pending, Bound, Mode, Target, Buffer, LegacyTier, PreviousTier;
        public bool Online,Busy;
        public string Reason="";
        public long Key {get{return ((long)Planet<<32)|(uint)Id;}}
        public void Save(BinaryWriter w){
            w.Write((int)Kind);w.Write(Planet);w.Write(Id);w.Write(Proto);w.Write(Tier);
            w.Write(X);w.Write(Y);w.Write(Z);w.Write(Pending);w.Write(Bound);w.Write(Mode);w.Write(Target);w.Write(Buffer);
        }
        public static Port Read(BinaryReader r,int format) {
            var a=new Port { Kind=(Kind)Net.Number(r,format>=3?7:5), Planet=Net.Number(r,1000000), Id=Net.Number(r,100000000),
                Proto=Net.Number(r,1000000), Tier=Net.Number(r,4), X=r.ReadSingle(),Y=r.ReadSingle(),Z=r.ReadSingle(),
                Pending=Net.Number(r,1000000),Bound=Net.Number(r,1000000),Mode=Net.Number(r,10),Target=Net.Number(r,10000000),Buffer=Net.Number(r,1000000000)};
            if(a.Planet==0||a.Id==0||a.Tier==0)throw new InvalidDataException();
            a.LegacyTier=format==1?a.Tier:Net.Number(r,a.Tier);
            a.PreviousTier=format<=2?a.Tier:Net.Number(r,a.Tier);return a;
        }
    }
    // One kind of proliferator. Level and uses come from the game database.
    public sealed class Can {
        public int Item,Level,Uses;
    }
    // Sprays goods on their way into a machine, paid for with proliferator from stock.
    // One use covers one item, like the vanilla spray coater.
    public sealed class Sprayer {
        // Best level first.
        public static Can[] Cans=new Can[0];
        // Extra uses when the proliferator itself is sprayed, by its level.
        public static double[] Extra=new double[0];
        // Uses left in opened cans, by item. Saved, or every reload would waste some.
        readonly Dictionary<int,int> open=new Dictionary<int,int>();
        static int Count(Dictionary<int,int> d,int k){int v;return d.TryGetValue(k,out v)?v:0;}
        public int Left(int item){return Count(open,item);}
        public static int Need(int[] count,int[] inc,int n,int level){
            int uses=0;
            for(int i=0;i<n;i++){int gap=count[i]*level-inc[i];if(gap>0)uses+=(gap-1)/level+1;}
            return uses;
        }
        // Raises every input to one level or leaves all of them alone. A machine works
        // at the level of its worst input, so a partial coat would be wasted.
        public int Coat(Vault stock,int[] count,int[] inc,int n,Dictionary<int,int> keep){
            for(int c=0;c<Cans.Length;c++){
                var can=Cans[c];int uses=Need(count,inc,n,can.Level);
                if(uses==0)return can.Level;
                int have=Left(can.Item),free=stock.Get(can.Item)-(keep==null?0:Count(keep,can.Item));
                if(have+(long)Math.Max(0,free)*can.Uses<uses)continue;
                while(have<uses){
                    int points;if(stock.Take(can.Item,1,out points)!=1)break;
                    have+=can.Uses;
                    if(Extra.Length>0)have+=(int)(can.Uses*Extra[Math.Min(points,Extra.Length-1)]+1e-6);
                }
                if(have==uses)open.Remove(can.Item);else open[can.Item]=have-uses;
                for(int i=0;i<n;i++)inc[i]=Math.Max(inc[i],count[i]*can.Level);
                return can.Level;
            }
            return 0;
        }
        public void Join(Sprayer other){foreach(var p in other.open)open[p.Key]=Math.Min(1000000,Left(p.Key)+p.Value);}
        public void Save(BinaryWriter w){
            w.Write(open.Count);foreach(var p in open){w.Write(p.Key);w.Write(p.Value);}
        }
        public void Load(BinaryReader r){
            for(int i=Net.Number(r,64);i>0;i--){
                int item=Net.Number(r,1000000),left=Net.Number(r,1000000);
                if(item==0||left==0||open.ContainsKey(item))throw new InvalidDataException();
                open.Add(item,left);
            }
        }
    }
    // Player choice for one item. Cap -1 follows the network default.
    public sealed class Rule {
        public int Cap=-1,Carry;
        // Destroy the surplus when this byproduct blocks a machine.
        public bool Vent;
        // 0 follows the recipe, 1 always sprays, 2 never does.
        public int Spray;
        // 0 default, 1 never burn, 2 burn above the limit, 3 burn everything.
        public int Fuel;
        public bool Empty {get{return Cap<0 && Carry==0 && !Vent && Spray==0 && Fuel==0;}}
    }
    // "Make this many more" on top of the normal stock limit.
    public sealed class Order {
        public int Item,Amount,Left;
    }
    // Entity ids are recycled by the game, so a stored choice also keeps the position.
    public struct Spot {
        public float X,Y,Z;
        public Spot(float x,float y,float z){X=x;Y=y;Z=z;}
        public bool Near(float x,float y,float z){return Reach.Square(X-x,Y-y,Z-z)<.16f;}
    }
    // The one fuel a player picked for a single generator.
    public struct Pick {
        public int Item;
        public Spot Spot;
    }
    // Sphere around a powered controller or access node.
    public struct Reach {
        public float X,Y,Z,Radius;
        public Reach(float x,float y,float z,float radius){X=x;Y=y;Z=z;Radius=radius;}
        internal static float Square(float x,float y,float z){return x*x+y*y+z*z;}
        public bool Holds(float x,float y,float z){return Square(X-x,Y-y,Z-z)<=Radius*Radius;}
        public static bool Covers(List<Reach> zones,float x,float y,float z){
            for(int i=0;i<zones.Count;i++)if(zones[i].Holds(x,y,z))return true;
            return false;
        }
    }
    public sealed class Net {
        public const int Format=8,MaxCap=1000000,MaxOrders=64;
        public Vault Stock=new Vault();
        public readonly List<Port> Nodes=new List<Port>();
        public readonly List<Order> Orders=new List<Order>();
        public readonly Dictionary<int,Rule> Rules=new Dictionary<int,Rule>();
        public readonly Dictionary<long,Spot> Excluded=new Dictionary<long,Spot>(),Stations=new Dictionary<long,Spot>();
        public readonly Dictionary<long,Pick> Burners=new Dictionary<long,Pick>();
        // Networks of other planets while nothing links them. Home names the planet.
        // Only the main network of a save has any.
        public readonly List<Net> Others=new List<Net>();
        public const int MaxOthers=1024;
        public List<Net> All(){var l=new List<Net>(Others.Count+1);l.Add(this);l.AddRange(Others);return l;}
        public Net For(int planet){
            foreach(var o in Others)if(o.Home==planet)return o;
            return planet!=0 && Home==planet?this:null;
        }
        public Port Locate(int planet,int id){
            var p=Find(planet,id);
            for(int i=0;p==null && i<Others.Count;i++)p=Others[i].Find(planet,id);
            return p;
        }
        bool Blank {get{return Nodes.Count==0 && Stock.Used==0 && Orders.Count==0;}}
        // The planet's own network. A new one starts with the settings of the main network.
        public Net Open(int planet){
            var o=For(planet);if(o!=null)return o;
            if(Home==0 || Blank || Others.Count>=MaxOthers){Home=planet;return this;}
            o=new Net{Home=planet,DefaultCap=DefaultCap,Spray=Spray};
            foreach(var p in Rules){
                var r=p.Value;o.Rules.Add(p.Key,new Rule{Cap=r.Cap,Carry=r.Carry,Vent=r.Vent,Spray=r.Spray,Fuel=r.Fuel});
            }
            Others.Add(o);return o;
        }
        public bool Sorted(bool linked){
            if(Home==0 && Nodes.Count>0)return false;
            if(linked)return Others.Count==0;
            foreach(var n in Nodes)if(n.Planet!=Home)return false;
            foreach(var o in Others)if(o.Blank)return false;
            return true;
        }
        // Linked planets share one network. Without the link every planet has its own; stock
        // that was shared before stays with the main network.
        public void Arrange(bool linked){
            if(Home==0 && Nodes.Count>0){
                Home=Nodes[0].Planet;
                foreach(var n in Nodes)if(n.Kind==Kind.Core){Home=n.Planet;break;}
            }
            if(linked){foreach(var o in Others)Absorb(o);Others.Clear();return;}
            Others.RemoveAll(delegate(Net o){return o.Blank;});
            for(int i=0;i<Nodes.Count;){
                var n=Nodes[i];if(n.Planet==Home){i++;continue;}
                var o=Open(n.Planet);if(o==this)break;
                o.Nodes.Add(n);Nodes.RemoveAt(i);
                Move(Excluded,o.Excluded,n.Planet);Move(Stations,o.Stations,n.Planet);Move(Burners,o.Burners,n.Planet);
            }
        }
        static void Move(System.Collections.IDictionary from,System.Collections.IDictionary to,int planet){
            var keys=new List<long>();foreach(long key in from.Keys)if((int)(key>>32)==planet)keys.Add(key);
            foreach(long key in keys){to[key]=from[key];from.Remove(key);}
        }
        static void Join(System.Collections.IDictionary from,System.Collections.IDictionary to){
            foreach(object key in from.Keys)if(!to.Contains(key))to.Add(key,from[key]);
        }
        // The settings of the main network win.
        void Absorb(Net o){
            foreach(int id in new List<int>(o.Stock.Keys)){int points,n=o.Stock.Take(id,int.MaxValue,out points);Stock.Return(id,n,points);}
            Nodes.AddRange(o.Nodes);Sprayer.Join(o.Sprayer);
            Join(o.Rules,Rules);Join(o.Excluded,Excluded);Join(o.Stations,Stations);Join(o.Burners,Burners);
            foreach(var x in o.Orders){
                var mine=Orders.Find(delegate(Order y){return y.Item==x.Item;});
                if(mine!=null){mine.Amount=Math.Min(MaxCap,mine.Amount+x.Amount);mine.Left=Math.Min(mine.Amount,mine.Left+x.Left);}
                else if(Orders.Count<MaxOrders)Orders.Add(x);
            }
        }
        // Zero lets the network choose. A recycled entity id drops the old choice.
        public int BurnerFuel(long key,float x,float y,float z){
            Pick p;if(!Burners.TryGetValue(key,out p))return 0;
            if(p.Spot.Near(x,y,z))return p.Item;
            Burners.Remove(key);return 0;
        }
        public void SetBurner(long key,Spot spot,int item){if(item>0)Burners[key]=new Pick{Item=item,Spot=spot};else Burners.Remove(key);}
        public int Home,DefaultCap=400,Loaded=Format;
        public bool Paused,Spray=true;
        public readonly Sprayer Sprayer=new Sprayer();
        // Recomputed on every pass, never saved.
        public int Cores,Machines;
        public bool CanRun {get{return Cores>0 && Stock.Limit>0 && !Paused;}}
        public static readonly int[] Capacity={0,4096,32768,262144,1048576};
        public const int FuelTier=2,SprayTier=3,LaunchTier=4;
        // Metres in a straight line. Global is larger than any planet with a surface.
        public const int Global=10000;
        public static readonly int[] Range={0,40,80,140,Global};
        // Access nodes grow with the controller that runs the planet.
        public static readonly int[] NodeRange={0,40,60,100,100};
        public static long Key(int planet,int id){return ((long)planet<<32)|(uint)id;}
        public Port Find(int planet,int id){foreach(var n in Nodes)if(n.Planet==planet && n.Id==id)return n;return null;}
        public int CapOf(int item){Rule r;return Rules.TryGetValue(item,out r) && r.Cap>=0?r.Cap:DefaultCap;}
        public int CarryOf(int item){Rule r;return Rules.TryGetValue(item,out r)?r.Carry:0;}
        public bool Vents(int item){Rule r;return Rules.TryGetValue(item,out r) && r.Vent;}
        public bool Custom(int item){Rule r;return Rules.TryGetValue(item,out r) && r.Cap>=0;}
        Rule Edit(int item){Rule r;if(!Rules.TryGetValue(item,out r)){r=new Rule();Rules.Add(item,r);}return r;}
        void Trim(int item){Rule r;if(Rules.TryGetValue(item,out r) && r.Empty)Rules.Remove(item);}
        public void SetCap(int item,int cap){Edit(item).Cap=cap<0?-1:Math.Min(MaxCap,cap);Trim(item);}
        public void SetCarry(int item,int count){Edit(item).Carry=Math.Max(0,Math.Min(MaxCap,count));Trim(item);}
        public void SetVent(int item,bool on){Edit(item).Vent=on;Trim(item);}
        public int FuelOf(int item){Rule r;return Rules.TryGetValue(item,out r)?r.Fuel:0;}
        public void SetFuel(int item,int mode){Edit(item).Fuel=Math.Max(0,Math.Min(3,mode));Trim(item);}
        // Recipes that can yield extra products are sprayed unless the player says otherwise.
        public bool Sprays(int item,bool productive){
            Rule r;int choice=Rules.TryGetValue(item,out r)?r.Spray:0;
            return Spray && (choice==1 || choice==0 && productive);
        }
        public void SetSpray(int item,bool on,bool productive){Edit(item).Spray=on==productive?0:on?1:2;Trim(item);}
        // Preset ladder for the - and + controls. Unlisted values move to their nearest neighbour.
        static readonly int[] Steps={0,50,100,200,400,1000,2000,5000,10000,20000,50000,100000};
        public static int Step(int value,int direction){
            if(direction>0){foreach(int s in Steps)if(s>value)return s;return value;}
            for(int i=Steps.Length-1;i>=0;i--)if(Steps[i]<value)return Steps[i];
            return 0;
        }
        static void SaveSpots(BinaryWriter w,Dictionary<long,Spot> map){
            w.Write(map.Count);
            foreach(var p in map){w.Write(p.Key);w.Write(p.Value.X);w.Write(p.Value.Y);w.Write(p.Value.Z);}
        }
        static void LoadSpots(BinaryReader r,Dictionary<long,Spot> map){
            for(int i=Number(r,100000);i>0;i--){
                long key=r.ReadInt64();var s=new Spot(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
                if(key<=0 || map.ContainsKey(key))throw new InvalidDataException();
                map.Add(key,s);
            }
        }
        public void Write(BinaryWriter w) {
            w.Write(0x41455357);w.Write(Format);w.Write(Home);w.Write(Paused);
            Stock.Save(w);w.Write(Nodes.Count);foreach(var n in Nodes){n.Save(w);w.Write(n.LegacyTier);w.Write(n.PreviousTier);}
            w.Write(Orders.Count);foreach(var o in Orders){w.Write(o.Item);w.Write(o.Amount);w.Write(o.Left);}
            w.Write(DefaultCap);w.Write(Rules.Count);
            foreach(var p in Rules){w.Write(p.Key);w.Write(p.Value.Cap);w.Write(p.Value.Carry);w.Write(p.Value.Vent);w.Write(p.Value.Spray);w.Write(p.Value.Fuel);}
            SaveSpots(w,Excluded);SaveSpots(w,Stations);
            w.Write(Spray);Sprayer.Save(w);
            w.Write(Burners.Count);
            foreach(var p in Burners){w.Write(p.Key);w.Write(p.Value.Item);w.Write(p.Value.Spot.X);w.Write(p.Value.Spot.Y);w.Write(p.Value.Spot.Z);}
            w.Write(Others.Count);foreach(var o in Others)o.Write(w);
        }
        public static int Number(BinaryReader r,int max){int n=r.ReadInt32();if(n<0||n>max)throw new InvalidDataException("AE: invalid field");return n;}
        // Formats 1-3 stored a planned recipe chain. Keep only what the player asked for.
        static Order OldJob(BinaryReader r){
            var o=new Order{Item=Number(r,1000000),Amount=Number(r,10000)};
            int index=Number(r,4096);Number(r,10000);int steps=Number(r,4096);
            for(int i=0;i<steps;i++){Number(r,1000000);Number(r,int.MaxValue);}
            if(index>steps||o.Item==0||o.Amount==0)throw new InvalidDataException();
            o.Left=o.Amount;return o;
        }
        public static Net Read(BinaryReader r){return Read(r,true);}
        static Net Read(BinaryReader r,bool top){
            if(r.ReadInt32()!=0x41455357)throw new InvalidDataException("AE: save format");
            int format=r.ReadInt32();if(format<1 || format>Format)throw new InvalidDataException("AE: save version");
            var g=new Net {Loaded=format,Home=Number(r,1000000), Paused=r.ReadBoolean(), Stock=Vault.Load(r)};
            var keys=new HashSet<long>();
            for(int i=Number(r,4096);i>0;i--){var p=Port.Read(r,format);if(!keys.Add(p.Key))throw new InvalidDataException();g.Nodes.Add(p);}
            for(int i=Number(r,MaxOrders);i>0;i--){
                if(format<4){g.Orders.Add(OldJob(r));continue;}
                var o=new Order{Item=Number(r,1000000),Amount=Number(r,MaxCap),Left=Number(r,MaxCap)};
                if(o.Item==0||o.Left==0||o.Left>o.Amount)throw new InvalidDataException();
                g.Orders.Add(o);
            }
            if(format<4)return g;
            g.DefaultCap=Number(r,MaxCap);
            for(int i=Number(r,100000);i>0;i--){
                int id=Number(r,1000000),cap=r.ReadInt32(),carry=Number(r,MaxCap);
                if(id==0||cap<-1||cap>MaxCap||g.Rules.ContainsKey(id))throw new InvalidDataException();
                g.Rules.Add(id,new Rule{Cap=cap,Carry=carry,Vent=format>=5 && r.ReadBoolean(),Spray=format>=6?Number(r,2):0,Fuel=format>=6?Number(r,3):0});
            }
            LoadSpots(r,g.Excluded);LoadSpots(r,g.Stations);
            if(format>=6){g.Spray=r.ReadBoolean();g.Sprayer.Load(r);}
            if(format>=7)for(int i=Number(r,100000);i>0;i--){
                long key=r.ReadInt64();int item=Number(r,1000000);var spot=new Spot(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
                if(key<=0 || item==0 || g.Burners.ContainsKey(key))throw new InvalidDataException();
                g.Burners.Add(key,new Pick{Item=item,Spot=spot});
            }
            if(format>=8)for(int i=Number(r,top?MaxOthers:0);i>0;i--){
                var o=Read(r,false);
                if(o.Loaded!=format || o.Home==0 || g.For(o.Home)!=null)throw new InvalidDataException();
                g.Others.Add(o);
            }
            return g;
        }
    }
}
