using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using AE;
// Packs the finished pictures under assets into the two icon resources and draws the overview.
class FactoryArt {
    static void Text(Graphics g,string s,float x,float y,int size,Color color,bool bold=false){
        using(var f=new Font("Microsoft YaHei UI",size,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel))
        using(var b=new SolidBrush(color))g.DrawString(s,f,b,x,y);
    }
    static void Pack(BinaryWriter output,Bitmap b){
        if(b.Width!=80 || b.Height!=80)throw new Exception("icon size");
        for(int y=79;y>=0;y--)for(int x=0;x<80;x++){var p=b.GetPixel(x,y);output.Write(p.R);output.Write(p.G);output.Write(p.B);output.Write(p.A);}
    }
    static void Main(){
        var bright=Color.FromArgb(227,243,247);var subdued=Color.FromArgb(158,190,207);
        using(var topics=new BinaryWriter(File.Create("build/Topics.bin")))
            foreach(var t in Research.All)using(var b=new Bitmap("assets/tech/"+t.Id+".png"))Pack(topics,b);
        using(var output=new BinaryWriter(File.Create("build/Icons.bin")))
        using(var wall=new Bitmap(1540,884))using(var g=Graphics.FromImage(wall)){
            g.Clear(Color.FromArgb(8,19,30));g.SmoothingMode=SmoothingMode.AntiAlias;g.InterpolationMode=InterpolationMode.HighQualityBicubic;
            g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
            Text(g,"AE",34,12,56,Color.FromArgb(104,248,207),true);
            Text(g,"Network buildings",145,32,31,bright,true);
            Text(g,"0.12.1    /    10 buildings",1226,43,19,subdued);
            for(int i=0;i<10;i++){
                Device d=Devices.All[i];
                int col=i==8||i==9?4:i%4,row=i==8?0:i>=4?1:0;
                int x=34+296*col,y=103+348*row;
                Color accent=Color.FromArgb(255,Color.FromArgb(Shape.Accent(i)));
                using(var bg=new SolidBrush(Color.FromArgb(16,34,49)))g.FillRectangle(bg,x,y,284,333);
                using(var pen=new Pen(accent,3))g.DrawLine(pen,x+18,y+19,x+65,y+19);
                using(var img=new Bitmap("assets/buildings/"+d.Item+".png"))g.DrawImage(img,x+21,y+8,242,242);
                using(var icon=new Bitmap("assets/buildings/icon-"+d.Item+".png"))Pack(output,icon);
                string line=d.Kind==Kind.Core?"Coverage  /  "+(Net.Range[d.Level]>=Net.Global?"whole planet":Net.Range[d.Level]+" m"):
                    d.Kind==Kind.Drive?Net.Capacity[d.Level].ToString("N0")+" items":d.Kind==Kind.Node?"+40 to 100 m coverage":"Belt input and supply";
                Text(g,d.English,x+20,y+254,19,bright,true);Text(g,line,x+21,y+292,15,accent);
            }
            Text(g,"Storage build category.   Try any building in sandbox or unlock and craft it in a normal game.",34,818,20,subdued);
            Text(g,"Rendered from the shipped meshes and maps",1130,819,17,subdued);
            wall.Save("build/AE-Buildings.png",ImageFormat.Png);
        }
        if(new FileInfo("build/Icons.bin").Length!=256000 || new FileInfo("build/Topics.bin").Length!=25600*12)throw new Exception("bad atlas");
    }
}
