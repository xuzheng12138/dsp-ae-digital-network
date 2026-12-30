using System;

namespace AE {
    // Moves the items on the player's cursor into the network.
    // Player.UseHandItems is unsafe here: it empties the hand but returns 0 when
    // everything is used. Player.SetHandItems is unsafe too: it first returns the hand
    // to the backpack, which would duplicate the goods. Store first, then write back exactly what is left.
    public static class HandStore {
        public static int Put(Vault stock,Player player){
            int id=player.inhandItemId,count=player.inhandItemCount,inc=Math.Max(0,player.inhandItemInc);
            if(id<=0 || count<=0)return 0;
            int got=stock.Put(id,count,inc);
            if(got<=0)return 0;
            player.SetHandItemCount_Unsafe(count-got);
            player.SetHandItemInc_Unsafe(inc-(int)((long)inc*got/count));
            if(got>=count)player.SetHandItemId_Unsafe(0);
            return got;
        }
    }
}
