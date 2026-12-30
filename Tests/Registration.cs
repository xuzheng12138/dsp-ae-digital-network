using System;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using UnityEngine;
using AE;
class Registration {
    static string managed;
    public static int Main(string[] args){
        managed=args[0];AppDomain.CurrentDomain.AssemblyResolve+=delegate(object s,ResolveEventArgs e){
            var name=new AssemblyName(e.Name).Name;
            var path=Path.Combine(managed,name+".dll");return File.Exists(path)?Assembly.LoadFrom(path):null;
        };
        try{
            Assembly.LoadFrom(Path.Combine(managed,"UnityEngine.CoreModule.dll"));
            Assembly.GetExecutingAssembly().GetType("AtlasTest").GetMethod("Run").Invoke(null,new object[]{args[1]});return 0;
        } catch(Exception e){Console.Error.WriteLine(e);return 1;}
    }
}
class AtlasTest {
    static void Verify(bool b,string title){ if(!b)throw new Exception(title);Console.WriteLine("OK "+title);}
    static void CheckTopics(string path){
        var data=File.ReadAllBytes(Path.Combine(Path.GetDirectoryName(path),"Topics.bin"));
        for(int i=0;i<12;i++){
            var pix=IconPixels.Decode(data,i);int used=0;
            foreach(var p in pix){if(p.a>0 && (p.r!=255 || p.g!=255 || p.b!=255))throw new Exception("technology icon "+i+" is not white");if(p.a>127)used++;}
            if(used<500 || used>4200)throw new Exception("technology icon "+i+" weight "+used);
        }
        Verify(IconPixels.Decode(data,12)==null,"twelve white technology icons with the weight of the vanilla ones");
    }
    public static void Run(string path){
        var data=File.ReadAllBytes(path);
        int total=0;for(int i=80;i>0;i/=2)total+=i*i*4;
        Verify(total==34120 && data.Length==256000 && data.Length/10!=total,"0.3.0 mismatch reproduced: 25600 vs 34120");
        CheckTopics(path);
        for(int i=0;i<10;i++){
            var pix=IconPixels.Decode(data,i);int used=0;
            if(pix==null || pix.Length!=6400)throw new Exception("bad pixel count");
            for(int n=0;n<pix.Length;n++){
                int k=i*25600+4*n;
                if(pix[n].r!=data[k] || pix[n].g!=data[k+1]||pix[n].b!=data[k+2]||pix[n].a!=data[k+3])throw new Exception("RGBA mismatch");
                if(pix[n].a!=0)used++;
            }
            if(used<300 || used>=6400)throw new Exception("bad icon alpha");
        }
        Verify(true,"all ten icons decode to exactly one RGBA32 mip level");
        var shortData=new byte[data.Length-1];Array.Copy(data,shortData,shortData.Length);
        Verify(IconPixels.Decode(shortData,9)==null && IconPixels.Decode(shortData,8)!=null,"one short image cannot invalidate other icons");
        Verify(IconPixels.Decode(null,0)==null && IconPixels.Decode(data,-1)==null && IconPixels.Decode(data,10)==null,"missing images are isolated");
    }
}
