using System;
using System.Collections.Generic;
using AE;
class AppearanceTest {
    static void Verify(bool b,string label){
        if(!b)throw new Exception(label);
        Console.WriteLine("OK "+label);
    }
    static void Main(){
        foreach(float pitch in new[]{44f,52f,60f,72f})foreach(float h in new[]{42f,52f,60f})foreach(float title in new[]{0f,108f,158f}){
            var row=new StripLayout(pitch,h,title);
            var indices=new HashSet<int>();
            for(int i=0;i<10;i++){
                int j=StripLayout.Order[i];indices.Add(j);
                float x=row.Offset(i);
                if(Math.Abs(x)-pitch*.5f<Math.Max(title,108)/2+5)throw new Exception("title overlap");
                if(i>0 && x-row.Offset(i-1)<pitch-.01f)throw new Exception("row collision");
                if(row.Lift-h<7.99f)throw new Exception("underlying button overlap");
            }
            if(indices.Count!=10)throw new Exception("keys");
        }
        Verify(true,"ten buttons clear the mode text and stock row across 36 layouts");
        var measured=new StripLayout(52,52,108);
        Verify(measured.Offset(4)+26<=-60 && measured.Offset(5)-26>=60 && measured.Lift>=60,"1920x1080 sample clearance");
        foreach(var c in new[]{new[]{0f,200f,0f},new[]{120f,-90f,132f},new[]{0f,0f,-200f}}){
            var ring=RingShape.Points(c[0],c[1],c[2],40,201.2f,.45f);
            for(int i=0;i<ring.Length;i+=3){
                double dx=ring[i]-c[0],dy=ring[i+1]-c[1],dz=ring[i+2]-c[2],d=Math.Sqrt(dx*dx+dy*dy+dz*dz);
                double h=Math.Sqrt(ring[i]*ring[i]+ring[i+1]*ring[i+1]+ring[i+2]*ring[i+2]);
                if(d<39.4||d>40.05||Math.Abs(h-201.2)>.01)throw new Exception("range ring "+d+" "+h);
            }
        }
        Verify(true,"range ring follows the surface at the coverage distance");
    }
}
