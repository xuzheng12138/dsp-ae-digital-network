using System;
using System.Collections.Generic;
namespace AE {
    // Local Y is the outward surface normal. Palette 3 is the animated status lamp.
    public struct Pt {
        public float x,y,z;
        public Pt(double a,double b,double c){x=(float)a;y=(float)b;z=(float)c;}
    }
    public sealed partial class Shape {
        public readonly List<Pt> V=new List<Pt>();
        public readonly List<int>[] F={new List<int>(),new List<int>(),new List<int>(),new List<int>(),new List<int>()};
        const double Tau=2*Math.PI;
        void Face(int color,Pt a,Pt b,Pt c,Pt d) {
            var f=F[color];int i=V.Count;
            V.Add(a);V.Add(b);V.Add(c);V.Add(d);
            f.Add(i);f.Add(i+1);f.Add(i+2);f.Add(i);f.Add(i+2);f.Add(i+3);
        }
        static Pt At(double a,double r,double y){return new Pt(Math.Cos(a)*r,y,Math.Sin(a)*r);}
        void Block(int color,double x,double y,double z,double w,double h,double d,double turn=0) {
            var p=new Pt[8];
            for(int i=0;i<8;i++){
                double u=x+((i%4==1||i%4==2)?w:-w)*.5,v=z+((i%4>=2)?d:-d)*.5;
                p[i]=new Pt(u*Math.Cos(turn)-v*Math.Sin(turn),y+(i<4?-h:h)*.5,u*Math.Sin(turn)+v*Math.Cos(turn));
            }
            Face(color,p[0],p[1],p[2],p[3]); Face(color,p[7],p[6],p[5],p[4]);
            for(int i=0;i<4;i++){int j=(i+1)%4;Face(color,p[i],p[i+4],p[j+4],p[j]);}
        }
        void Band(int c,double y,double h,double a,double b,double wall,int n=16,double start=0,double length=Tau){
            double ia=Math.Max(.002,a-wall),ib=Math.Max(.002,b-wall);
            for(int i=0;i<n;i++){
                double u=start+length*i/n,v=start+length*(i+1)/n;
                Pt p=At(u,a,y),q=At(v,a,y),r=At(u,b,y+h),s=At(v,b,y+h),
                   l=At(u,ia,y),m=At(v,ia,y),j=At(u,ib,y+h),k=At(v,ib,y+h);
                Face(c,p,r,s,q);Face(c,m,k,j,l);Face(c,r,j,k,s);Face(c,p,q,m,l);
                if(length<Tau && i==0)Face(c,p,l,j,r);
                if(length<Tau && i==n-1)Face(c,q,s,k,m);
            }
        }
        public static Shape Build(int type,bool mover) {
            var m=new Shape();
            if(type==0){
                if(mover){
                    m.Band(3,.85,.35,.04,.30,.28,6);
                    m.Band(3,1.20,.35,.30,.04,.28,6);
                    m.Band(4,1.17,.07,.33,.33,.04,6);
                    for(int i=0;i<3;i++){
                        m.Band(2,1.03,.085,.64,.68,.065,6,i*Tau/3,1.52);
                        m.Band(3,1.14,.035,.68,.67,.07,6,i*Tau/3,1.52);
                    }
                }else{
                    m.Band(0,0,.20,.70,.62,.65,8);m.Band(1,.2,.15,.60,.48,.56,8);
                    m.Band(3,.33,.065,.50,.50,.2);m.Band(0,.395,.12,.54,.56,.53);
                    m.Band(2,.515,.075,.55,.48,.1);
                    for(int i=0;i<4;i++){
                        double a=i*Tau/4+Tau/8;
                        m.Block(1,.51,.61,0,.21,.64,.19,a);
                        m.Block(4,.60,.62,0,.05,.27,.10,a);
                        m.Block(0,.51,1.29,0,.12,.85,.14,a);
                        m.Block(3,.56,1.34,0,.04,.56,.065,a);
                    }
                    m.Band(1,1.69,.11,.62,.56,.17,8);m.Band(3,1.8,.04,.56,.55,.1,8);
                    m.Band(0,1.84,.1,.55,.38,.16,8);
                }
            }else if(type==1){
                if(mover){
                    for(int i=0;i<4;i++)for(int s=-1;s<=1;s+=2)
                        m.Block(3,-.40+i*.26,0,.42*s,.19,.022,.033);
                }else{
                    m.Block(0,0,.55,0,1.35,1.08,.72);
                    for(int i=-1;i<=1;i+=2){
                        m.Block(1,0,.56+.54*i,0,1.51,.095,.88);
                        m.Block(4,.66*i,.56,0,.116,1,.80);
                        m.Block(2,.72*i,.56,0,.04,.54,.42);
                        for(int j=0;j<4;j++){
                            double y=.188+j*.238;
                            m.Block(1,0,y,.375*i,1.16,.175,.092);
                            m.Block(0,-.10,y,.422*i,.77,.09,.04);
                            m.Block(3,.46,y,.433*i,.105,.064,.024);
                        }
                    }
                    m.Block(2,0,1.16,0,.76,.044,.41);
                    for(int i=-2;i<=2;i++)m.Block(0,.11*i,1.19,0,.05,.044,.28);
                }
            }else{
                if(mover){
                    for(int i=0;i<3;i++){
                        m.Band(3,.43,.086,.45,.43,.095,5,i*Tau/3,1.44);
                        m.Block(4,.36,.525,0,.13,.055,.095,i*Tau/3);
                    }
                }else{
                    m.Band(0,0,.23,.57,.49,.57,8);m.Band(2,.23,.13,.48,.53,.49,8);
                    m.Band(1,.36,.065,.54,.55,.18,8);m.Band(3,.39,.13,.18,.115,.18,6);
                    for(int i=0;i<4;i++){
                        double a=i*Tau/4;
                        m.Block(4,.52,.25,0,.145,.36,.17,a);
                        m.Block(3,.60,.27,0,.025,.13,.072,a);
                    }
                }
            }
            return m;
        }
    }
}
