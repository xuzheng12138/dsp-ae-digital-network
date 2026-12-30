using System;
using System.Collections.Generic;

namespace AE {
    // Lets the replicator use network goods. The vanilla crafting code stays in charge:
    // missing items are lent to the backpack, the game queues the task from there, and
    // whatever it did not consume goes straight back.
    public sealed class HandCraft {
        readonly IStock stock;readonly StorageComponent bag;readonly GameHistoryData history;
        readonly Dictionary<int,int> bagLeft=new Dictionary<int,int>(),netLeft=new Dictionary<int,int>(),spare=new Dictionary<int,int>();
        // Items to lend for the last successful plan.
        readonly Dictionary<int,int> need=new Dictionary<int,int>();
        Dictionary<int,int> before;
        public int Lent {get;private set;}
        public HandCraft(IStock vault,StorageComponent package,GameHistoryData unlocks){stock=vault;bag=package;history=unlocks;}

        static int Pull(Dictionary<int,int> pool,int item,int available,int want){
            int have;if(!pool.TryGetValue(item,out have))have=available;
            int got=Math.Min(have,want);pool[item]=have-got;return got;
        }
        bool Can(RecipeProto r){
            return r!=null && r.Handcraft && r.Items!=null && r.ItemCounts!=null && history.RecipeUnlocked(r.ID);
        }
        // Backpack first, then finished goods from the network, then crafting the part by hand.
        bool Craft(RecipeProto r,int count,int depth){
            if(depth>16 || !Can(r))return false;
            for(int i=0;i<r.Items.Length;i++){
                int item=r.Items[i];long total=(long)r.ItemCounts[i]*count;
                if(total>1000000)return false;
                int left=(int)total;
                left-=Pull(spare,item,0,left);
                left-=Pull(bagLeft,item,bag.GetItemCount(item),left);
                int lend=Pull(netLeft,item,stock.Get(item),left);
                if(lend>0){int old;need.TryGetValue(item,out old);need[item]=old+lend;left-=lend;}
                if(left<=0)continue;
                var proto=LDB.items.Select(item);
                if(proto==null || proto.handcraft==null || proto.handcraftProductCount<1)return false;
                int batches=(left+proto.handcraftProductCount-1)/proto.handcraftProductCount;
                if(!Craft(proto.handcraft,batches,depth+1))return false;
                int extra;spare.TryGetValue(item,out extra);spare[item]=extra+batches*proto.handcraftProductCount-left;
            }
            return true;
        }
        bool Fits(){
            int free=0;
            for(int i=0;i<bag.size;i++)if(bag.grids[i].count==0 && bag.grids[i].filter==0)free++;
            foreach(var p in need){
                int stack=Math.Max(1,StorageComponent.itemStackCount[p.Key]),room=0;
                for(int i=0;i<bag.size;i++){
                    var g=bag.grids[i];
                    if(g.count>0 && g.itemId==p.Key)room+=Math.Max(0,stack-g.count);
                    else if(g.count==0 && g.filter==p.Key)room+=stack;
                }
                if(p.Value>room)free-=(p.Value-room+stack-1)/stack;
            }
            return free>=0;
        }
        public bool Plan(RecipeProto r,int count){
            bagLeft.Clear();netLeft.Clear();spare.Clear();need.Clear();
            return count>0 && Craft(r,count,0) && Fits();
        }
        public int Max(RecipeProto r,int limit){
            int low=0,high=Math.Max(0,limit);
            while(low<high){int mid=low+(high-low+1)/2;if(Plan(r,mid))low=mid;else high=mid-1;}
            return low;
        }
        public void Lend(RecipeProto r,int count){
            Lent=0;before=null;
            if(!Plan(r,count) || need.Count==0)return;
            before=new Dictionary<int,int>();
            foreach(var p in need){
                before[p.Key]=bag.GetItemCount(p.Key);
                int inc,rest;int got=stock.Take(p.Key,p.Value,out inc);
                int moved=bag.AddItem(p.Key,got,inc,out rest,false);
                stock.Return(p.Key,got-moved,rest);Lent+=moved;
            }
        }
        // Always runs after the vanilla call, whether it queued the task, refused or failed.
        public void Settle(){
            if(before==null)return;
            foreach(var p in before){
                int over=bag.GetItemCount(p.Key)-p.Value;
                if(over<=0)continue;
                int inc;int got=bag.TakeItem(p.Key,over,out inc);
                stock.Return(p.Key,got,inc);Lent-=got;
            }
            before=null;
        }
    }
}
