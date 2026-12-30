using System;
namespace AE {
    // Accent colours of the ten buildings and their moving light parts. The housings are in Artwork.cs.
    public sealed partial class Shape {
        public static readonly int[] Trim={0x51edcf,0x51b8ff,0xbe90ff,0xffbf59,0xfe7555,0x83e08b};
        public static int Accent(int idx){return Trim[idx<8?idx%4:idx-4];}
        public static Shape Moving(int model){
            var g=new Shape();
            if(model==0 || model==2){
                double h=model==0?.80:1.16;
                for(int j=0;j<3;j++){
                    double start=j*Tau/3;
                    g.Band(3,h,.065,.615,.621,.066,7,start,1.54);
                    g.Block(4,.55,h+.073,0,.12,.09,.146,start);
                }
            }else if(model==1){
                for(int s=-1;s<=1;s+=2)g.Block(3,0,0,s*.66,1.16,.035,.02);
            }else{
                g.Block(3,0,0,0,.78,.03,.05);
            }
            return g;
        }
    }
}
