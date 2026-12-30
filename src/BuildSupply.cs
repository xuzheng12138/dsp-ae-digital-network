using System;
using System.Collections.Generic;

namespace AE {
    // Lends buildings from the network to the backpack while they are being placed.
    // The game pays from the backpack as usual, and the unused rest goes back afterwards.
    public sealed class BuildSupply {
        // Slots kept free, so that blueprints with many parts cannot fill the backpack.
        const int Reserve=4;
        public readonly IStock Stock;public readonly StorageComponent Bag;
        readonly Dictionary<int,int> lent=new Dictionary<int,int>();
        public BuildSupply(IStock stock,StorageComponent bag){Stock=stock;Bag=bag;}
        public int Lent(int item){int n;lent.TryGetValue(item,out n);return n;}
        public static int Stack(int item){return Math.Max(1,StorageComponent.itemStackCount[item]);}

        // Tops the backpack up to the wanted amount once less than half of it is left.
        public int Lend(int item,int wanted){
            int have=Bag.GetItemCount(item);Clamp(item,have);
            if(wanted<=0 || have*2>=wanted && have>0 && wanted>1 || have>=wanted)return 0;
            int amount=Math.Min(wanted-have,Math.Min(Stock.Get(item),Room(item)));
            if(amount<=0)return 0;
            int inc,rest;int got=Stock.Take(item,amount,out inc);
            int moved=Bag.AddItem(item,got,inc,out rest,false);
            Stock.Return(item,got-moved,rest);
            if(moved>0)lent[item]=Lent(item)+moved;
            return moved;
        }
        // Loans shrink with use, so goods the player adds later are never taken away.
        void Clamp(int item,int have){int n=Lent(item);if(n>have){if(have>0)lent[item]=have;else Close(item);}}
        void Close(int item){lent.Remove(item);Stock.Close(item);}
        int Room(int item){
            int stack=Stack(item),room=0,free=-Reserve;
            for(int i=0;i<Bag.size;i++){
                var g=Bag.grids[i];
                if(g.count>0){if(g.itemId==item)room+=Math.Max(0,stack-g.count);}
                else if(g.filter==item)room+=stack;
                else if(g.filter==0)free++;
            }
            // A single selected building may still use the last free slot.
            if(free<=0 && free+Reserve>0 && Bag.GetItemCount(item)==0)free=1;
            return room+Math.Max(0,free)*stack;
        }
        // Returns what is left of every loan that is no longer needed.
        public void Settle(ICollection<int> needed){
            if(lent.Count==0)return;
            foreach(int item in new List<int>(lent.Keys)){
                Clamp(item,Bag.GetItemCount(item));
                int left=Lent(item);
                if(left==0 || needed.Contains(item))continue;
                int inc;int got=Bag.TakeItem(item,left,out inc);
                Stock.Return(item,got,inc);Close(item);
            }
        }
    }
}
