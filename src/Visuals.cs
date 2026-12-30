using System;
using System.Collections.Generic;
using UnityEngine;

namespace AE {
    public sealed partial class Plugin {
        readonly Mesh[,] models=new Mesh[7,2];
        readonly Material[] palette=new Material[7];
        readonly Material[] lamps=new Material[Body.Count];
        readonly Mesh[] lampMeshes=new Mesh[Body.Count];
        readonly List<Port> near=new List<Port>(48);
        float cullAt;
        int lastPlanet;
        bool gfxFailed;
        void ClearModels(){ClearRings();near.Clear();lastPlanet=0;cullAt=0;}
        void OnDestroy(){
            foreach(var mesh in models)if(mesh!=null)Destroy(mesh);
            foreach(var m in palette)if(m!=null)Destroy(m);
            foreach(var m in lamps)if(m!=null)Destroy(m);
            foreach(var mesh in lampMeshes)if(mesh!=null)Destroy(mesh);
            ClearRings();
            ClearUI();
            ForgetFactories();
            if(live==this)live=null;
            if(hooks!=null)hooks.UnpatchSelf();
            CommonAPI.Systems.ProtoRegistry.onLoadingFinished-=FinishBuildings;
        }
        void CreateMaterials(){
            Shader body=Shader.Find("Standard");
            Shader lamp=Shader.Find("Unlit/Color");
            if(lamp==null)lamp=Shader.Find("Sprites/Default");
            if(lamp==null)lamp=Shader.Find("UI/Default");
            if(body==null)body=lamp;
            if(lamp==null)lamp=body;
            if(lamp==null)throw new Exception("AE model shader unavailable");
            Color[] colors={new Color(.09f,.16f,.23f),new Color(.24f,.36f,.43f),new Color(.035f,.56f,.57f),
                new Color(.23f,1,.79f),new Color(.86f,.89f,.85f),new Color(1,.43f,.15f),new Color(.36f,.81f,1)};
            for(int i=0;i<colors.Length;i++){
                var mat=palette[i]=new Material(i==3||i>=5?lamp:body);
                mat.hideFlags=HideFlags.HideAndDontSave;
                mat.color=i==3||i>=5?Bright(colors[i]):colors[i];
                if(mat.HasProperty("_Metallic"))mat.SetFloat("_Metallic",.35f);
                if(mat.HasProperty("_Glossiness"))mat.SetFloat("_Glossiness",.44f);
            }
            var main=Camera.main;
            Logger.LogInfo("AE | lamps shader="+lamp.name+", strength="+glow.Value+", hdr="+(main!=null && main.allowHDR));
        }
        // Bloom only picks up light brighter than white, so lamps go beyond the 0..1 range.
        Color Bright(Color c){float s=glow.Value;return new Color(c.r*s,c.g*s,c.b*s,1);}
        // Lit panels are drawn again just above the housing, brighter than white for the
        // bloom, and only while the building is online. The mask of the texture set cuts them out.
        Mesh LampMesh(int index){
            if(lampMeshes[index]==null)lampMeshes[index]=BodyMesh(index,true);
            return lampMeshes[index];
        }
        Material LampSkin(int index){
            if(lamps[index]==null){
                int set=Shapely(index).Set;LoadSet(set);
                var m=new Material(Shader.Find("Sprites/Default"));m.hideFlags=HideFlags.HideAndDontSave;m.name="AE_Lamp_"+index;
                m.mainTexture=lampMask[set];m.color=Accent(index,glow.Value);lamps[index]=m;
            }
            return lamps[index];
        }
        Mesh Model(int type,int part) {
            var m=models[type,part];if(m!=null)return m;
            var g=type>=3?Shape.Moving(type-3):Shape.Build(type,part==1);
            Vector3[] v=new Vector3[g.V.Count];
            for(int i=0;i<v.Length;i++)v[i]=new Vector3(g.V[i].x,g.V[i].y,g.V[i].z);
            m=new Mesh();m.name="AE_Module_"+type+"_"+part;m.hideFlags=HideFlags.HideAndDontSave;
            m.vertices=v;m.subMeshCount=5;
            for(int i=0;i<5;i++)m.SetTriangles(g.F[i],i);
            m.RecalculateNormals();m.RecalculateBounds();
            models[type,part]=m;return m;
        }
        void DrawModule(int type,int part,Matrix4x4 matrix,int light,Camera cam) {
            var mesh=Model(type,part);
            for(int i=0;i<5;i++){
                if(type>=3){
                    if(i!=3 && !((type==3||type==5) && i==4))continue;
                }else if(part==1 && i!=3 && !(type==2 && i==4) && !(type==0 && (i==2||i==4)))continue;
                Graphics.DrawMesh(mesh,matrix,palette[i==3?light:i],0,cam,i,null,false,false);
            }
        }
        void LateUpdate(){
            if(gfxFailed || conflict || !effects.Value || !Ready)return;
            try {
                var player=GameMain.mainPlayer;
                PlanetFactory f=player.factory;
                if(f==null||GameMain.localPlanet==null||!GameMain.localPlanet.factoryLoaded)return;
                var own=NetAt(f.planetId);
                if(own==null || own.Nodes.Count==0){if(rings.Count>0)ClearRings();return;}
                Camera cam=Camera.main;if(cam==null)return;
                if(palette[0]==null)CreateMaterials();
                DrawRanges(f,cam);
                var eye=cam.transform.position;
                if(Time.unscaledTime>=cullAt || lastPlanet!=f.planetId){
                    cullAt=Time.unscaledTime+.35f;lastPlanet=f.planetId;near.Clear();
                    foreach(var p in own.Nodes){
                        if(p.Planet!=f.planetId)continue;
                        var pos=new Vector3(p.X,p.Y,p.Z);
                        if((eye-pos).sqrMagnitude>14400)continue;
                        near.Add(p);
                    }
                    if(near.Count>36) {
                        near.Sort(delegate(Port a,Port b){
                            return (new Vector3(a.X,a.Y,a.Z)-eye).sqrMagnitude.CompareTo((new Vector3(b.X,b.Y,b.Z)-eye).sqrMagnitude);
                        });
                        near.RemoveRange(36,near.Count-36);
                    }
                }
                if(near.Count==0)return;
                float t=(float)(GameMain.gameTick%360000)/60f;
                foreach(var p in near){
                    EntityData e;if(!Host(f,p,out e))continue;
                    var screen=cam.WorldToViewportPoint(e.pos);
                    if(screen.z<0 || screen.x<-.15f || screen.x>1.15f || screen.y<-.18f || screen.y>1.13f)continue;
                    int type=p.Kind==Kind.Core?0:p.Kind==Kind.Drive?1:2;
                    bool powered=p.Online && !own.Paused;
                    int light=powered?(p.Busy?6:3):5;
                    float spin=powered?t*(p.Busy?135:38):0;
                    if(Devices.IsUnit(p.Proto)){
                        int motion=p.Kind==Kind.Core?0:p.Kind==Kind.Drive?1:p.Kind==Kind.Node?2:3;
                        var basis=Matrix4x4.TRS(e.pos,e.rot,Vector3.one);
                        int unit=p.Proto-Devices.FirstItem;
                        if(powered && unit>=0 && unit<lampMeshes.Length)
                            Graphics.DrawMesh(LampMesh(unit),basis,LampSkin(unit),0,cam,0,null,false,false);
                        if(motion==1 || motion==3){
                            float shift=powered?Mathf.Sin(t*(p.Busy?4f:1.55f)+p.Id*.02f):0f;
                            float y=motion==1?1.40f+shift*.48f:1.70f+shift*.32f;
                            basis=basis*Matrix4x4.Translate(new Vector3(0,y,0));
                        }else{
                            float angle=motion==0?spin:-spin*2f;
                            basis=basis*Matrix4x4.Rotate(Quaternion.Euler(0,angle,0));
                        }
                        DrawModule(motion+3,1,basis,light,cam);
                        continue;
                    }
                    float sz=type==0?.84f:type==1?.77f:.80f;
                    Vector3 offset=type==0?new Vector3(1.04f,.08f,0):type==1?new Vector3(0,1.0f,e.protoId==2101?-1.26f:-1.93f):
                        new Vector3(1.15f,.38f,-1.29f);
                    var mat=Matrix4x4.TRS(e.pos+e.rot*offset,e.rot,Vector3.one*sz);
                    DrawModule(type,0,mat,light,cam);
                    if(type==1)mat=mat*Matrix4x4.Translate(new Vector3(0,.55f+(powered?.44f*Mathf.Sin(t*2):0),0));
                    else mat=mat*Matrix4x4.Rotate(Quaternion.Euler(0,spin,0));
                    DrawModule(type,1,mat,light,cam);
                }
            }catch(Exception ex){gfxFailed=true;Logger.LogWarning("AE 模块渲染已停用，物流独立运行。"+ex);}
        }
    }
}
