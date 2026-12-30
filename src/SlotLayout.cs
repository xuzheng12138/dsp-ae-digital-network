using System;
using System.Collections.Generic;
namespace AE {
    internal static class TerminalSize {public const int Width=550,Height=470;}
    internal struct HeaderLayout {
        public const int Height=22;
        public readonly int X,Y,Width;
        public bool Compact {get{return Width<252;}}
        // Corner: extra room for windows with a third button beside the close button.
        public HeaderLayout(int hostWidth,int titleWidth,int corner=0){
            hostWidth-=corner;
            int left=Math.Max(92,titleWidth+38),right=hostWidth-102;
            int available=right-left;
            Width=available<66?0:Math.Min(336,available);
            X=right-Width;Y=33;
        }
        public int ButtonSpace(int count){
            if(!Compact)return Width-42;
            return Width-(count>1?24:0);
        }
    }
    // Cells of the fuel picker. The first one is the automatic choice.
    internal static class FuelGrid {
        public const int Columns=6,PitchX=64,PitchY=68,Left=14,Top=44,Tile=46,Width=2*Left+Columns*PitchX;
        // The recessed area around the cells.
        public const int WellX=8,WellY=38,WellWidth=Width-16;
        public static int WellHeight(int fuels){return Height(fuels)-WellY-40;}
        public static int Height(int fuels){return Top+(fuels+Columns)/Columns*PitchY+42;}
        public static int X(int cell){return Left+cell%Columns*PitchX+(PitchX-Tile)/2;}
        public static int Y(int cell){return Top+cell/Columns*PitchY;}
    }
    // Rows of a list page, set in the same tray as the stock grid.
    internal struct ListLayout {
        public const int Left=21,Width=508,SlotX=29;
        public readonly int Top,Pitch,Rows,Used,Selected,Slot;
        public int Height {get{return Rows*Pitch+8;}}
        public ListLayout(int top,int pitch,int rows,int used,int selected){
            Top=top;Pitch=pitch;Rows=rows;Used=Math.Min(rows,used);Selected=selected;Slot=Math.Min(40,pitch-6);
        }
        public int Y(int row){return Top+row*Pitch;}
        public int SlotY(int row){return Y(row)+(Pitch-Slot)/2;}
        public bool Same(ListLayout o){return Top==o.Top && Pitch==o.Pitch && Rows==o.Rows && Used==o.Used && Selected==o.Selected;}
    }
    internal struct SlotLayout {
        public readonly int Columns,Rows,Pitch,Inset,Left,Top;
        public int Tile {get{return Pitch-2*Inset;}}
        public int Count {get{return Columns*Rows;}}
        public int Width {get{return Columns*Pitch;}}
        public int Height {get{return Rows*Pitch;}}
        public static readonly SlotLayout Stock=new SlotLayout(10,4,50,2,25,127);
        public static SlotLayout Player(int columns,int size){return new SlotLayout(columns,(size+columns-1)/columns,50,2,0,0);}
        SlotLayout(int columns,int rows,int pitch,int inset,int left,int top){
            Columns=columns;Rows=rows;Pitch=pitch;Inset=inset;Left=left;Top=top;
        }
        public int X(int i){return Left+Inset+i%Columns*Pitch;}
        public int Y(int i){return Top+Inset+i/Columns*Pitch;}
        public int Selection(int size,int page,int current){
            int first=page*Count;
            if(size<=first||page<0)return -1;
            return current>=first&&current<Math.Min(size,first+Count)?current:first;
        }
        // Blocks of neighbouring cells in one row: column, row, length.
        public static List<int[]> Runs(bool[] cells,int columns){
            var list=new List<int[]>();
            for(int i=0;i<cells.Length;i++){
                if(!cells[i])continue;
                if(i%columns>0 && cells[i-1])list[list.Count-1][2]++;else list.Add(new[]{i%columns,i/columns,1});
            }
            return list;
        }
        public static bool DrawEmpty(int index,int size,int count,int filter){
            return index>=0 && index<size && count==0 && filter==0;
        }
    }
}
