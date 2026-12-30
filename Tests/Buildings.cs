using System;
using System.IO;
using System.Collections.Generic;
using AE;
class BuildingsTest {
    static void Verify(bool ok,string s){if(!ok)throw new Exception(s);Console.WriteLine("OK "+s);}
    static void Main(){
        Verify(Costs.For(Kind.Drive,1,false)[1]==2,"cheaper first disk");
        for(int i=1;i<=4;i++){
            var old=Costs.Refund(new Port{Kind=Kind.Drive,Tier=i,PreviousTier=i},i);
            var now=Costs.For(Kind.Drive,i,false);
            Verify(old.Length==now.Length && old[1]==now[1]*2 && old[3]==now[3]*2,"old disk "+i+" receipt and new half price");
        }
        var items=new HashSet<int>();var models=new HashSet<int>();var recipes=new HashSet<int>();
        foreach(var d in Devices.All){
            if(!items.Add(d.Item)|| !models.Add(d.Model) || !recipes.Add(d.Recipe)||d.Item>=12000||d.Model>=748||d.Recipe>=500)throw new Exception("ID bounds");
            var bill=d.Materials();
            if(d.Level>1 && (bill[0]!=d.Item-1 || bill[1]!=1))throw new Exception("prior machine missing");
            if(Research.Get(d.Gate).Id!=d.Gate || bill.Length<2 || bill.Length%2!=0)throw new Exception("tech or price");
            if(!Devices.IsUnit(d.Item) || Devices.ByItem(d.Item)!=d)throw new Exception("registration");
            if(Devices.Allow(false,false) || !Devices.Allow(true,false) || !Devices.Allow(false,true))throw new Exception("mode protection");
        }
        Verify(items.Count==10,"ten native devices, sandbox and normal progression");
        foreach(var k in Devices.Sockets){
            int id=Devices.Chip(k);if(!items.Add(id)||Devices.IsUnit(id)||Costs.For(k,1,false).Length!=6)throw new Exception("card collision");
        }
        Verify(items.Count==13,"three distinct interface parts");
        Verify(Shape.Moving(2).V.Count>8,"animated CPU meshes");
        Body[] bodies;using(var file=File.OpenRead("assets/bodies.bin"))bodies=Body.Read(file);
        var faces=new int[10];
        for(int k=0;k<10;k++){
            var body=bodies[k];var seen=new HashSet<int>();faces[k]=body.Index.Length/3;
            float top=-9,low=9;
            foreach(int i in body.Index){
                if(i>=body.Vertices)throw new Exception("bad triangle");
                float x=body.Points[i*8],y=body.Points[i*8+1],z=body.Points[i*8+2];seen.Add(i);top=Math.Max(top,y);low=Math.Min(low,y);
                float nx=body.Points[i*8+3],ny=body.Points[i*8+4],nz=body.Points[i*8+5];
                if(Math.Abs(nx*nx+ny*ny+nz*nz-1)>.02)throw new Exception("bad normal "+k);
                if(Math.Abs(x)>1.35 || Math.Abs(z)>1.35 || y<-.3 || y>3.2)throw new Exception("bad bounds "+k+" "+x+" "+y+" "+z);
            }
            if(seen.Count!=body.Vertices)throw new Exception("unused vertices");
            if(low>-.1 || top<2)throw new Exception("skirt or height "+k+" "+low+" "+top);
            if(body.Lit<36)throw new Exception("no lamps "+k);
            if(faces[k]>9000)throw new Exception("too many faces "+faces[k]);
        }
        string sum="";foreach(int n in faces)sum+=" "+n;
        Verify(true,"ten building meshes within the plot, skirt below ground, lamps marked, triangles"+sum);
        for(int k=1;k<4;k++)if(faces[k]<=faces[k-1] || faces[4+k]<=faces[3+k])throw new Exception("tiers look alike");
        Verify(true,"every tier carries more rings or cartridges than the one before");
        var g=new Net();g.Stock.Limit=4096;g.Stock.Put(1101,789,456);
        var b=new Port{Id=7,Proto=Devices.All[8].Item,Kind=Devices.All[8].Kind,Planet=101,Tier=1};g.Nodes.Add(b);
        var s=new MemoryStream();g.Write(new BinaryWriter(s));s.Position=0;
        var r=Net.Read(new BinaryReader(s));
        Verify(r.Stock.Get(1101)==789 && r.Stock.Bonus(1101)==456 && r.Nodes[0].Proto==b.Proto,"machine and inventory saved");
        var v=new MemoryStream();var w=new BinaryWriter(v);
        w.Write(0x41455357);w.Write(2);w.Write(101);w.Write(false);w.Write(0);w.Write(1);
        var previous=new Port{Id=4,Proto=2101,Tier=2,Kind=Kind.Drive,Planet=101};
        previous.Save(w);w.Write(0);w.Write(0);v.Position=0;
        var load=Net.Read(new BinaryReader(v)).Nodes[0];
        Verify(load.PreviousTier==2 && Costs.Refund(load,2)[1]==12 && Costs.Refund(load,3)[1]==8,"0.2 tier costs preserved on 0.3 upgrade");
        Verify(Devices.NextSlot(new HashSet<int>{212,211},2)==210,"free slot without replacing an existing button");
    }
}
