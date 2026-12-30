using System;
using System.IO;
using System.Text;
using AE;

// Reads the AE entry of every .moddsv in a folder with the current code. Never writes.
// Exit code 0: all current. 2: readable, but some use an older format. 1: at least one failed.
static class SaveCheck {
    const string Id="local.ae.factory.network";
    static byte[] Bytes(Net n){var m=new MemoryStream();n.Write(new BinaryWriter(m));return m.ToArray();}
    static int Main(string[] args){
        Console.OutputEncoding=Encoding.UTF8;
        int failed=0,older=0,read=0;
        foreach(string file in Directory.GetFiles(args[0],"*.moddsv")){
            string name=Path.GetFileName(file);
            try{
                byte[] section=null;
                using(var r=new BinaryReader(File.OpenRead(file),Encoding.UTF8)){
                    if(r.ReadByte()!='M'||r.ReadByte()!='O'||r.ReadByte()!='D')throw new InvalidDataException("header");
                    // Version and five reserved longs come before the entry table.
                    r.BaseStream.Position=47;int count=r.ReadInt32();
                    if(count<0||count>1000)throw new InvalidDataException("entry table");
                    long begin=0,end=0;
                    for(int i=0;i<count;i++){
                        string id=r.ReadString();long a=r.ReadInt64(),b=r.ReadInt64();
                        if(id==Id){begin=a;end=b;}
                    }
                    if(end>begin){
                        if(end>r.BaseStream.Length)throw new InvalidDataException("truncated");
                        r.BaseStream.Position=begin;section=r.ReadBytes((int)(end-begin));
                    }
                }
                if(section==null){Console.WriteLine("SKIP "+name+": no AE data");continue;}
                var ms=new MemoryStream(section);var net=Net.Read(new BinaryReader(ms));
                if(ms.Position!=ms.Length)throw new InvalidDataException("unread bytes");
                byte[] first=Bytes(net);
                var again=Net.Read(new BinaryReader(new MemoryStream(first)));
                if(Convert.ToBase64String(Bytes(again))!=Convert.ToBase64String(first) || again.Stock.Used!=net.Stock.Used)
                    throw new InvalidDataException("round trip differs");
                read++;if(net.Loaded<Net.Format)older++;
                Console.WriteLine("OK   "+name+": format "+net.Loaded+", "+net.Stock.Used+" items, "+net.Nodes.Count+" buildings"+(net.Others.Count>0?", "+net.Others.Count+" more planets":""));
            }catch(Exception e){failed++;Console.WriteLine("FAIL "+name+": "+e.Message);}
        }
        Console.WriteLine(read+" saves readable, "+older+" in an older format, "+failed+" failed");
        return failed>0?1:older>0?2:0;
    }
}
