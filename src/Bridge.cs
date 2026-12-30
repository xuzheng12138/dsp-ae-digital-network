namespace AE {
    // Entry points for companion plugins. All calls belong on the main thread.
    public static class Bridge {
        public static int Count(int item){return Plugin.BridgeCount(item);}
        // Takes up to the given amount and returns what was taken.
        public static int Take(int item,int amount){return Plugin.BridgeTake(item,amount);}
        // Stores everything, above the capacity if need be. False without a running network.
        public static bool Give(int item,int amount){return Plugin.BridgeGive(item,amount);}
        // Whether the machine is connected right now.
        public static bool Joined(int planet,int entity){return Plugin.BridgeJoined(planet,entity);}
    }
    public sealed partial class Plugin {
        static bool Bridged {get{return live!=null && Ready && !live.conflict && live.fault=="";}}
        internal static int BridgeCount(int item){if(!Bridged)return 0;lock(live.sync){int n=0;foreach(var v in live.Shelf(true))n+=v.Get(item);return n;}}
        internal static int BridgeTake(int item,int amount){if(!Bridged)return 0;int inc;lock(live.sync){var s=live.Shelf(true);return s.Count==0?0:new Shelves(s).Take(item,amount,out inc);}}
        internal static bool BridgeGive(int item,int amount){if(!Bridged)return false;lock(live.sync){var s=live.Shelf(true);if(s.Count==0)return false;s[0].Return(item,amount,0);}return true;}
        internal static bool BridgeJoined(int planet,int entity){if(!Bridged)return false;lock(live.sync){var m=live.MemberAt(planet,entity);return m!=null && m.Linked;}}
    }
}
