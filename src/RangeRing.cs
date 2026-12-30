using System;
using System.Collections.Generic;
using UnityEngine;

namespace AE {
    public sealed partial class Plugin {
        readonly Dictionary<long,Mesh> rings=new Dictionary<long,Mesh>();
        void ClearRings(){foreach(var m in rings.Values)if(m!=null)Destroy(m);rings.Clear();}
        static Mesh Ring(Reach zone,float ground){
            var p=RingShape.Points(zone.X,zone.Y,zone.Z,zone.Radius,ground,.45f);
            int n=RingShape.Segments;
            var v=new Vector3[n*2];var t=new int[n*12];
            for(int i=0;i<v.Length;i++)v[i]=new Vector3(p[i*3],p[i*3+1],p[i*3+2]);
            for(int i=0;i<n;i++){
                int a=i*2,b=a+1,c=(i*2+2)%(n*2),d=c+1,k=i*12;
                // Both windings, the camera can be on either side of a slope.
                t[k]=a;t[k+1]=b;t[k+2]=c;t[k+3]=c;t[k+4]=b;t[k+5]=d;
                t[k+6]=a;t[k+7]=c;t[k+8]=b;t[k+9]=c;t[k+10]=d;t[k+11]=b;
            }
            var m=new Mesh();m.name="AE_Range";m.hideFlags=HideFlags.HideAndDontSave;
            m.vertices=v;m.triangles=t;m.RecalculateNormals();m.RecalculateBounds();return m;
        }
        void DrawRanges(PlanetFactory f,Camera cam){
            World w;
            if(!ranges.Value || !worlds.TryGetValue(f.planetId,out w)){if(rings.Count>0)ClearRings();return;}
            var player=GameMain.mainPlayer;var held=Devices.ByItem(player.inhandItemId);
            bool show=held!=null && (held.Kind==Kind.Core || held.Kind==Kind.Node);
            var a=player.controller==null?null:player.controller.actionInspect;
            if(!show && a!=null && a.inspectType==EObjectType.Entity && a.inspectId>0){
                var p=main.Locate(f.planetId,a.inspectId);
                show=p!=null && (p.Kind==Kind.Core || p.Kind==Kind.Node);
            }
            if(!show){if(rings.Count>0)ClearRings();return;}
            // A global controller has no edge to draw.
            if(w.Zones.Count>0 && w.Zones[0].Radius>=Net.Global){if(rings.Count>0)ClearRings();return;}
            foreach(var z in w.Zones){
                long key;unchecked{key=((long)z.X.GetHashCode()<<32)^((long)z.Y.GetHashCode()<<16)^z.Z.GetHashCode()^(long)z.Radius;}
                Mesh m;
                if(!rings.TryGetValue(key,out m)){m=Ring(z,f.planet.realRadius+1.2f);rings.Add(key,m);}
                Graphics.DrawMesh(m,Matrix4x4.identity,palette[6],0,cam,0,null,false,false);
            }
        }
    }
}
