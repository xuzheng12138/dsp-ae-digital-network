using System;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Runtime.CompilerServices;
using System.IO;
class LoadTest {
    static string[] folders;
    static Assembly Bind(object sender,ResolveEventArgs args){
        var n=new AssemblyName(args.Name).Name;
        foreach(string root in folders) {
            string file=Path.Combine(root,n+".dll");
            if(File.Exists(file))return Assembly.LoadFrom(file);
        }
        return null;
    }
    public static int Main(string[] args) {
        folders=args;
        AppDomain.CurrentDomain.AssemblyResolve+=Bind;
        try{
            var asm=Assembly.LoadFrom(Path.Combine(args[0],"AE.dll"));
            var plugin=asm.GetType("AE.Plugin",true);
            Console.WriteLine(plugin.BaseType.FullName);
            Console.WriteLine(plugin.GetInterface("IModCanSave").FullName);
            int n=0, native=0;
            int e=0;
            for(int i=1;i<=4000;i++){
                try {
                    MemberInfo mi=asm.ManifestModule.ResolveMember(0x0A000000+i);
                    if(mi==null)throw new MissingMemberException();
                    e++;
                }catch(ArgumentOutOfRangeException){break;}
            }
            Console.WriteLine("Resolved "+e+" assembly member references.");
            foreach(var type in asm.GetTypes())foreach(var method in type.GetMethods(BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Static|BindingFlags.Instance|BindingFlags.DeclaredOnly)){
                if(method.ContainsGenericParameters || method.IsAbstract)continue;
                try { RuntimeHelpers.PrepareMethod(method.MethodHandle);n++; }
                catch(System.Security.SecurityException){ native++; }
            }
            Console.WriteLine("JIT compiled "+n+" managed methods. "+native+" Unity methods require player.");
            return 0;
        } catch(Exception ex){Console.WriteLine(ex);return 1;}
    }
}
