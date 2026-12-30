using System;
using System.Collections.Generic;

namespace AE {
    // A building of another mod that keeps its goods in its own fields. Buildings made of
    // vanilla parts (assemblers, labs, fuel generators) need none of this, AE finds them itself.
    // All delegates run on the main thread. Rates are per minute and only used for planning.
    public sealed class Client {
        public int Entity;
        public int[] Need=new int[0],Give=new int[0];
        public Func<int,int> Lack,Ready;              // item -> how many it wants, how many it hands out
        public Func<int,int,int> Put,Take;            // item, count -> how many were moved
        public Func<int,double> Uses,Makes;           // item -> per minute
        public Func<string> Fault;                    // empty while it can be served
    }
    public static class Clients {
        internal static readonly List<Func<int,IEnumerable<Client>>> Sources=new List<Func<int,IEnumerable<Client>>>();
        // The function returns the clients of one planet (vanilla planet id).
        public static void Add(Func<int,IEnumerable<Client>> source){if(source!=null)Sources.Add(source);}
        // Moves goods both ways. Room says how much of an item the network still takes.
        internal static int Serve(IStock stock,Client c,Func<int,int> room,Action<int,int> stored){
            int moved=0;
            foreach(int item in c.Need){
                int want=Math.Min(c.Lack(item),stock.Get(item));if(want<=0)continue;
                int inc,got=stock.Take(item,want,out inc),used=Math.Max(0,Math.Min(got,c.Put(item,got)));
                if(used<got)stock.Return(item,got-used,0);moved+=used;
            }
            foreach(int item in c.Give){
                int n=Math.Min(c.Ready(item),room(item));if(n<=0)continue;
                n=Math.Max(0,Math.Min(n,c.Take(item,n)));if(n==0)continue;
                stock.Return(item,n,0);stored(item,n);moved+=n;
            }
            return moved;
        }
    }
}
