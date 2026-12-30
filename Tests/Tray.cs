using System;
using AE;
// Placement of the native pictures: they must cover exactly the wanted cells.
class Trays {
    static void Main(){
        bool[] mask=new bool[40];for(int i=15;i<40;i++)mask[i]=true;
        Cover(mask,10,3,"native inventory 25 empty panels");
        mask[15]=mask[16]=mask[17]=false;mask[10]=true;
        Cover(mask,10,4,"miner inventory redraw with mid-row gap");
        Cover(new bool[73],12,0,"full inventory shows no panel");
        foreach(var g in new[]{new ListLayout(122,36,6,6,2),new ListLayout(142,36,6,1,-1),new ListLayout(124,42,7,9,-1),new ListLayout(122,58,5,5,1)}){
            if(g.Top+g.Height-4>424 || ListLayout.Left+ListLayout.Width>TerminalSize.Width)throw new Exception("list tray extent");
            for(int i=0;i<g.Used;i++)if(g.SlotY(i)<g.Y(i) || g.SlotY(i)+g.Slot>g.Y(i)+g.Pitch || g.Y(i)+g.Pitch>g.Top+g.Height)throw new Exception("list cell");
        }
        Console.WriteLine("OK list trays keep every row and cell inside");
        foreach(int fuels in new[]{0,5,6,17}){
            int end=FuelGrid.WellY+FuelGrid.WellHeight(fuels);
            for(int i=0;i<=fuels;i++)if(FuelGrid.X(i)<FuelGrid.WellX || FuelGrid.X(i)+FuelGrid.Tile>FuelGrid.WellX+FuelGrid.WellWidth || FuelGrid.Y(i)<FuelGrid.WellY || FuelGrid.Y(i)+FuelGrid.PitchY>end)throw new Exception("fuel cell");
            if(end>FuelGrid.Height(fuels)-36)throw new Exception("fuel cells reach the footer");
        }
        Console.WriteLine("OK fuel picker holds all cells above its footer");
    }
    static void Cover(bool[] mask,int columns,int runs,string label){
        var seen=new bool[mask.Length];var list=SlotLayout.Runs(mask,columns);
        foreach(var r in list){
            if(r[0]+r[2]>columns)throw new Exception(label+" leaves its row");
            for(int k=0;k<r[2];k++){int i=r[1]*columns+r[0]+k;if(seen[i])throw new Exception(label+" twice");seen[i]=true;}
        }
        for(int i=0;i<mask.Length;i++)if(seen[i]!=mask[i])throw new Exception(label+" cell "+i);
        if(list.Count!=runs)throw new Exception(label+" runs "+list.Count);
        Console.WriteLine("OK "+label);
    }
}
