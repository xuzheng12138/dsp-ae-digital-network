using System;
using AE;
class GridContract {
    static void Verify(bool x,string s){if(!x)throw new Exception(s);Console.WriteLine("OK "+s);}
    static void Main(){
        var stock=SlotLayout.Stock;
        Verify(stock.Count==40 && stock.Columns==10 && stock.Rows==4,"stock grid always has forty cells");
        Verify(stock.X(0)==27 && stock.Y(0)==129 && stock.Tile==46 && stock.Pitch==50 && stock.X(39)+stock.Tile==523 && stock.Y(39)+stock.Tile==325,"stock tray matches the native ten-column inventory");
        int empty=0;
        for(int i=0;i<40;i++)if(SlotLayout.DrawEmpty(i,40,i<15?1:0,0))empty++;
        Verify(empty==25,"15 occupied slots leave all 25 empty backplates visible");
        Verify(SlotLayout.DrawEmpty(10,40,0,0) && !SlotLayout.DrawEmpty(11,40,1,0) && !SlotLayout.DrawEmpty(39,40,0,1101) && !SlotLayout.DrawEmpty(40,40,0,0),"gaps do not depend on item order and filters are preserved");
        Verify(stock.Selection(0,0,13)==-1 && stock.Selection(5,0,7)==0 && stock.Selection(85,2,82)==82 && stock.Selection(81,2,79)==80,"empty search, partial page and changing page selection");
        var large=SlotLayout.Player(12,73);
        Verify(large.Rows==7 && large.X(12)==2 && large.Y(12)==52 && large.Tile==46,"expanded inventory and native 50-unit pitch");
        Verify(SlotLayout.Player(10,40).Width==500 && SlotLayout.Player(10,40).Height==200,"native 10 x 4 layout matches reference");
        foreach(int w in new[]{288,340,370,480,550,750,1000})foreach(int name in new[]{55,100,146,183}){
            var band=new HeaderLayout(w,name);
            if(band.Width==0)continue;
            if(band.X<name+30 || band.X+band.Width>w-94 || band.Y<31 || band.Y+HeaderLayout.Height>56)
                throw new Exception("title/action collision");
            for(int actions=1;actions<=6;actions++)if(band.ButtonSpace(actions)<1)throw new Exception("no space");
        }
        var miner=new HeaderLayout(550,55);
        Verify(miner.Width>=300 && miner.Y+HeaderLayout.Height<=56,"550 wide miner fits inside title row");
        var box=new HeaderLayout(530,75,28);Verify(box.Width>0 && box.X+box.Width<=530-94-28,"depot title row leaves its sort button free");
        Verify(new HeaderLayout(308,92).Compact,"compact equipment action path");
        Verify(new HeaderLayout(215,170).Width==0,"no overlap on a completely occupied header");
    }
}
