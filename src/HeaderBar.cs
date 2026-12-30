using System;
using System.Collections.Generic;
using UnityEngine;

namespace AE {
    internal struct ItemAction {
        internal string Text;
        internal int Width;
        internal bool Active;
        internal Action Handler;
    }
    // Controls in the title row of a vanilla window. State and buttons never share a
    // plate. A narrow row drops the state first and pages through the buttons last.
    internal static class HeaderBar {
        const int Gap=6,High=HeaderLayout.Height,Next=22;
        public static void Paint(Dock d,int width,List<ItemAction> actions,string state,bool good,int icon,int page,Func<Action,Action> wrap,Action turn){
            int used=0;foreach(var a in actions)used+=a.Width+Gap;used-=Gap;
            int text=Math.Max(48,state.Length*14+7);
            if(used<=width){
                int start=width-used,room=start-Gap;
                if(room>=text+26){d.Icon(start-Gap-text-25,0,22,icon);d.Label(start-Gap-text,0,text,High,state,good?Dock.Active:Dock.Gold,13);}
                else if(room>=text)d.Label(start-Gap-text,0,text,High,state,good?Dock.Active:Dock.Gold,13);
                foreach(var a in actions){d.ActionAt(start,0,a.Width,High,a.Text,wrap(a.Handler),a.Active);start+=a.Width+Gap;}
                return;
            }
            var one=actions[page%actions.Count];int w=Math.Min(one.Width,width-Next-Gap),x=width-Next-Gap-w;
            if(x-Gap>=text)d.Label(x-Gap-text,0,text,High,state,good?Dock.Active:Dock.Gold,13);
            d.ActionAt(x,0,w,High,one.Text,wrap(one.Handler),one.Active);
            d.ActionAt(width-Next,0,Next,High,"›",wrap(turn));
        }
    }
}
