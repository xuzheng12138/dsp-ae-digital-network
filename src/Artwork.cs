using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace AE {
    public sealed partial class Plugin {
        const int Sets=2;
        Body[] shapes;
        readonly Texture2D[] paint=new Texture2D[Sets],relief=new Texture2D[Sets],gloss=new Texture2D[Sets],lampMask=new Texture2D[Sets];
        readonly Texture2D[] shine=new Texture2D[Body.Count];
        readonly Sprite[] topicIcons=new Sprite[Research.Core4-Research.Start+1];
        static byte[] Resource(string name){
            using(var s=typeof(Plugin).Assembly.GetManifestResourceStream(name)){
                if(s==null)throw new InvalidDataException("Missing resource "+name);
                var data=new byte[s.Length];int at=0;
                while(at<data.Length){int n=s.Read(data,at,data.Length-at);if(n<=0)break;at+=n;}
                return data;
            }
        }
        static Texture2D Picture(string name,bool linear){
            var t=new Texture2D(2,2,TextureFormat.RGBA32,true,linear);
            if(!ImageConversion.LoadImage(t,Resource(name),false))throw new InvalidDataException("Unreadable picture "+name);
            return Named(t,name);
        }
        static Texture2D Named(Texture2D t,string name){
            t.name=name;t.hideFlags=HideFlags.HideAndDontSave;t.wrapMode=TextureWrapMode.Clamp;t.filterMode=FilterMode.Trilinear;t.anisoLevel=4;return t;
        }
        // Repacks the channels the way the game's own building maps are packed.
        static Texture2D Repack(Texture2D from,string name,bool linear,Func<Color32,Color32> f){
            var p=from.GetPixels32();for(int i=0;i<p.Length;i++)p[i]=f(p[i]);
            var t=Named(new Texture2D(from.width,from.height,TextureFormat.RGBA32,true,linear),name);
            t.SetPixels32(p);t.Apply(true,false);t.Compress(false);t.Apply(false,true);Destroy(from);return t;
        }
        static Color32 PackPaint(Color32 c){return new Color32(c.r,c.g,c.b,64);}
        static Color32 PackRelief(Color32 c){return new Color32(255,c.g,c.g,c.r);}
        static Color32 PackGloss(Color32 c){return new Color32(c.r,c.g,255,c.g);}
        static Color32 Dim(Color32 c,Color a){float s=c.r;return new Color32((byte)(a.r*s),(byte)(a.g*s),(byte)(a.b*s),0);}
        static Color32 PackLamp(Color32 c){return new Color32(255,255,255,c.r);}
        Body Shapely(int k){
            if(shapes==null)using(var s=new MemoryStream(Resource("AE.bodies")))shapes=Body.Read(s);
            return shapes[k];
        }
        void LoadSet(int s){
            if(paint[s]!=null)return;
            string n="AE.set"+s;
            relief[s]=Repack(Picture(n+"n",true),"AE normal "+s,true,PackRelief);
            gloss[s]=Repack(Picture(n+"s",true),"AE surface "+s,true,PackGloss);
            lampMask[s]=Repack(Picture(n+"e",true),"AE lamps "+s,true,PackLamp);
            paint[s]=Repack(Picture(n+"d",false),"AE paint "+s,false,PackPaint);
        }
        // The building shader has no colour for its lamps, so every body has a map in the dim colour of its tier.
        Texture2D Shine(int k){
            if(shine[k]==null){
                var a=Accent(k,.42f);
                shine[k]=Repack(Picture("AE.set"+Shapely(k).Set+"e",true),"AE light "+k,false,delegate(Color32 c){return Dim(c,a);});
            }
            return shine[k];
        }
        Mesh BodyMesh(int k,bool lampsOnly){
            var b=Shapely(k);int n=b.Vertices;float lift=lampsOnly?.006f:0;
            var v=new Vector3[n];var m=new Vector3[n];var uv=new Vector2[n];
            for(int i=0;i<n;i++){
                int o=i*8;m[i]=new Vector3(b.Points[o+3],b.Points[o+4],b.Points[o+5]);
                v[i]=new Vector3(b.Points[o],b.Points[o+1],b.Points[o+2])+m[i]*lift;uv[i]=new Vector2(b.Points[o+6],b.Points[o+7]);
            }
            var index=b.Index;
            if(lampsOnly){index=new int[b.Lit];Array.Copy(b.Index,b.Index.Length-b.Lit,index,0,b.Lit);}
            var mesh=new Mesh();mesh.name=(lampsOnly?"AE_Lamps_":"AE_Body_")+k;mesh.hideFlags=HideFlags.HideAndDontSave;
            mesh.vertices=v;mesh.normals=m;mesh.uv=uv;mesh.triangles=index;
            if(lampsOnly){// Facets of the crystal stay readable although the lamp skin is unlit.
                var tone=new Color32[n];for(int i=0;i<n;i++){byte q=(byte)Mathf.Clamp(195+60*(m[i].x*.45f+m[i].y*.75f+m[i].z*.48f),120,255);tone[i]=new Color32(q,q,q,255);}mesh.colors32=tone;}
            else mesh.RecalculateTangents();
            mesh.RecalculateBounds();return mesh;
        }
        static Color Accent(int k,float strength){
            int rgb=Shape.Trim[k<8?k%4:k-4];
            return new Color((rgb>>16&255)/255f*strength,(rgb>>8&255)/255f*strength,(rgb&255)/255f*strength,1);
        }
        // White pictograms like the game's own technology icons.
        void LoadTopicIcons(){
            byte[] data=null;
            try{data=Resource("AE.topics");}catch(Exception ex){Logger.LogWarning("AE technology icons unavailable: "+ex.Message);return;}
            for(int k=0;k<topicIcons.Length;k++){
                var pixels=IconPixels.Decode(data,k);
                if(pixels!=null)topicIcons[k]=IconSprite(pixels,"AE_Topic_"+(Research.Start+k));
            }
        }
        static Sprite IconSprite(Color32[] pixels,string name){
            // Only level zero is embedded. Apply creates lower levels from it.
            var tex=new Texture2D(IconPixels.Size,IconPixels.Size,TextureFormat.RGBA32,true);
            tex.name=name;tex.hideFlags=HideFlags.HideAndDontSave;tex.SetPixels32(pixels,0);tex.Apply(true,false);
            var icon=Sprite.Create(tex,new Rect(0,0,80,80),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect);
            icon.name=name;icon.hideFlags=HideFlags.HideAndDontSave;return icon;
        }
        void ApplyTopicIcons(){
            var f=typeof(TechProto).GetField("_iconSprite",Hidden);if(f==null)return;
            foreach(var t in owned){int k=t.ID-Research.Start;if(k>=0 && k<topicIcons.Length && topicIcons[k]!=null)f.SetValue(t,topicIcons[k]);}
        }
    }
}
