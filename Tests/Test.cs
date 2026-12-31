using System;
using System.IO;
using System.Collections.Generic;
using AE;
class Checks {
    static int n;
    static void Check(bool b,string label) { if(!b) throw new Exception(label); Console.WriteLine("OK "+label); n++; }
    static Pattern P(int id,int[] i,int[] a,int[] o,int[] y){return new Pattern(id,i,a,o,y);}
    static Machine Add(Router r,Pattern p){
        var m=new Machine{Recipe=p,Served=new int[p.In.Length],Spray=new int[p.In.Length],Produced=new int[p.Out.Length]};
        r.Offer(m);return m;
    }
    // One finished batch per machine, consuming the physical input.
    static void Work(Router r){
        foreach(var m in r.Machines){
            if(m.Loaded()==0)continue;
            for(int j=0;j<m.Served.Length;j++)m.Served[j]-=m.Recipe.Need[j];
            for(int j=0;j<m.Produced.Length;j++)m.Produced[j]+=m.Recipe.Yield[j];
        }
    }
    static Net Fresh(int limit){var g=new Net{Cores=1};g.Stock.Limit=limit;return g;}
    static readonly Pattern Ingot=P(1,new[]{1},new[]{1},new[]{2},new[]{1}),Gear=P(2,new[]{2},new[]{1},new[]{3},new[]{1}),
        Motor=P(3,new[]{2,3},new[]{2,1},new[]{4},new[]{1}),Oil=P(4,new[]{10},new[]{2},new[]{11,12},new[]{2,1});
    static void Outside(){
        // Buildings of other mods that announce their needs.
        {
            var v=new Vault{Limit=1000};v.Put(1000,50,0);v.Put(7,3,0);int water=0,fuel=0,waste=9,refuse=2;var log=new List<string>();
            var c=new Client{Entity=1,Need=new[]{1000,7},Give=new[]{8},
                Lack=delegate(int id){return id==1000?40-water:10;},Ready=delegate(int id){return waste;},
                Put=delegate(int id,int k){if(id==1000){water+=k;return k;}int m=Math.Min(k,refuse);fuel+=m;return m;},
                Take=delegate(int id,int k){waste-=k;return k;}};
            int moved=Clients.Serve(v,c,delegate(int id){return 5;},delegate(int id,int k){log.Add(id+"x"+k);});
            Check(water==40 && v.Get(1000)==10 && fuel==2 && v.Get(7)==1 && waste==4 && v.Get(8)==5 && moved==47 && log.Count==1 && log[0]=="8x5" && v.Used==16,"client goods balance");
            moved=Clients.Serve(v,c,delegate(int id){return -3;},delegate(int id,int k){});
            Check(waste==4 && v.Get(8)==5,"client keeps goods while the network is full");
        }
    }
    public static void Main() {
        Vault v = new Vault(); v.Limit=100;
        Check(v.Put(1,20,60)==20 && v.Put(2,90,0)==80 && v.Used==100,"capacity");
        int inc; Check(v.Take(1,3,out inc)==3 && inc==9 && v.Get(1)==17,"spray accounting");
        v.Limit=10; Check(v.Put(2,1,0)==0 && v.Get(2)==80 && v.Take(2,100,out inc)==80,"over-capacity does not erase goods");

        // Continuous supply
        var g=Fresh(100000);var r=new Router();
        for(int i=0;i<4;i++)Add(r,Ingot);for(int i=0;i<2;i++)Add(r,Gear);
        g.SetCap(2,50);g.SetCap(3,30);g.Stock.Put(1,1000,0);
        r.Tick(g);int busy=0;foreach(var m in r.Machines)if(m.Loaded()>0)busy++;
        Check(busy==4,"every machine with input starts at once");
        Work(r);r.Tick(g);busy=0;foreach(var m in r.Machines)if(m.Loaded()>0)busy++;
        Check(busy==6,"gears start while smelting continues");
        for(int i=0;i<200;i++){Work(r);r.Tick(g);}
        Check(g.Stock.Get(2)==50 && g.Stock.Get(3)==30 && g.Stock.Get(1)==920,"production stops exactly at each limit");
        g.Stock.Take(3,10,out inc);for(int i=0;i<50;i++){Work(r);r.Tick(g);}
        Check(g.Stock.Get(3)==30 && g.Stock.Get(2)==50 && g.Stock.Get(1)==910,"withdrawal is replenished along the chain");
        g.SetCap(3,0);g.Stock.Take(3,30,out inc);for(int i=0;i<20;i++){Work(r);r.Tick(g);}
        Check(g.Stock.Get(3)==0 && r.Status=="库存已满足","limit zero stops a product");

        // Extra orders
        g.SetCap(2,0);g.Stock.Take(2,50,out inc);
        g.Orders.Add(new Order{Item=3,Amount=25,Left=25});
        for(int i=0;i<100 && g.Orders.Count>0;i++){r.Tick(g);Work(r);}
        r.Tick(g);
        Check(g.Orders.Count==0 && g.Stock.Get(3)==25 && g.Stock.Get(2)==0 && r.Finished==1 && r.LastAmount==25,"order pulls stopped intermediates and leaves no surplus");
        g=Fresh(100000);r=new Router();Add(r,Ingot);Add(r,Gear);Add(r,Motor);var oil=Add(r,Oil);
        g.SetCap(11,20);g.SetCap(12,4);g.Stock.Put(10,500,0);
        g.Orders.Add(new Order{Item=4,Amount=10,Left=10});
        r.Tick(g);
        Check(r.Missing.Count==1 && r.Missing[1]==30,"missing raw input is totalled through the chain");
        for(int i=0;i<60;i++){Work(r);r.Tick(g);}
        Check(g.Orders.Count==1 && g.Stock.Get(11)>0,"a short order does not block other production");
        Check(g.Stock.Get(12)==8 && g.Stock.Get(11)<20 && oil.Full==12,"byproduct rests at twice its limit");
        g.Stock.Take(12,1000,out inc);r.Tick(g);
        Check(oil.Loaded()>0,"clearing the byproduct resumes the machine");
        // Automatic venting
        var vg=Fresh(100000);var vr=new Router();var still=Add(vr,Oil);vg.SetCap(11,1000);vg.SetCap(12,4);vg.SetVent(12,true);
        vg.Stock.Put(10,600,0);int low=int.MaxValue,high=0;
        for(int i=0;i<700;i++){Work(vr);vr.Tick(vg);if(i>40){low=Math.Min(low,vg.Stock.Get(12));high=Math.Max(high,vg.Stock.Get(12));}}
        Check(vg.Stock.Get(11)==600 && low>=4 && high<=9,"venting keeps the main product running and never drops below the limit");
        vg.Stock.Put(12,50,0);int kept=vg.Stock.Get(12);for(int i=0;i<20;i++){Work(vr);vr.Tick(vg);}
        Check(vg.Stock.Get(12)==kept,"nothing is vented while the input is missing");
        vg.Stock.Put(10,600,0);vg.SetCap(11,100);for(int i=0;i<20;i++){Work(vr);vr.Tick(vg);}
        Check(vg.Stock.Get(12)==kept && still.Loaded()==0,"nothing is vented once the main product is full");
        vg.SetCap(11,5000);vg.SetVent(11,true);vg.SetCap(12,0);for(int i=0;i<20;i++){Work(vr);vr.Tick(vg);}
        Check(vg.Stock.Get(12)<=2 && vg.Stock.Get(11)>600,"limit zero with venting discards the whole byproduct");
        vg=Fresh(1000);vr=new Router();Add(vr,Gear);vg.SetCap(3,5);vg.SetVent(3,true);vg.Stock.Put(3,500,0);vg.Stock.Put(2,50,0);
        for(int i=0;i<20;i++){Work(vr);vr.Tick(vg);}
        Check(vg.Stock.Get(3)==500 && vg.Stock.Get(2)==50,"single products are never vented");
        g.Stock.Put(1,30,0);for(int i=0;i<80;i++){Work(r);r.Tick(g);}
        Check(g.Orders.Count==0 && g.Stock.Get(4)>=10,"late material finishes the waiting order");
        g=Fresh(1000);r=new Router();Add(r,Ingot);Add(r,Gear);g.SetCap(2,0);g.SetCap(3,0);g.Stock.Put(1,100,0);
        g.Orders.Add(new Order{Item=3,Amount=20,Left=20});
        for(int i=0;i<6;i++){r.Tick(g);Work(r);}
        r.Tick(g);g.Stock.Take(2,1000,out inc);
        for(int i=0;i<80;i++){Work(r);r.Tick(g);}
        Check(g.Orders.Count==0,"taking an intermediate mid-order is made up");
        var loop=new Router();var lg=Fresh(1000);Add(loop,P(8,new[]{20},new[]{1},new[]{21},new[]{1}));Add(loop,P(9,new[]{21},new[]{1},new[]{20},new[]{1}));
        lg.Orders.Add(new Order{Item=20,Amount=5,Left=5});loop.Tick(lg);
        Check(lg.Orders.Count==1,"cyclic recipes terminate");

        // Spraying
        Sprayer.Cans=new[]{new Can{Item=93,Level=4,Uses=60},new Can{Item=91,Level=1,Uses=12}};
        var sg=Fresh(100000);var sr=new Router();var press=Add(sr,Motor);press.Coat=press.Productive=true;
        sg.Stock.Put(2,100,0);sg.Stock.Put(3,100,0);sg.Stock.Put(93,1,0);sr.Tick(sg);
        Check(press.Spray[0]==4*press.Served[0] && press.Spray[1]==4*press.Served[1] && sg.Stock.Get(93)==0 && sg.Sprayer.Left(93)==60-press.Served[0]-press.Served[1],"every ingredient is sprayed at the price of one use each");
        var sprayed=new MemoryStream();sg.SetSpray(4,false,true);sg.SetFuel(1114,3);sg.Write(new BinaryWriter(sprayed));sprayed.Position=0;var sq=Net.Read(new BinaryReader(sprayed));
        Check(sq.Sprayer.Left(93)==sg.Sprayer.Left(93) && !sq.Sprays(4,true) && sq.Sprays(5,true) && !sq.Sprays(5,false) && sq.Spray && sq.FuelOf(1114)==3 && sq.FuelOf(1120)==0,"opened proliferator and spray choices survive a reload");
        int before=sg.Sprayer.Left(93);press.Spray[0]=press.Spray[1]=press.Served[0]=press.Served[1]=0;sr.Tick(sg);
        Check(press.Served[0]>0 && press.Spray[0]==0 && sg.Sprayer.Left(93)==before,"a product switched off is made without spray");
        var coat=new Sprayer();var cv=new Vault{Limit=1000};cv.Put(91,1,0);int[] cn={10,5},ci={0,0};
        Check(coat.Coat(cv,cn,ci,2,null)==0 && ci[0]==0 && cv.Get(91)==1,"too little proliferator is not wasted on part of a batch");
        cv.Put(93,1,0);ci[0]=40;Check(coat.Coat(cv,cn,ci,2,null)==4 && ci[0]==40 && ci[1]==20 && coat.Left(93)==55 && cv.Get(91)==1,"goods that already carry spray are not paid for twice");
        Check(coat.Coat(cv,new[]{60},new[]{0},1,new Dictionary<int,int>{{91,1}})==0,"proliferator reserved by an order is left alone");
        Sprayer.Cans=new Can[0];

        // Limits of a pass
        g=Fresh(1000);r=new Router();var one=Add(r,Gear);g.Stock.Put(2,100,200);
        r.Tick(g);r.Tick(g);r.Tick(g);
        Check(one.Loaded()==one.Buffer && g.Stock.Get(2)==100-one.Buffer && one.Spray[0]==2*one.Buffer,"idle machine is topped up once and keeps its spray");
        g.Paused=true;Work(r);r.Tick(g);
        Check(one.Produced[0]==1 && g.Stock.Get(3)==0,"pause moves nothing");
        g.Paused=false;g.Stock.Limit=g.Stock.Used;r.Tick(g);
        Check(one.Produced[0]==0 || g.Stock.Used<=g.Stock.Limit,"full storage never overfills");
        g=Fresh(1000);r=new Router();var a=Add(r,Gear);var b=Add(r,Gear);int fa=0,fb=0;
        for(int i=0;i<200;i++){g.SetCap(3,Net.MaxCap);g.Stock.Put(2,1,0);r.Tick(g);fa+=a.Loaded();fb+=b.Loaded();Work(r);}
        Check(Math.Abs(fa-fb)<=4,"scarce input is shared between equal machines");
        Check(Machine.BufferFor(600000,10000,12)==4 && Machine.BufferFor(600000,40000,60)==10 && Machine.BufferFor(1,int.MaxValue,60)==60,"buffer follows machine speed");
        r.Measure(0);r.Note(3,100);r.Tick(g);r.Measure(3600);
        Check(r.Rate[3]>=100,"production rate per minute");

        // Capacity: what everything connected could make and use at full speed.
        g=Fresh(1000);r=new Router();
        var ore=new Pattern(1,new[]{1},new[]{1},new[]{2},new[]{1});var rich=new Pattern(2,new[]{2,1},new[]{3,1},new[]{3,4},new[]{2,1});
        r.Offer(new Machine{Recipe=ore,Served=new int[1],Spray=new int[1],Produced=new int[1],Pace=60});
        r.Offer(new Machine{Recipe=ore,Served=new int[1],Spray=new int[1],Produced=new int[1],Pace=60,Extra=15});
        r.Offer(new Machine{Recipe=rich,Served=new int[2],Spray=new int[2],Produced=new int[2],Pace=100,Coat=true,Productive=true});
        r.Source(1,true,500);r.Source(9,false,0,true);r.Use(9,5,77);r.Use(4,40,88);r.Use(8,1,88);
        var loads=r.Capacity(g);Func<int,Load> at=id=>loads.Find(x=>x.Item==id);
        Check(at(2).Make==135 && at(2).Use==300 && at(2).Short && at(2).Makers==2 && at(2).More==3,"capacity counts bonus output and the machines still missing");
        Check(at(1).Make==500 && at(1).Use==220 && !at(1).Short && at(1).Users[2]==120 && at(1).Users[3]==100,"capacity names every consumer");
        Check(at(3).Make==200 && at(4).Make==100 && at(4).Use==40 && at(9).Open && !at(9).Short && at(8).Short && at(8).More==0,"byproducts, station goods and goods nobody makes are told apart");
        Check(loads[0].Item==8 && loads[1].Item==2 && loads[loads.Count-1].Item==3,"worst shortage is listed first");
        Sprayer.Cans=new[]{new Can{Item=50,Level=4,Uses=50}};g.Stock.Put(50,1,0);loads=r.Capacity(g);
        Check(at(50).Use==8 && at(50).Short,"spraying counts as proliferator use");Sprayer.Cans=new Can[0];
        r.Measure(0);r.Deliver(2,5);r.Measure(700);loads=r.Capacity(g);bool heard=at(2).Open;r.Measure(1400);loads=r.Capacity(g);
        Check(heard && !at(2).Open && at(2).Short,"port deliveries count as outside supply until they stop");
        // Gaps are filled from the game's statistics, everything known stays as it is.
        r.ResetView();r.Offer(new Machine{Recipe=ore,Served=new int[1],Spray=new int[1],Produced=new int[1],Pace=60});
        r.Source(61,true,0,false,true);r.Source(62,true,30,false,true);r.Source(63,true,0,true);r.Use(62,90,5);r.Use(64,4,5);
        loads=r.Capacity(g,delegate(int item,bool make){return item==2 || item==64?999:make?120:70;});
        Check(at(61).Make==120 && at(61).MakeSeen && at(61).Use==70 && at(61).UseSeen && !at(61).Short,"a machine that reports nothing shows its measured rates");
        Check(at(62).Make==30 && !at(62).MakeSeen && at(62).Short && at(63).Make==120 && at(63).Use==0,"a reported rate wins over a measured one");
        Check(at(2).Make==60 && !at(2).MakeSeen && at(64).Make==0 && at(64).Short,"goods the network does not receive are not counted");
        Check(r.Capacity(g).Find(x=>x.Item==61).Make==0,"without statistics nothing is guessed");
        r.ResetView();Check(r.Capacity(g).Count==0,"capacity follows the current machines");

        // Coverage
        var zones=new List<Reach>{new Reach(0,200,0,40),new Reach(60,190,0,40)};
        Check(Reach.Covers(zones,30,197,0) && Reach.Covers(zones,95,175,0) && !Reach.Covers(zones,-41,196,0),"controller and access node coverage");
        // The far side of a standard planet, with the tallest machines, is about 420 m away.
        bool grows=true;for(int i=2;i<=4;i++)grows&=Net.Range[i]>Net.Range[i-1] && Net.NodeRange[i]>=Net.NodeRange[i-1];
        Check(grows && new Reach(0,210,0,Net.Range[4]).Holds(0,-210,0) && !new Reach(0,210,0,Net.Range[3]).Holds(0,-210,0),"coverage grows by tier and tier IV spans the planet");
        Check(new Spot(1,2,3).Near(1.1f,2,3) && !new Spot(1,2,3).Near(2,2,3),"stored choice follows the position, not a recycled id");

        // Labs
        g=Fresh(1000);g.Stock.Put(6001,3,6);
        int[] ids={6001,6002},points={10,10},served=new int[2],spray=new int[2];
        Check(LabFeed.Fill(g.Stock,ids,points,served,spray)==6002 && served[0]==3*3600 && spray[0]==6*3600 && served[1]==0,"research lab draws matrices and names the missing one");
        g.Stock.Put(6001,50,0);g.Stock.Put(6002,50,0);
        Check(LabFeed.Fill(g.Stock,ids,points,served,spray)==0 && served[0]==4*3600 && served[1]==4*3600,"research lab holds a small reserve");
        LabFeed.Fill(g.Stock,ids,points,served,spray,null,LabFeed.Hold*5);
        Check(served[0]==20*3600 && served[1]==20*3600,"an upgraded lab holds a reserve for its size");
        points[1]=0;served[1]=0;LabFeed.Fill(g.Stock,ids,points,served,spray);
        Check(served[1]==0,"unneeded matrices stay in the network");

        // Saves
        Check(Net.Step(400,1)==1000 && Net.Step(400,-1)==200 && Net.Step(0,-1)==0 && Net.Step(300,-1)==200 && Net.Step(100000,1)==100000,"limit ladder");
        var state=new Net{Home=101,DefaultCap=1000};state.Stock.Limit=500;state.Stock.Put(1,17,51);
        state.Nodes.Add(new Port{Planet=101,Id=2,Kind=Kind.Core,Tier=1,Proto=2201});
        state.Orders.Add(new Order{Item=12,Amount=5,Left=2});
        state.SetCap(12,0);state.SetCarry(13,200);state.SetCap(14,50);state.SetCap(14,-1);state.SetVent(15,true);state.SetVent(16,true);state.SetVent(16,false);
        state.Excluded[Net.Key(101,77)]=new Spot(1,2,3);state.Stations[Net.Key(102,8)]=new Spot(4,5,6);
        state.SetBurner(Net.Key(101,55),new Spot(7,8,9),1114);state.SetBurner(Net.Key(101,56),new Spot(7,8,9),1120);state.SetBurner(Net.Key(101,56),new Spot(7,8,9),0);
        Check(!state.CanRun,"unpowered core suspended");
        var stream=new MemoryStream(); state.Write(new BinaryWriter(stream)); stream.Position=0;
        var q=Net.Read(new BinaryReader(stream));
        Check(stream.Position==stream.Length && q.Stock.Get(1)==17 && q.Stock.Bonus(1)==51 && q.Orders[0].Left==2 && q.Nodes[0].Planet==101 && q.DefaultCap==1000,"save round trip");
        Check(q.CapOf(12)==0 && q.CarryOf(13)==200 && q.CapOf(13)==1000 && q.CapOf(14)==1000 && q.Rules.Count==3 && q.Vents(15) && !q.Vents(12) && q.CapOf(15)==1000 && q.Excluded[Net.Key(101,77)].Near(1,2,3) && q.Stations.ContainsKey(Net.Key(102,8)),"item rules and connection choices saved");
        Check(q.Burners.Count==1 && q.BurnerFuel(Net.Key(101,55),7,8,9)==1114 && q.BurnerFuel(Net.Key(101,55),1,8,9)==0 && q.Burners.Count==0,"fuel picked for a generator is saved and dropped with the building");
        // Format 6 is the same data without the list of generators at the end.
        state.Burners.Clear();stream=new MemoryStream();state.Write(new BinaryWriter(stream));
        var six=stream.ToArray();Array.Resize(ref six,six.Length-8);six[4]=6;var from6=new MemoryStream(six);var q6=Net.Read(new BinaryReader(from6));
        Check(from6.Position==six.Length && q6.Loaded==6 && q6.Burners.Count==0 && q6.Vents(15) && q6.Stock.Bonus(1)==51,"format 6 save opens with automatic fuel");
        // One network per planet until the link exists.
        var home=new Net{Home=101};home.Stock.Limit=1000;home.Stock.Put(1,500,100);home.SetCap(1,900);
        home.Nodes.Add(new Port{Kind=Kind.Core,Planet=101,Id=1,Proto=10940});home.Nodes.Add(new Port{Kind=Kind.Core,Planet=202,Id=5,Proto=10940});
        home.Nodes.Add(new Port{Kind=Kind.Drive,Planet=202,Id=6,Proto=10944});
        home.Excluded[Net.Key(202,9)]=new Spot(1,1,1);home.Excluded[Net.Key(101,9)]=new Spot(1,1,1);
        Check(!home.Sorted(false),"a second planet asks for its own network");
        home.Arrange(false);var far=home.For(202);
        Check(home.Sorted(false) && home.Others.Count==1 && far.Nodes.Count==2 && home.Nodes.Count==1 && far.Excluded.Count==1 && home.Excluded.Count==1 && home.Locate(202,6)!=null,"buildings on another planet move to their own network");
        Check(far.CapOf(1)==900 && far.Stock.Used==0 && home.Stock.Get(1)==500,"a new network copies the limits and leaves the stock at home");
        far.Stock.Limit=1000;far.Stock.Put(1,40,40);far.Stock.Put(7,3,0);far.SetCap(1,5);far.SetCap(7,60);
        far.Orders.Add(new Order{Item=7,Amount=9,Left=4});home.Orders.Add(new Order{Item=7,Amount=2,Left=1});
        stream=new MemoryStream();home.Write(new BinaryWriter(stream));stream.Position=0;var twin=Net.Read(new BinaryReader(stream));
        Check(stream.Position==stream.Length && twin.Others.Count==1 && twin.For(202).Stock.Get(1)==40 && twin.For(202).CapOf(1)==5 && twin.Stock.Get(1)==500 && twin.Loaded==8,"every planet's network is saved");
        // Goods taken by hand from far away go back there.
        var shelf=new Shelves(new List<Vault>{far.Stock,home.Stock});
        Check(shelf.Get(1)==540 && shelf.Take(1,100,out inc)==100 && inc==52 && far.Stock.Get(1)==0 && home.Stock.Get(1)==440,"manual supply draws on the nearest stock first");
        shelf.Return(1,80,40);Check(home.Stock.Get(1)==500 && far.Stock.Get(1)==20 && home.Stock.Bonus(1)+far.Stock.Bonus(1)==128,"unused goods return to the planet they came from");
        shelf.Take(1,30,out inc);shelf.Close(1);shelf.Return(1,5,0);
        Check(far.Stock.Get(1)==5 && home.Stock.Get(1)==490,"a closed loan owes nothing");
        home.Arrange(true);
        Check(home.Sorted(true) && home.Others.Count==0 && home.Nodes.Count==3 && home.Stock.Get(1)==495 && home.Stock.Get(7)==3 && home.CapOf(1)==900 && home.CapOf(7)==60 && home.Excluded.Count==2 && home.Orders.Count==1 && home.Orders[0].Left==5,"the link merges stock, orders and buildings, home limits win");
        home.Arrange(false);home.For(202).Nodes.Clear();
        Check(!home.Sorted(false),"an abandoned empty network is noticed");home.Arrange(false);
        Check(home.Others.Count==0 && home.Stock.Get(1)==495 && home.Open(303)!=home,"an abandoned empty network disappears");
        var idle=new Net();Check(idle.Open(5)==idle && idle.Home==5 && idle.Open(6)==idle && idle.Home==6,"an unused main network belongs to the first planet built on");
        // The same state as 0.4 and 0.5 wrote it: no venting flag per item.
        var four=new MemoryStream();var f4=new BinaryWriter(four);f4.Write(0x41455357);f4.Write(4);f4.Write(101);f4.Write(false);
        f4.Write(1);f4.Write(1120);f4.Write(30);f4.Write(0);f4.Write(0);f4.Write(0);f4.Write(1000);
        f4.Write(2);f4.Write(1120);f4.Write(200);f4.Write(0);f4.Write(1114);f4.Write(-1);f4.Write(50);f4.Write(0);f4.Write(0);
        four.Position=0;var q4=Net.Read(new BinaryReader(four));
        Check(four.Position==four.Length && q4.Loaded==4 && q4.CapOf(1120)==200 && q4.CarryOf(1114)==50 && !q4.Vents(1120) && q4.Stock.Get(1120)==30,"format 4 save opens with venting off");
        Check(q4.Spray && q4.Sprays(5,true),"older saves start with spraying allowed");
        bool rejected=false;
        try {Net.Read(new BinaryReader(new MemoryStream(new byte[128])));} catch(InvalidDataException){rejected=true;}
        Check(rejected,"bad save fails closed");
        var old=new MemoryStream();var w=new BinaryWriter(old);
        w.Write(0x41455357);w.Write(3);w.Write(101);w.Write(false);
        w.Write(1);w.Write(1101);w.Write(26);w.Write(23);w.Write(1);
        new Port{Kind=Kind.Craft,Planet=101,Id=9,Proto=2303,Target=250,Bound=5,Pending=5}.Save(w);w.Write(0);w.Write(0);
        w.Write(2);
        w.Write(1201);w.Write(40);w.Write(1);w.Write(8);w.Write(2);w.Write(5);w.Write(0);w.Write(6);w.Write(12);
        w.Write(1301);w.Write(7);w.Write(0);w.Write(0);w.Write(0);
        old.Position=0;q=Net.Read(new BinaryReader(old));
        Check(old.Position==old.Length && q.Loaded==3 && q.Orders.Count==2 && q.Orders[0].Left==40 && q.Orders[1].Item==1301 && q.Nodes[0].Target==250 && q.Stock.Bonus(1101)==23 && q.DefaultCap==400,"0.3 save with planned jobs opens as orders");
        Outside();
        Console.WriteLine(n+" checks passed");
    }
}
