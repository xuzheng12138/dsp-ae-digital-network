using System;
using System.Collections.Generic;

namespace AE {
    // Serving the buildings other mods announce through "Clients".
    public sealed partial class Plugin {
        void ScanClients(World w){
            foreach(var source in Clients.Sources){
                IEnumerable<Client> all;
                try{all=source(w.Factory.planetId);if(all!=null)all=new List<Client>(all);}catch(Exception ex){Logger.LogWarning("AE client list: "+ex.Message);continue;}
                if(all!=null)foreach(var c in all){
                    if(c==null || c.Lack==null || c.Ready==null || c.Put==null || c.Take==null)continue;
                    int before=w.Members.Count;Include(w,c.Entity,Kind.Outside,false);
                    if(w.Members.Count>before)w.Members[before].Client=c;
                }
            }
        }
        string LinkClient(Member m){
            if(m.Client==null)return "设备类型不符";
            m.Product=m.Client.Give.Length>0?m.Client.Give[0]:0;
            try{return m.Client.Fault==null?"":m.Client.Fault()??"";}catch(Exception ex){return Lost(m,ex);}
        }
        // One faulty building of another mod must not stop the network.
        string Lost(Member m,Exception ex){m.Fixed="设备出错，已断开";m.Linked=false;Logger.LogWarning("AE client "+m.Entity+": "+ex);return m.Fixed;}
        void ServeClient(PlanetFactory f,Member m){
            var c=m.Client;
            try{
                m.Busy=Clients.Serve(net.Stock,c,Room,router.Note)>0;
                int proto=f.entityPool[m.Entity].protoId;
                if(c.Uses!=null)foreach(int item in c.Need)router.Use(item,c.Uses(item),proto);
                foreach(int item in c.Give)router.Source(item,m.Busy,c.Makes==null?0:c.Makes(item),false,true);
            }catch(Exception ex){m.Reason=Lost(m,ex);}
        }
    }
}
