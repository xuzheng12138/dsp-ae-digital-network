using UnityEngine;
namespace AE {
    internal static class IconPixels {
        public const int Size=80, Pixels=Size*Size, Bytes=Pixels*4;
        public static Color32[] Decode(byte[] data,int index){
            if(data==null || index<0 || index>=data.Length/Bytes)return null;
            var pixels=new Color32[Pixels];
            int offset=index*Bytes;
            for(int j=0;j<Pixels;j++,offset+=4)
                pixels[j]=new Color32(data[offset],data[offset+1],data[offset+2],data[offset+3]);
            return pixels;
        }
    }
}
