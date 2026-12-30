using System;
using UnityEngine;

namespace AE {
    public sealed partial class Plugin {
        static void BindMap(Material m,string channel,Texture tex){
            if(!m.HasProperty(channel))return;
            m.SetTexture(channel,tex);m.SetTextureScale(channel,Vector2.one);m.SetTextureOffset(channel,Vector2.zero);
        }
        Material Surface(int k,PrefabDesc source){
            Material shaderBase=null;int set=Shapely(k).Set;LoadSet(set);
            if(source.lodMaterials!=null && source.lodMaterials.Length>0 && source.lodMaterials[0]!=null){
                foreach(var candidate in source.lodMaterials[0]){
                    if(candidate==null || candidate.shader==null)continue;
                    if(shaderBase==null)shaderBase=candidate;
                    if(candidate.HasProperty("_MainTex") && candidate.renderQueue<3000){shaderBase=candidate;break;}
                }
            }
            if(shaderBase==null && source.materials!=null && source.materials.Length>0)shaderBase=source.materials[0];
            if(shaderBase==null)throw new InvalidOperationException("No instance shader on depot");
            // Keep DSP's per-instance transforms. The Unity Standard shader cannot read
            // the game's instance buffer. Never change the depot's shared material.
            var mat=new Material(shaderBase);mat.name="AE_Enclosure_"+k;mat.hideFlags=HideFlags.HideAndDontSave;
            var native=Shader.Find("VF Shaders/Forward/PBR Standard");
            if(native!=null && native.isSupported && mat.shader!=native && !mat.shader.name.Contains("PBR Standard"))
                mat.shader=native;
            mat.enableInstancing=true;
            if(mat.HasProperty("_MainTex"))BindMap(mat,"_MainTex",paint[set]);
            if(mat.HasProperty("_Color"))mat.SetColor("_Color",Color.white);
            if(mat.HasProperty("_TintColor"))mat.SetColor("_TintColor",Color.white);
            if(mat.HasProperty("_MS_Tex"))BindMap(mat,"_MS_Tex",gloss[set]);
            if(mat.HasProperty("_OcclusionMap"))BindMap(mat,"_OcclusionMap",Texture2D.whiteTexture);
            if(mat.HasProperty("_OcclusionStrength"))mat.SetFloat("_OcclusionStrength",0f);
            if(mat.HasProperty("_EmissionTex") || mat.HasProperty("_EmissionMap")){
                BindMap(mat,"_EmissionTex",Shine(k));BindMap(mat,"_EmissionMap",Shine(k));
                mat.EnableKeyword("_EMISSION");
            }
            if(mat.HasProperty("_EmissionColor"))mat.SetColor("_EmissionColor",Accent(k,.45f));
            if(mat.HasProperty("_EmissionSwitch"))mat.SetFloat("_EmissionSwitch",1f);
            if(mat.HasProperty("_EmissionMultiplier"))mat.SetFloat("_EmissionMultiplier",1.05f);
            if(mat.HasProperty("_EmissionUsePower"))mat.SetFloat("_EmissionUsePower",0f);
            if(mat.HasProperty("_ToggleVerta"))mat.SetFloat("_ToggleVerta",0f);
            if(mat.HasProperty("_EmissionJitter"))mat.SetFloat("_EmissionJitter",0f);
            BindMap(mat,"_NormalTex",relief[set]);
            BindMap(mat,"_BumpMap",relief[set]);
            if(mat.HasProperty("_Metallic"))mat.SetFloat("_Metallic",.09f);
            if(mat.HasProperty("_Glossiness"))mat.SetFloat("_Glossiness",.30f);
            if(k==0)Logger.LogInfo("AE | enclosure shader="+mat.shader.name+", MS="+mat.HasProperty("_MS_Tex")+
                ", emission="+mat.IsKeywordEnabled("_EMISSION")+", src="+shaderBase.shader.name);
            return mat;
        }
        void Customize(int k){
            var unit=Devices.All[k];var model=hulls[k];var p=model.prefabDesc;
            if(p==null || object.ReferenceEquals(p,PrefabDesc.none) || p.modelIndex!=model.ID)
                throw new InvalidOperationException("No separate placement descriptor for "+model.ID);
            if(bodies[k]==null)bodies[k]=BodyMesh(k,false);
            if(skins[k]==null)skins[k]=Surface(k,p);
            var mesh=bodies[k];
            if(object.ReferenceEquals(p.mesh,mesh))return;
            p.mesh=mesh;p.meshes=new[]{mesh};p.materials=new[]{skins[k]};
            p.lodCount=1;p.lodDistances=new[]{5000f,5000f,5000f,5000f};
            p.lodMeshes=new[]{mesh};p.lodMaterials=new[]{p.materials};p.lodBlueprintMaterials=new[]{p.materials};
            p.lodSubmeshIgnores=new[]{new bool[1]};p.lodVertas=new VertaBuffer[1];
            p.multiLevel=false;p.multiLevelAllowPortsOrSlots=false;p.multiLevelAlternativeIds=new int[0];
            p.multiLevelAlternativeYawTransposes=new bool[0];p.dragBuild=false;
            p.isStorage=unit.IsRack;
            p.isPowerNode=!unit.IsRack;
            if(!unit.IsRack) {
                p.slotPoses=new Pose[0];p.portPoses=new Pose[0];p.storageCol=0;p.storageRow=0;
                p.isPowerCharger=false;p.powerPoint=new Vector3(0,2,0);
                p.powerConnectDistance=14f;p.powerCoverRadius=unit.Kind==Kind.Core?7f:1f;
            }
            // The skirt reaches into the ground because the ground is curved. Selection and collision start at the surface.
            var room=mesh.bounds;room.SetMinMax(new Vector3(room.min.x,0,room.min.z),room.max);
            model.meshBounds=mesh.bounds;
            p.roughHeight=room.max.y;p.roughRadius=1.25f;p.roughWidth=2.5f;
            p.cullingHeight=p.roughHeight+.5f;p.signHeight=p.roughHeight+.35f;p.barHeight=p.signHeight+.2f;
            p.selectCenter=room.center;p.selectSize=room.size;
            p.buildingGizmoCenter=room.center;p.buildingGizmoExt=room.extents;
            if(p.hasBuildCollider){
                var b=p.buildCollider;b.pos=room.center;b.ext=room.extents;
                p.buildCollider=b;
                if(p.buildColliders!=null && p.buildColliders.Length==1)p.buildColliders=new[]{b};
            }
            if(pictures[k]!=null)model.OverrideIconSprite(pictures[k]);
        }
    }
}
