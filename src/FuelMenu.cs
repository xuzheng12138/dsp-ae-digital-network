using System;
using System.Collections.Generic;
using UnityEngine;

namespace AE {
    internal sealed class FuelRow {
        public int Item,Stock;
        public string Name;
    }
    // Fuel picker of one generator, built like the vanilla item windows: framed panel,
    // item cells with the count in the corner. The offline preview draws the same code.
    internal static class FuelMenu {
        const int Width=FuelGrid.Width,PitchX=FuelGrid.PitchX,Tile=FuelGrid.Tile;
        public static int Selected(List<FuelRow> fuels,int chosen){
            for(int i=0;i<fuels.Count;i++)if(fuels[i].Item==chosen)return i+1;
            return 0;
        }
        public static void Paint(Dock d,List<FuelRow> fuels,int chosen,string state,int alike,bool all,Action<int> pick,Action share,Action close,Func<Action,Action> wrap){
            int cut=FuelGrid.Height(fuels.Count)-34;
            d.Title("选择燃料",wrap(close));d.Cells(fuels.Count,Selected(fuels,chosen));
            for(int i=0;i<=fuels.Count;i++){
                int x=FuelGrid.X(i),y=FuelGrid.Y(i),item=i==0?0:fuels[i-1].Item;bool on=item==chosen;
                d.ActionAt(x,y,Tile,Tile,"",wrap(delegate{pick(item);}),on,true);
                if(i==0)d.Label(x,y,Tile,Tile,"自动",on?Dock.Active:Dock.Ice,14,TextAnchor.MiddleCenter);
                else{
                    int n=fuels[i-1].Stock;d.Icon(x+3,y+1,40,item);
                    d.Label(x+1,y+29,43,17,TerminalView.Short(n),n==0?Dock.Gold:Dock.Ice,12,TextAnchor.MiddleRight);
                }
                d.Label(x-(PitchX-Tile)/2,y+Tile+1,PitchX,17,i==0?"烧余量":fuels[i-1].Name,on?Dock.Active:Dock.Muted,12,TextAnchor.MiddleCenter);
            }
            d.Label(18,cut,Width-190,24,state,Dock.Muted,13);
            d.ActionAt(Width-166,cut,150,24,all?"同型号 "+alike+" 台一起改":"只改这一台",wrap(share),all);
        }
    }
}
