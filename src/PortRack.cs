using System;

namespace AE {
    // Refills the filtered cells of a depot from the network.
    public static class PortRack {
        // The vanilla "bans" slider closes cells from the end for belts, sorters
        // and everything else that is not the player's hand.
        public static int Open(StorageComponent box){
            return Math.Max(0,Math.Min(box.size,box.size-box.bans));
        }
        public static int Refill(Vault stock,StorageComponent box,int budget){
            int moved=0,open=Open(box);
            for(int i=0;i<open && moved<budget;i++){
                var g=box.grids[i];int item=g.filter;
                if(item<=0 || (g.count>0 && g.itemId!=item))continue;
                int want=Math.Min(budget-moved,g.stackSize-g.count);
                if(want<=0 || stock.Get(item)==0)continue;
                int points,rem;
                int sent=stock.Take(item,want,out points);
                int add=box.AddItem(item,sent,i,1,points,out rem);
                if(add<sent)stock.Return(item,sent-add,rem);
                moved+=add;
            }
            return moved;
        }
    }
}
