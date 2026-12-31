using System;
using System.Collections.Generic;
using UnityEngine;

namespace AE {
    // Keep native prototype construction separate from BepInEx load and UI events.
    // RegisterTech is called in the normal LDBTool pre-load phase, before indices are built.
    internal static class NativeTree {
        internal delegate TechProto Register(int id,string name,string desc,string end,string icon,int[] parents,
            int[] items,int[] rates,long hash,int[] recipes,Vector2 pos);
        internal const string Prefix="AE · ";
        internal static int[] MatrixIds(int n){
            var ids=new int[n];for(int k=0;k<n;k++)ids[k]=6001+k;return ids;
        }
        internal static Vector2 Anchor(IEnumerable<TechProto> existing){
            float low=0;bool any=false;
            foreach(var t in existing){
                if(t==null || t.ID<1 || t.ID>=2000 || !t.Published || t.IsObsolete)continue;
                if(!any || t.Position.y<low)low=t.Position.y;
                any=true;
            }
            return new Vector2(13f,(any?low:-63f)-8f);
        }
        internal static TechProto Add(Topic topic,Vector2 anchor,string icon,int[] gates,Register submit){
            int[] rates=new int[topic.Colors];for(int k=0;k<rates.Length;k++)rates[k]=10;
            var parents=topic.Parent<0?new int[0]:new[]{topic.Parent};
            var tech=submit(topic.Id,topic.Key,topic.Key+"_D",topic.Key+"_C",icon,parents,
                MatrixIds(topic.Colors),rates,topic.Hash,new int[0],
                new Vector2(anchor.x+topic.Column*6f,anchor.y-topic.Row*4f));
            // Icon tags in texts hold at most six letters or digits.
            tech.IconTag="at"+tech.ID;tech.IsLabTech=true;tech.IsHiddenTech=false;
            tech.Published=true;tech.PreTechsImplicit=gates;
            return tech;
        }
        // Resolve native matrix and ILS research by the products they actually unlock.
        // Only use published research outside AE. Don't create prerequisites on a mod's
        // alternative or recycling recipe for an item.
        internal static Dictionary<int,int> VanillaGates(TechProto[] techs,RecipeProto[] recipes){
            var product=new Dictionary<int,int>();var map=new Dictionary<int,int>();
            foreach(var r in recipes){
                if(r==null || r.ID<1 || r.ID>=500 || r.Results==null || r.Results.Length!=1)continue;
                int id=r.Results[0];
                if(id==2104 || (id>=6001 && id<=6005))product[r.ID]=id;
            }
            foreach(var t in techs){
                if(t==null || t.ID<1 || t.ID>=1750 || !t.Published || t.IsObsolete || t.IsHiddenTech || t.UnlockRecipes==null)continue;
                foreach(int r in t.UnlockRecipes){
                    int item;if(!product.TryGetValue(r,out item))continue;
                    if(!map.ContainsKey(item)||t.ID<map[item])map[item]=t.ID;
                }
            }
            return map;
        }
        internal static int[] Required(Topic topic,Dictionary<int,int> map){
            var gates=new List<int>();
            int parentColors=topic.Parent<0?0:Research.Get(topic.Parent).Colors;
            for(int k=parentColors+1;k<=topic.Colors;k++){
                int id;if(map.TryGetValue(6000+k,out id) && !gates.Contains(id))gates.Add(id);
            }
            int ils;if(topic.Id==Research.Remote && map.TryGetValue(2104,out ils) && !gates.Contains(ils))gates.Add(ils);
            return gates.ToArray();
        }
        internal static void FillMissingStates(Dictionary<int,TechState> states, TechProto[] registered){
            // Never edit an existing state: the game owns its hash, queue and unlocks.
            foreach(var t in registered)if(!states.ContainsKey(t.ID))
                states.Add(t.ID,new TechState(false,t.Level,t.MaxLevel,0,t.HashNeeded,0));
        }
        internal static bool IsOurTech(TechProto tech,Topic topic){
            return tech!=null && tech.ID==topic.Id && tech.Name==topic.Key;
        }
    }

}
