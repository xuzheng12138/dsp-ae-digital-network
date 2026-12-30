using System;

namespace AE {
    // Thin circle on the planet surface where a coverage sphere meets the ground.
    public static class RingShape {
        public const int Segments=96;
        // Returns the inner and outer edge points alternately, in planet space.
        public static float[] Points(float x,float y,float z,float range,float ground,float width){
            double len=Math.Sqrt(x*x+y*y+z*z);if(len<1)len=1;
            double nx=x/len,ny=y/len,nz=z/len;
            // Any axis not parallel to the normal gives a stable tangent frame.
            double ax=Math.Abs(ny)<.9?0:1,ay=Math.Abs(ny)<.9?1:0;
            double ux=ay*nz,uy=-ax*nz,uz=ax*ny-ay*nx;
            double ul=Math.Sqrt(ux*ux+uy*uy+uz*uz);ux/=ul;uy/=ul;uz/=ul;
            double vx=ny*uz-nz*uy,vy=nz*ux-nx*uz,vz=nx*uy-ny*ux;
            var p=new float[Segments*6];
            for(int e=0;e<2;e++){
                double chord=Math.Max(.1,range-(e==0?width:0));
                double cos=Math.Max(-1,Math.Min(1,(len*len+ground*ground-chord*chord)/(2*len*ground)));
                double a=Math.Acos(cos),s=Math.Sin(a)*ground,c=cos*ground;
                for(int i=0;i<Segments;i++){
                    double t=Math.PI*2*i/Segments,ct=Math.Cos(t)*s,st=Math.Sin(t)*s;int k=i*6+e*3;
                    p[k]=(float)(nx*c+ux*ct+vx*st);p[k+1]=(float)(ny*c+uy*ct+vy*st);p[k+2]=(float)(nz*c+uz*ct+vz*st);
                }
            }
            return p;
        }
    }
}
