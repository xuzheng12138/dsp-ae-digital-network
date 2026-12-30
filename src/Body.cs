using System;
using System.IO;

namespace AE {
    // Meshes and maps made outside the game (see docs/ARCHITECTURE.md, "Models").
    // Stream: "AEM1", count, then per building: texture set, vertices (position, normal, uv), indices, number of lit indices at the end.
    public sealed class Body {
        public const int Count=10;
        public int Set,Lit;
        public float[] Points;public int[] Index;
        public int Vertices{get{return Points.Length/8;}}
        public static Body[] Read(Stream s){
            var r=new BinaryReader(s);
            if(r.ReadInt32()!=0x314D4541 || r.ReadInt32()!=Count)throw new InvalidDataException("AE model file");
            var all=new Body[Count];
            for(int i=0;i<Count;i++){
                var b=all[i]=new Body();b.Set=r.ReadInt32();
                int n=r.ReadInt32();if(n<3 || n>60000)throw new InvalidDataException("AE model size");
                b.Points=new float[n*8];for(int k=0;k<b.Points.Length;k++)b.Points[k]=r.ReadSingle();
                n=r.ReadInt32();if(n<3 || n%3!=0 || n>180000)throw new InvalidDataException("AE model faces");
                b.Lit=r.ReadInt32();if(b.Lit<0 || b.Lit>n || b.Lit%3!=0)throw new InvalidDataException("AE model lamps");
                b.Index=new int[n];for(int k=0;k<n;k++)b.Index[k]=r.ReadUInt16();
            }
            return all;
        }
    }
}
