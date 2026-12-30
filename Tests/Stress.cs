using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using AE;
class Stress {
    static int n=0;
    static void Verify(bool b,string text){
        if(!b)throw new Exception(text);
        Console.WriteLine("OK "+text);n++;
    }
    static Machine Add(Router router, Pattern q) {
        var m=new Machine{Recipe=q,Served=new int[q.In.Length],Spray=new int[q.In.Length],Produced=new int[q.Out.Length]};
        router.Offer(m);return m;
    }
    static int calls;
    static void Finish(Machine m){
        if(m.Loaded()<1)return;
        for(int i=0;i<m.Served.Length;i++){int have=m.Served[i];m.Served[i]-=m.Recipe.Need[i];m.Spray[i]=(int)((long)m.Spray[i]*m.Served[i]/have);}
        for(int i=0;i<m.Produced.Length;i++)m.Produced[i]+=m.Recipe.Yield[i];calls++;
    }
    static Net Reload(Net net) {
        var s=new MemoryStream();net.Write(new BinaryWriter(s));s.Position=0;
        var g=Net.Read(new BinaryReader(s));g.Cores=net.Cores;g.Stock.Limit=net.Stock.Limit;return g;
    }
    public static void Main(){
        var r=new Router();var net=new Net{Cores=1};net.Stock.Limit=4096;
        var pat=new Pattern(200,new[]{1},new[]{2},new[]{2,3},new[]{3,1});
        for(int i=0;i<8;i++)Add(r,pat);
        net.SetCap(2,0);net.SetCap(3,Net.MaxCap);net.SetCap(3,0);net.SetCap(3,2000);
        net.SetCap(2,0);net.Stock.Put(1,2000,1200);
        // Byproduct limit alone also keeps the recipe running, so pin it with an order.
        net.SetCap(3,334);
        net.Orders.Add(new Order{Item=2,Amount=1000,Left=1000});
        for(int t=0;t<500 && net.Orders.Count>0;t++){
            r.Tick(net);if(t%13==0)net=Reload(net);
            foreach(var m in r.Machines)Finish(m);
            if(t%17==0)net=Reload(net);
        }
        for(int t=0;t<20;t++){foreach(var m in r.Machines)Finish(m);r.Tick(net);}
        int inside=0;foreach(var m in r.Machines)inside+=m.Served[0];
        Verify(net.Orders.Count==0 && calls==334 && net.Stock.Get(2)==1002 && net.Stock.Get(3)==334 && net.Stock.Get(1)+inside==1332,"1000-unit order with co-products, rounded batches and reloads");
        r=new Router();net=new Net{Cores=1};net.Stock.Limit=2;
        var machine=Add(r,pat);net.Stock.Put(1,2,0);
        r.Tick(net);Finish(machine);r.Tick(net);
        Verify(net.Stock.Get(2)==2 && machine.Produced[0]==1 && machine.Produced[1]==1,"blocked output stays in processor");
        int bonus;net.Stock.Take(2,2,out bonus);r.Tick(net);
        Verify(net.Stock.Get(2)==1 && net.Stock.Get(3)==1,"blocked output resumes");
        var vault=net.Stock;vault.Limit=4096;
        int total=0,points=0;
        var random=new Random(1206);
        for(int i=0;i<50000;i++){
            int amount=random.Next(0,100);
            if(random.Next(2)==0){int inc=random.Next(0,5);int moved=vault.Put(8,amount,amount*inc);points+=inc*moved;total+=moved;}
            else {total-=vault.Take(8,amount,out bonus);points-=bonus;}
            if(vault.Used!=total+2 || points!=vault.Bonus(8) || total!=vault.Get(8))throw new Exception("ledger mismatch");
        }
        Verify(true,"50000 randomized inventory operations conserve counts and spray");
        // A random factory may only turn inputs into outputs, never create goods.
        r=new Router();net=new Net{Cores=1,DefaultCap=100};net.Stock.Limit=100000;
        for(int i=0;i<60;i++)Add(r,new Pattern(300+i%12,new[]{100+i%12},new[]{1+i%3},new[]{101+i%12},new[]{1+i%3}));
        net.Stock.Put(100,5000,0);
        long worth=0;int peak=0;
        for(int t=0;t<3000;t++){
            r.Tick(net);if(t%97==0)net=Reload(net);
            foreach(var m in r.Machines)if(random.Next(3)>0)Finish(m);
            if(t%50==0){net.Stock.Take(105,30,out bonus);worth+=0;net.Stock.Put(100,30,0);}
            for(int id=101;id<=112;id++)peak=Math.Max(peak,net.Stock.Get(id));
            long now=net.Stock.Used;foreach(var m in r.Machines){now+=m.Served[0];now+=m.Produced[0];}
            if(t%50==0)worth=now;else if(now!=worth)throw new Exception("goods created or lost at "+t);
        }
        Verify(peak<=103,"random twelve-stage factory conserves goods and respects limits");
        net=new Net{Cores=1};net.Stock.Limit=100;net.Stock.Put(5,50,3);net.Nodes.Add(new Port{Id=1,Planet=1,Kind=Kind.Node});
        net.Orders.Add(new Order{Item=2,Amount=2,Left=1});net.SetCap(9,3);net.SetCarry(4,9);
        net.Excluded[Net.Key(1,4)]=new Spot(1,1,1);net.Stations[Net.Key(1,5)]=new Spot(1,1,1);
        var blob=new MemoryStream();net.Write(new BinaryWriter(blob));
        int caught=0;
        for(int i=0;i<blob.Length;i++)try{Net.Read(new BinaryReader(new MemoryStream(blob.ToArray(),0,i)));}catch(IOException){caught++;}
        Verify(caught==(int)blob.Length,"all truncated saves rejected");
        r=new Router();net=new Net{Cores=1,DefaultCap=200000};net.Stock.Limit=10000000;
        for(int i=0;i<4000;i++)Add(r,new Pattern(500+i%40,new[]{200+i%40,900},new[]{1,1},new[]{201+i%40},new[]{1}));
        net.Stock.Put(200,1000000,0);net.Stock.Put(900,5000000,0);
        for(int i=0;i<20;i++)net.Orders.Add(new Order{Item=221+i,Amount=5000,Left=5000});
        var sw=Stopwatch.StartNew();
        for(int t=0;t<1000;t++){foreach(var m in r.Machines)Finish(m);r.Tick(net);}
        sw.Stop();double ms=sw.Elapsed.TotalMilliseconds/1000;
        Verify(ms<8,"4000 machines with 20 orders stay inside a frame budget");
        // Same load with a byproduct on every machine, without and with venting.
        var cost=new double[2];
        for(int mode=0;mode<2;mode++){
            r=new Router();net=new Net{Cores=1,DefaultCap=200000};net.Stock.Limit=100000000;
            for(int i=0;i<4000;i++)Add(r,new Pattern(500+i%40,new[]{200+i%40,900},new[]{1,1},new[]{201+i%40,300+i%40},new[]{1,1}));
            net.Stock.Put(200,1000000,0);net.Stock.Put(900,50000000,0);
            for(int i=0;i<40;i++){net.SetCap(300+i,mode==0?Net.MaxCap:50);net.SetVent(300+i,mode==1);}
            sw=Stopwatch.StartNew();
            for(int t=0;t<1000;t++){foreach(var m in r.Machines)Finish(m);r.Tick(net);}
            cost[mode]=sw.Elapsed.TotalMilliseconds/1000;
        }
        Verify(cost[1]<8,"4000 venting machines stay inside a frame budget");
        Console.WriteLine("Byproducts on every machine: "+cost[0].ToString("F3")+" ms per pass without venting, "+cost[1].ToString("F3")+" ms with venting.");
        Console.WriteLine("Flow only, 4000 machines, 40-stage chain, average "+ms.ToString("F3")+" ms per pass. Excludes Unity, actual factory lookup and rendering.");
        Console.WriteLine(n+" additional checks passed.");
    }
}
