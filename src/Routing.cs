using System;
using System.Collections.Generic;

namespace AE {
    // The only link to vanilla production is the live input and output arrays.
    // This code never advances a timer, awards a recipe or synthesizes products.
    public sealed class Machine {
        public Pattern Recipe;
        public int[] Served, Spray, Produced;
        public bool Running;
        public int Buffer=3;
        // Batches per minute at full power, with the spray it currently holds. Extra
        // batches come from proliferated inputs and use nothing up.
        public double Pace,Extra;
        public static double PerMinute(int speed,int time){return speed<=0 || time<=0?0:3600.0*speed/time;}
        // Coat: the controller here can spray. Productive: the recipe can yield extra products.
        public bool Coat,Productive;
        static int[] takes=new int[8],points=new int[8];
        // Result of the last pass, for display.
        public int Lack,Full;
        // Loop: a fractionator. What it holds goes round and is no product on its way.
        // Flow: its product is wanted, so the fluid keeps going round.
        public bool Loop,Flow;
        public bool Busy {get{return Loop?Running && Flow:Running || Loaded()>0;}}
        // Whole batches already sitting in the machine. This is read back from the
        // game, so nothing about work in progress has to be saved.
        public int Loaded(){
            int n=int.MaxValue;
            for(int k=0;k<Served.Length;k++)n=Math.Min(n,Math.Max(0,Served[k])/Recipe.Need[k]);
            return n==int.MaxValue?0:n;
        }
        public void Collect(Vault stock,Dictionary<int,int> made){
            for(int i=0;i<Recipe.Out.Length;i++)if(Produced[i]>0){
                int moved=stock.Put(Recipe.Out[i],Produced[i],0);
                Produced[i]-=moved;Router.Add(made,Recipe.Out[i],moved);
            }
        }
        // Enough for two passes at the machine's real speed. Slow recipes hold little.
        public static int BufferFor(int time,int speed,int interval){
            if(time<=0)return 3;
            return (int)Math.Min(60L,2+2*(((long)Math.Max(0,speed)*interval+time-1)/time));
        }
        int Missing(Vault stock,int batches,Dictionary<int,int> keep){
            for(int k=0;k<Served.Length;k++){
                int want=0;
                for(int j=0;j<=k;j++)if(Recipe.In[j]==Recipe.In[k])want+=Math.Max(0,Recipe.Need[j]*batches-Served[j]);
                if(want>0 && stock.Get(Recipe.In[k])-(keep==null?0:Router.Count(keep,Recipe.In[k]))<want)return Recipe.In[k];
            }
            return 0;
        }
        // Tops the inputs up by whole batches, never leaving a half-filled recipe.
        // Goods listed in keep are reserved for someone else.
        public int Feed(Vault stock,int wanted,Dictionary<int,int> keep=null,Sprayer sprayer=null){
            int have=Loaded(),add=Math.Min(wanted,Buffer-have);Lack=0;
            while(add>0){
                int gap=Missing(stock,have+add,keep);
                if(gap==0)break;
                Lack=gap;add--;
            }
            if(add<=0)return 0;
            Lack=0;
            int n=Served.Length;if(takes.Length<n){takes=new int[n];points=new int[n];}
            for(int k=0;k<n;k++)takes[k]=stock.Take(Recipe.In[k],Math.Max(0,Recipe.Need[k]*(have+add)-Served[k]),out points[k]);
            if(sprayer!=null)sprayer.Coat(stock,takes,points,n,keep);
            for(int k=0;k<n;k++){Served[k]+=takes[k];Spray[k]+=points[k];}
            return add;
        }
    }

    // Research labs count matrices in 3600ths, the same unit as the vanilla tech cost.
    public static class LabFeed {
        public const int Unit=3600,Hold=4;
        static readonly int[] one=new int[1],add=new int[1];
        // Returns a matrix the lab is waiting for, or zero.
        public static int Fill(Vault stock,int[] ids,int[] points,int[] served,int[] spray,Sprayer sprayer=null,int hold=Hold){
            if(ids==null || points==null || served==null || spray==null)return 0;
            int lack=0;
            for(int i=0;i<ids.Length && i<points.Length && i<served.Length && i<spray.Length;i++){
                if(points[i]<=0)continue;
                int want=hold-served[i]/Unit;
                if(want>0){
                    int inc,got=stock.Take(ids[i],want,out inc);
                    if(sprayer!=null && got>0){one[0]=got;add[0]=inc;sprayer.Coat(stock,one,add,1,null);inc=add[0];}
                    served[i]+=got*Unit;spray[i]+=inc*Unit;
                }
                if(served[i]<=0)lack=ids[i];
            }
            return lack;
        }
    }
    public static class StationFlow {
        public static int Share(int points,int part,int whole){return whole<=0?0:(int)((long)points*part/whole);}
    }

    // Everything the production page shows about one product.
    public sealed class Line {
        public int Item,Machines,Working,Lack,Full;
        // Some connected recipe makes this together with another product.
        public bool Shared;
        public bool Coat,Productive;
    }

    // What the connected machines could make and use of one item per minute.
    public sealed class Load {
        public int Item,Makers;
        public double Make,Use;
        // Also arrives by station or port, so the machines alone prove no shortage.
        public bool Open;
        // From a building of another mod, which may use up its goods itself.
        public bool Own;
        // Not known from a recipe or a report: the highest rate the game's own statistics have seen.
        public bool MakeSeen,UseSeen;
        public readonly Dictionary<int,double> Users=new Dictionary<int,double>();
        public bool Short {get{return !Open && !MakeSeen && !UseSeen && Use-Make>Use*.005;}}
        // Further machines like the present ones that would close the gap.
        public int More {get{return !Short || Makers==0 || Make<=0?0:(int)Math.Min(99999,Math.Ceiling((Use-Make)/(Make/Makers)-1e-6));}}
        // Shortages first and the worst on top, then the tightest supply.
        public int Rank {get{return Short?0:Use<=0?3:Open?2:1;}}
        public static int Compare(Load a,Load b){
            int order=a.Rank.CompareTo(b.Rank);
            if(order==0 && a.Use>0 && b.Use>0)order=(a.Make/a.Use).CompareTo(b.Make/b.Use);
            return order!=0?order:a.Item.CompareTo(b.Item);
        }
    }

    public class Router {
        public readonly List<Machine> Machines=new List<Machine>();
        public readonly Dictionary<int,Pattern> Book=new Dictionary<int,Pattern>();
        public readonly SortedDictionary<int,Line> Lines=new SortedDictionary<int,Line>();
        // Raw goods an order still lacks and nothing connected can supply.
        public readonly Dictionary<int,int> Missing=new Dictionary<int,int>();
        public readonly Dictionary<int,int> Rate=new Dictionary<int,int>(),VentRate=new Dictionary<int,int>();
        public string Status="等待控制器";
        public int Finished,LastItem,LastAmount;
        readonly Dictionary<int,int> made=new Dictionary<int,int>(),window=new Dictionary<int,int>(),vented=new Dictionary<int,int>();
        readonly List<int> over=new List<int>();
        readonly Dictionary<int,int> coming=new Dictionary<int,int>(),floor=new Dictionary<int,int>(),spare=new Dictionary<int,int>(),
            need=new Dictionary<int,int>(),total=new Dictionary<int,int>(),hold=new Dictionary<int,int>();
        readonly HashSet<int> path=new HashSet<int>();
        readonly HashSet<int> sources=new HashSet<int>();
        struct Supplier {internal int Item;internal bool Busy,Open,Own;internal double Rate;}
        struct Drain {internal int Item,User;internal double Rate;}
        readonly List<Supplier> suppliers=new List<Supplier>();
        readonly List<Drain> drains=new List<Drain>();
        // Items ports and stations delivered in this and in the last measured window.
        HashSet<int> arriving=new HashSet<int>(),arrived=new HashSet<int>();
        int cursor,calls;
        bool starved;
        long windowStart=-1;
        const int Chunk=1000;
        internal static int Count(Dictionary<int,int> d,int k){int v;return d.TryGetValue(k,out v)?v:0;}
        internal static void Add(Dictionary<int,int> d,int k,int n){if(n!=0)d[k]=(int)Math.Min(1000000000L,(long)Count(d,k)+n);}
        public void ResetView(){Machines.Clear();Book.Clear();suppliers.Clear();drains.Clear();sources.Clear();}
        public void Offer(Machine m) {
            Machines.Add(m);
            for(int i=0;i<m.Recipe.Out.Length;i++){
                int id=m.Recipe.Out[i];Pattern old;
                // Prefer the recipe that has the item as its main product.
                if(!Book.TryGetValue(id,out old))Book.Add(id,m.Recipe);
                else if(i==0 && old.Out[0]!=id)Book[id]=m.Recipe;
            }
        }
        // Miners and linked stations bring goods in without a recipe.
        public void Source(int item,bool busy,double rate=0,bool open=false,bool own=false){suppliers.Add(new Supplier{Item=item,Busy=busy,Rate=rate,Open=open,Own=own});sources.Add(item);}
        // Labs, launchers and generators use goods without a recipe. User names the building.
        public void Use(int item,double rate,int user){if(item>0 && rate>0)drains.Add(new Drain{Item=item,Rate=rate,User=user});}
        public void Deliver(int item,int n){if(n>0){Note(item,n);arriving.Add(item);}}
        public void Note(int item,int n){Add(made,item,n);}
        public int Goal(Net net,int item){return Math.Max(net.CapOf(item),Count(floor,item));}

        void Settle(Net net){
            foreach(var p in made){
                Add(window,p.Key,p.Value);
                int n=p.Value;
                for(int i=0;i<net.Orders.Count && n>0;i++){
                    var o=net.Orders[i];if(o.Item!=p.Key)continue;
                    int used=Math.Min(n,o.Left);o.Left-=used;n-=used;
                }
            }
            made.Clear();
            for(int i=net.Orders.Count-1;i>=0;i--)if(net.Orders[i].Left<=0){
                Finished++;LastItem=net.Orders[i].Item;LastAmount=net.Orders[i].Amount;net.Orders.RemoveAt(i);
            }
        }
        // Orders only raise the wanted stock along their recipe chain. Machines keep
        // running side by side and one short order cannot hold up anything else.
        void Demand(Net net){
            floor.Clear();spare.Clear();Missing.Clear();total.Clear();hold.Clear();calls=0;
            foreach(var o in net.Orders){
                Pattern r;long goal=(long)net.Stock.Get(o.Item)+o.Left;
                foreach(var other in net.Orders){if(other==o)break;if(other.Item==o.Item)goal+=other.Left;}
                floor[o.Item]=(int)Math.Min(1000000000L,Math.Max(goal,Count(floor,o.Item)));
                int left=o.Left-Count(coming,o.Item);
                if(left<=0)continue;
                if(!Book.TryGetValue(o.Item,out r)){if(!sources.Contains(o.Item))Add(Missing,o.Item,left);continue;}
                need.Clear();starved=false;
                path.Clear();path.Add(o.Item);
                Inputs(net,r,Batches(r,o.Item,left));
                foreach(var p in need){
                    Add(total,p.Key,p.Value);
                    // Only an order that can finish may reserve goods.
                    if(!starved)Add(hold,p.Key,p.Value);
                }
            }
            // Keep a working buffer of each intermediate, not the entire order at once.
            foreach(var p in total)floor[p.Key]=Math.Max(Count(floor,p.Key),Math.Min(p.Value,Chunk));
        }
        static int Batches(Pattern r,int item,int amount){
            int yield=1;for(int i=0;i<r.Out.Length;i++)if(r.Out[i]==item)yield=r.Yield[i];
            return (amount-1)/yield+1;
        }
        void Inputs(Net net,Pattern r,int batches){
            for(int i=0;i<r.In.Length;i++)Expand(net,r.In[i],(int)Math.Min(10000000L,(long)r.Need[i]*batches));
        }
        void Expand(Net net,int item,int amount){
            if(amount<=0 || ++calls>4096 || path.Count>=64)return;
            int have;
            if(!spare.TryGetValue(item,out have))have=net.Stock.Get(item)+Count(coming,item);
            int use=Math.Min(have,amount);spare[item]=have-use;Add(need,item,amount);
            amount-=use;
            if(amount<=0)return;
            if(path.Contains(item)){starved=true;return;}
            Pattern r;
            if(!Book.TryGetValue(item,out r)){if(!sources.Contains(item)){Add(Missing,item,amount);starved=true;}return;}
            path.Add(item);Inputs(net,r,Batches(r,item,amount));path.Remove(item);
        }
        int Wanted(Net net,Machine m,bool ordered){
            int batches=0;m.Full=0;over.Clear();
            var r=m.Recipe;
            for(int i=0;i<r.Out.Length;i++){
                long have=(long)net.Stock.Get(r.Out[i])+Count(coming,r.Out[i]),goal=ordered?Count(floor,r.Out[i]):Goal(net,r.Out[i]);
                if(have<goal)batches=Math.Max(batches,(int)((goal-have-1)/r.Yield[i]+1));
                else if(r.Out.Length>1 && have>=2L*Goal(net,r.Out[i])){
                    if(net.Vents(r.Out[i]))over.Add(r.Out[i]);else m.Full=r.Out[i];
                }
            }
            // Byproducts may reach twice their limit before the machine rests.
            if(batches==0)m.Full=0;
            return m.Full!=0?0:batches;
        }
        // Runs only when a blocked machine really starts, so nothing is destroyed while
        // the other products are full or an input is missing. The limit itself and
        // goods reserved by an order always stay.
        void Vent(Net net,int item){
            int inc,extra=net.Stock.Get(item)-Math.Max(Goal(net,item),Count(hold,item));
            if(extra>0)Add(vented,item,net.Stock.Take(item,extra,out inc));
        }
        void Feed(Net net,Machine m,bool ordered){
            int want=Wanted(net,m,ordered);
            if(ordered || want>0)m.Lack=0;
            if(want<=0)return;
            if(m.Loop){m.Flow=true;want=m.Buffer;}
            bool spray=m.Coat && Sprayer.Cans.Length>0 && net.Sprays(m.Recipe.Out[0],m.Productive);
            int n=m.Feed(net.Stock,want,ordered?null:hold,spray?net.Sprayer:null);
            if(m.Loop && m.Loaded()>0)m.Lack=0;
            if(n<=0)return;
            for(int i=0;i<over.Count;i++)Vent(net,over[i]);
            if(!m.Loop)for(int i=0;i<m.Recipe.Out.Length;i++)Add(coming,m.Recipe.Out[i],n*m.Recipe.Yield[i]);
            // The order has just been served these inputs. Do not make them again.
            if(ordered)for(int i=0;i<m.Recipe.In.Length;i++){
                int f,id=m.Recipe.In[i],used=n*m.Recipe.Need[i];
                if(floor.TryGetValue(id,out f))floor[id]=Math.Max(0,f-used);
                if(hold.TryGetValue(id,out f))hold[id]=Math.Max(0,f-used);
            }
        }
        Line At(int item){
            Line l;if(!Lines.TryGetValue(item,out l)){l=new Line{Item=item};Lines.Add(item,l);}
            return l;
        }
        void Summarize(){
            Lines.Clear();
            foreach(var m in Machines)foreach(int id in m.Recipe.Out){
                var l=At(id);l.Machines++;if(m.Recipe.Out.Length>1)l.Shared=true;
                if(id==m.Recipe.Out[0]){l.Coat|=m.Coat;l.Productive|=m.Productive;}if(m.Busy)l.Working++;
                if(m.Lack!=0)l.Lack=m.Lack;if(m.Full!=0)l.Full=m.Full;
            }
            foreach(var s in suppliers){var l=At(s.Item);l.Machines++;if(s.Busy)l.Working++;}
        }
        static Load At(Dictionary<int,Load> all,int item){
            Load l;if(!all.TryGetValue(item,out l)){l=new Load{Item=item};all.Add(item,l);}
            return l;
        }
        static void Spend(Dictionary<int,Load> all,int item,double rate,int user){
            var l=At(all,item);double old;l.Use+=rate;l.Users.TryGetValue(user,out old);l.Users[user]=old+rate;
        }
        // Built only while the capacity page is open.
        // Seen returns the highest measured rate of an item (true: made, false: used). It only fills gaps.
        public List<Load> Capacity(Net net,Func<int,bool,double> seen=null){
            var all=new Dictionary<int,Load>();
            Can can=null;foreach(var c in Sprayer.Cans)if(net.Stock.Get(c.Item)>0 || net.Sprayer.Left(c.Item)>0){can=c;break;}
            foreach(var m in Machines){
                var r=m.Recipe;if(m.Pace<=0)continue;
                for(int i=0;i<r.Out.Length;i++){var l=At(all,r.Out[i]);l.Makers++;l.Make+=(m.Pace+m.Extra)*r.Yield[i];}
                double goods=0;
                for(int i=0;i<r.In.Length;i++){goods+=m.Pace*r.Need[i];Spend(all,r.In[i],m.Pace*r.Need[i],r.Out[0]);}
                // Spraying is work for the proliferator, one use per ingredient.
                if(can!=null && m.Coat && net.Sprays(r.Out[0],m.Productive))Spend(all,can.Item,goods/can.Uses,r.Out[0]);
            }
            foreach(var s in suppliers){var l=At(all,s.Item);if(s.Rate>0){l.Makers++;l.Make+=s.Rate;}l.Open|=s.Open;l.Own|=s.Own;}
            foreach(var d in drains)Spend(all,d.Item,d.Rate,d.User);
            foreach(var l in all.Values)if(arriving.Contains(l.Item) || arrived.Contains(l.Item))l.Open=true;
            if(seen!=null)foreach(var l in all.Values){
                if(l.Make<=0 && (l.Own || l.Open)){l.Make=Math.Max(0,seen(l.Item,true));l.MakeSeen=l.Make>0;}
                if(l.Use<=0 && l.Own){l.Use=Math.Max(0,seen(l.Item,false));l.UseSeen=l.Use>0;}
            }
            var rows=new List<Load>(all.Values);rows.Sort(Load.Compare);return rows;
        }
        public void Measure(long tick){
            if(windowStart<0 || tick<windowStart){windowStart=tick;window.Clear();vented.Clear();return;}
            long span=tick-windowStart;if(span<600)return;
            Rate.Clear();foreach(var p in window)Rate[p.Key]=(int)Math.Min(1000000000L,p.Value*3600L/span);
            VentRate.Clear();foreach(var p in vented)VentRate[p.Key]=(int)Math.Min(1000000000L,p.Value*3600L/span);
            window.Clear();vented.Clear();windowStart=tick;
            var done=arrived;arrived=arriving;arriving=done;arriving.Clear();
        }
        public void Tick(Net net) {
            foreach(var m in Machines)m.Flow=false;
            if(!net.CanRun){
                made.Clear();floor.Clear();Summarize();
                Status=net.Cores==0?"控制器未上线":net.Stock.Limit==0?"请放置盘柜":"网络已暂停";return;
            }
            foreach(var m in Machines)m.Collect(net.Stock,made);
            Settle(net);
            coming.Clear();
            foreach(var m in Machines){
                int n=m.Loop?0:m.Loaded()+(m.Running?1:0);
                for(int i=0;i<m.Recipe.Out.Length;i++)Add(coming,m.Recipe.Out[i],n*m.Recipe.Yield[i]+m.Produced[i]);
            }
            Demand(net);
            // Ordered chains draw first. The starting machine rotates, so scarce
            // inputs are shared instead of always going to the oldest building.
            int count=Machines.Count,busy=0;
            if(count>0)cursor=(cursor+1)%count;
            for(int i=0;i<count;i++)Machines[i].Lack=0;
            if(floor.Count>0)for(int i=0;i<count;i++){
                var m=Machines[(cursor+i)%count];
                foreach(int id in m.Recipe.Out)if(floor.ContainsKey(id)){Feed(net,m,true);break;}
            }
            for(int i=0;i<count;i++)Feed(net,Machines[(cursor+i)%count],false);
            Summarize();
            foreach(var m in Machines)if(m.Busy)busy++;
            Status=net.Stock.Free==0?"存储已满，请取出或扩容":Missing.Count>0?"加做缺少原料":
                busy>0?busy+" 台机器生产中":count>0?"库存已满足":"网络就绪";
        }
    }

    public static class Costs {
        // Pairs of vanilla item IDs and quantities. Each tier adds to the lower tier.
        public static int[] Refund(Port node,int tier) {
            if(tier<=node.LegacyTier)return Original(node.Kind,tier,node.Buffer==1);
            return tier<=node.PreviousTier?Hardware(node.Kind,tier,node.Buffer==1):For(node.Kind,tier,node.Buffer==1);
        }
        public static int[] For(Kind kind,int tier,bool remote) {
            int[] result=Hardware(kind,tier,remote);
            if(kind==Kind.Drive)for(int i=1;i<result.Length;i+=2)result[i]=Math.Max(1,result[i]/2);
            return result;
        }
        static int[] Hardware(Kind kind,int tier,bool remote) {
            var bill=Original(kind,tier,remote);
            var hardware=new List<int>();
            for(int k=0;k<bill.Length;k+=2){
                if(bill[k]>=6001 && bill[k]<=6006)continue;
                hardware.Add(bill[k]);hardware.Add(bill[k+1]);
            }
            return hardware.ToArray();
        }
        static int[] Original(Kind kind,int tier,bool remote) {
            if(kind==Kind.Core){
                if(tier==1)return remote?new[]{1303,12,1204,8,6003,10,6004,5}:new[]{1301,10,1202,8,1104,12};
                if(tier==2)return new[]{6001,30,6002,20,1203,8,1301,20};
                if(tier==3)return new[]{6003,40,6004,20,1303,16,1205,4};
                return new[]{6005,60,1305,20,1209,10,6004,60};
            }
            if(kind==Kind.Drive) {
                if(tier==1)return new[]{1301,4,1110,6,1101,8};
                if(tier==2)return new[]{6002,10,1301,12,1203,4};
                if(tier==3)return new[]{1303,16,6003,20,1124,12};
                return new[]{1305,12,6005,20,1209,6};
            }
            if(kind==Kind.Import)return new[]{1301,2,1202,2,1104,2};
            return new[]{1301,3,1202,2,1201,4};
        }
    }
}
