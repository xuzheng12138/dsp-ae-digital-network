using System;
using System.IO;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using UnityEngine;
using AE;

// Standalone process. No Unity player, no game files or player saves are modified.
class NativeChecks {
    static string game;
    public static int Main(string[] args){
        game=args[0];
        AppDomain.CurrentDomain.AssemblyResolve+=delegate(object sender,ResolveEventArgs e){
            string f=Path.Combine(game,new AssemblyName(e.Name).Name+".dll");
            return File.Exists(f)?Assembly.LoadFrom(f):null;
        };
        try {
            Assembly.LoadFrom(Path.Combine(game,"UnityEngine.CoreModule.dll"));
            Assembly.LoadFrom(Path.Combine(game,"Assembly-CSharp.dll"));
            Assembly.GetExecutingAssembly().GetType("Fixture").GetMethod("Run").Invoke(null,null);
            return 0;
        }catch(Exception ex){Console.WriteLine(ex);return 1;}
    }
}
class Fixture {
    static void Check(bool pass,string what) {if(!pass)throw new Exception(what);Console.WriteLine("OK "+what);}
    static TechProto Capture(int id,string name,string desc,string end,string icon,int[] parents,int[] items,int[] rates,long hash,int[] recipes,Vector2 pos) {
        return new TechProto{ID=id,Name=name,Desc=desc,Conclusion=end,IconPath=icon,PreTechs=parents,
            Items=items,ItemPoints=rates,HashNeeded=hash,UnlockRecipes=recipes,Position=pos,PreItem=new int[0],
            AddItems=new int[0],AddItemCounts=new int[0],UnlockFunctions=new int[0],UnlockValues=new double[0],
            PropertyOverrideItems=new int[0],PropertyItemCounts=new int[0],PropertyOverrideItemArray=new IDCNT[0]};
    }
    static bool RequirementsMet(GameHistoryData history,TechProto t){
        foreach(var id in t.PreTechs)if(!history.TechUnlocked(id))return false;
        foreach(var id in t.PreTechsImplicit)if(!history.TechUnlocked(id))return false;
        return true;
    }
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static void Run() {
        var baseNodes=new List<TechProto>();
        var recipes=new List<RecipeProto>();
        for(int i=0;i<6;i++){
            int item=i==5?2104:6001+i;
            baseNodes.Add(new TechProto{ID=1001+i,Name="Test "+i,Published=true,Position=new Vector2(13,-63+i*4),UnlockRecipes=new[]{i+1}});
            recipes.Add(new RecipeProto{ID=i+1,Results=new[]{item}});
        }
        baseNodes.Add(new TechProto{ID=1918,Name="Other",Position=new Vector2(13,-67),Published=true});
        var anchor=NativeTree.Anchor(baseNodes);
        var gates=NativeTree.VanillaGates(baseNodes.ToArray(),recipes.ToArray());
        Check(anchor.y==-75 && gates.Count==6,"independent placement below earlier nodes and six vanilla gates");
        var group=new List<TechProto>();
        foreach(var def in Research.All){
            var p=NativeTree.Add(def,anchor,"test",NativeTree.Required(def,gates),Capture);
            if(p.page!=0 || !p.Published || p.IsHiddenTech || p.GetHashNeeded(0)!=def.Hash ||
               p.ItemPoints.Length!=p.Items.Length || p.Items.Length!=def.Colors || p.HashNeeded*p.ItemPoints[0]/TechProto.kPointPerItem!=def.Price)
                throw new Exception("Wrong page or cost "+p.ID+" page "+p.page+" hash "+p.GetHashNeeded(0));
            if(def.Id==Research.Remote)Check(Array.IndexOf(p.PreTechsImplicit,1006)>=0,"ILS prerequisite present");
            group.Add(p);
        }
        Check(group.Count==12,"all 12 real TechProto objects on main page, expected hash prices");
        var states=new Dictionary<int,TechState>();
        var prior=new TechState(true,0,0,7200,7200,0);states.Add(Research.Start,prior);
        NativeTree.FillMissingStates(states,group.ToArray());
        Check(states.Count==12 && states[Research.Start].unlocked && states[Research.Start].hashUploaded==7200,"existing unlock preserved, absent states repaired");
        baseNodes.AddRange(group);
        // Real queue operations need Unity's live LDB; check the constructed graph against
        // native TechUnlocked here. Do not emulate the player or grant any progress.
        var g=(GameHistoryData)System.Runtime.Serialization.FormatterServices.GetUninitializedObject(typeof(GameHistoryData));
        g.techStates=states;g.techQueue=new int[32];g.techSpeed=1;
        foreach(var p in baseNodes)if(!states.ContainsKey(p.ID))states[p.ID]=new TechState(true,0,0,0,1,0);
        Check(g.TechUnlocked(Research.Start) && !g.TechUnlocked(Research.Mine),"native TechUnlocked reads separate states");
        Check(!RequirementsMet(g,group[Research.Restock-Research.Start]),"child requires research");
        Check(RequirementsMet(g,group[Research.Mine-Research.Start]),"parent permits child");
        foreach(var p in group){
            if(!RequirementsMet(g,p))throw new Exception("unreachable "+p.ID);
            states[p.ID]=new TechState(true,0,0,p.HashNeeded,p.HashNeeded,0);
        }
        Check(g.TechUnlocked(Research.Core4) && g.TechUnlocked(Research.Remote),"entire graph reachable using fixture history");
        Console.WriteLine("Unity technology screen and native queue require the player.");
    }
}
