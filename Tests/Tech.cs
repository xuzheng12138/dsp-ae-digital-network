using System;
using System.Collections.Generic;
using System.IO;
using AE;
class TechChecks {
    static int passed=0;
    static void Test(bool ok,string what){if(!ok)throw new Exception(what);Console.WriteLine("OK "+what);passed++;}
    static bool Equal(int[] a, int[] b){return string.Join(",",a)==string.Join(",",b);}
    public static void Main(){
        var tree=Research.All;
        var cells=new HashSet<int>();var ids=new HashSet<int>();
        int roots=0;
        foreach(var t in tree){
            if(t.Parent<0)roots++;
            else if(!ids.Contains(t.Parent) || Research.Get(t.Parent).Column>=t.Column || Research.Get(t.Parent).Colors>t.Colors)throw new Exception("Invalid parent");
            if(!cells.Add(t.Row*10+t.Column) || !ids.Add(t.Id) || t.Id<1000 || t.Id>=2000 || t.Colors<1 || t.Colors>5 || t.Hash*10!=3600L*t.Price)throw new Exception(t.Title);
        }
        Test(ids.Count==12 && roots==1,"12 unique native tech ids, one root, acyclic edges and correct matrix amounts");
        Test(Research.Collision(new[]{1918,1971,1979,1850,1999})==0 && Research.Collision(new[]{tree[1].Id})==tree[1].Id,"id conflict check");
        Test(Research.For(Kind.Core,1,false)==Research.Start && Research.For(Kind.Drive,1,false)==Research.Start,"basic storage online after first tech");
        Test(Research.For(Kind.Core,1,true)==Research.Remote && Research.For(Kind.Craft,1,false)!=Research.For(Kind.Lab,1,false),"remote and production gates");
        for(int tier=2;tier<=4;tier++){
            var a=Research.Get(Research.For(Kind.Core,tier,false));var b=Research.Get(Research.For(Kind.Drive,tier,false));
            Test(a.Id!=b.Id && a.Colors>=tier && b.Colors>=tier,"separate core and disk level "+tier);
        }
        Test(Research.For(Kind.Import,1,false)!=Research.Start,"powered miner interface requires research");
        bool early=Research.Get(Research.For(Kind.Exchange,1,false)).Colors==1;
        foreach(Kind type in new[]{Kind.Import,Kind.Craft,Kind.Lab,Kind.Station})
            for(int id=Research.Gate(type);id>=0;id=Research.Get(id).Parent)early&=Research.Get(id).Colors==1;
        early&=Research.Get(Research.Restock).Colors==1;
        Test(early && Research.Gate(Kind.Lab)==Research.Pattern && Research.Get(Research.Gate(Kind.Research)).Colors==2,"matrix production and belt output need blue matrices only, research supply also red");
        Test(Research.Get(Research.Core3).Colors==3 && Net.SprayTier==3,"automatic spraying is available before purple matrices");
        bool hardware=true;
        foreach(Kind type in new[]{Kind.Core,Kind.Drive})for(int k=1;k<=4;k++){
            var cost=Costs.For(type,k,true);for(int j=0;j<cost.Length;j+=2)if(cost[j]>=6001 && cost[j]<=6006)hardware=false;
        }
        Test(hardware,"no double charging of science matrices");
        var old=new MemoryStream();var w=new BinaryWriter(old);
        w.Write(0x41455357);w.Write(1);w.Write(101);w.Write(false);
        w.Write(1);w.Write(1101);w.Write(26);w.Write(23);
        w.Write(1);w.Write((int)Kind.Core);w.Write(101);w.Write(7);w.Write(2202);w.Write(2);
        for(int i=0;i<8;i++)w.Write(0);
        w.Write(1);w.Write(1201);w.Write(4);w.Write(0);w.Write(0);w.Write(0);
        old.Position=0;var net=Net.Read(new BinaryReader(old));
        var p=net.Nodes[0];
        Test(p.LegacyTier==2 && p.Tier==2 && net.Stock.Get(1101)==26 && net.Stock.Bonus(1101)==23 && net.Orders[0].Item==1201 && net.Orders[0].Left==4,"0.1 network / active tier / inventory / pending job preserved");
        p.Tier=3;
        var updated=new MemoryStream();net.Write(new BinaryWriter(updated));updated.Position=0;
        p=Net.Read(new BinaryReader(updated)).Nodes[0];
        Test(Equal(Costs.Refund(p,2),new[]{6001,30,6002,20,1203,8,1301,20}) && Equal(Costs.Refund(p,3),Costs.For(Kind.Core,3,false)),"mixed legacy and current upgrade refunds");
        Test(Equal(Costs.Refund(new Port{Kind=Kind.Core,Tier=4},4),Costs.For(Kind.Core,4,false)),"research matrices never refunded as materials");
        Console.WriteLine(passed+" tech checks passed.");
    }
}
