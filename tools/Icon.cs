using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;

static class IconBuilder {
    public static void Main() {
        using(var bitmap=new Bitmap(128,128))
        using(var g=Graphics.FromImage(bitmap))
        using(var stream=new MemoryStream())
        using(var output=new BinaryWriter(File.Create("build/LightDrawer.ico"))) {
            g.SmoothingMode=SmoothingMode.AntiAlias;
            using(var path=new GraphicsPath())
            using(var fill=new LinearGradientBrush(new Rectangle(0,0,128,128),Color.FromArgb(59,98,172),Color.FromArgb(13,27,59),65f)) {
                path.AddArc(4,4,54,54,180,90);
                path.AddArc(70,4,54,54,270,90);
                path.AddArc(70,70,54,54,0,90);
                path.AddArc(4,70,54,54,90,90);
                path.CloseFigure();
                g.FillPath(fill,path);
            }
            using(var p=new Pen(Color.FromArgb(147,226,255),9)) {
                p.LineJoin=LineJoin.Round;
                p.StartCap=p.EndCap=LineCap.Round;
                g.DrawLines(p,new[]{new Point(28,61),new Point(41,33),new Point(87,33),new Point(100,61)});
                p.Color=Color.White;
                g.DrawPolygon(p,new[]{new Point(28,61),new Point(49,61),new Point(55,71),new Point(73,71),new Point(79,61),new Point(100,61),new Point(100,94),new Point(28,94)});
            }
            bitmap.Save(stream,System.Drawing.Imaging.ImageFormat.Png);
            output.Write((short)0);output.Write((short)1);output.Write((short)1);
            output.Write((byte)128);output.Write((byte)128);output.Write((short)0);
            output.Write((short)1);output.Write((short)32);
            output.Write((int)stream.Length);output.Write(22);output.Write(stream.ToArray());
        }
    }
}
