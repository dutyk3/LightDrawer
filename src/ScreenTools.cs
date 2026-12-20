using System;

using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;
using Drawing=System.Drawing;
using Forms=System.Windows.Forms;

namespace LightDrawer {
    sealed class ScreenSelection:Window {
        readonly string mode;
        readonly BitmapSource screen;
        readonly Drawing.Rectangle bounds;
        readonly Rectangle dim=new Rectangle{Fill=UI.Brush("#08182A",.38)};
        readonly Rectangle box=new Rectangle{Stroke=UI.Brush("#74FFE1"),StrokeThickness=1.5};
        readonly Border hint;
        readonly TextBlock label=UI.Text("",14,"#F6FAFF",true);
        readonly Border swatch=new Border{CornerRadius=new CornerRadius(6),Width=26,Height=26,Margin=new Thickness(0,0,10,0)};
        Point? start;
        public BitmapSource Crop {get;private set;}
        public string Hex {get;private set;}
        public Drawing.Point Target {get;private set;}
        internal static BitmapSource Capture(Drawing.Rectangle area) {
            using(var bmp=new Drawing.Bitmap(area.Width,area.Height,Drawing.Imaging.PixelFormat.Format32bppRgb)) {
                using(var g=Drawing.Graphics.FromImage(bmp))
                    g.CopyFromScreen(area.Location,Drawing.Point.Empty,area.Size,Drawing.CopyPixelOperation.SourceCopy);
                var bits=bmp.LockBits(new Drawing.Rectangle(Drawing.Point.Empty,bmp.Size),
                    Drawing.Imaging.ImageLockMode.ReadOnly,bmp.PixelFormat);
                try {
                    var source=BitmapSource.Create(area.Width,area.Height,96,96,PixelFormats.Bgr32,null,bits.Scan0,
                        bits.Stride*area.Height,bits.Stride);
                    source.Freeze();return source;
                } finally {bmp.UnlockBits(bits);}
            }
        }
        public ScreenSelection(string tool,Matrix scale) {
            mode=tool;
            bounds=Forms.Screen.FromPoint(Forms.Cursor.Position).Bounds;
            UI.Configure(this);Topmost=true;Cursor=Cursors.Cross;WindowStartupLocation=WindowStartupLocation.Manual;
            Left=bounds.Left*scale.M11;Top=bounds.Top*scale.M22;
            Width=bounds.Width*scale.M11;Height=bounds.Height*scale.M22;
            var canvas=new Canvas{Background=UI.Brush("#162D42",.04)};
            Content=canvas;
            if(mode!="ontop") {
                screen=Capture(bounds);
                var photo=new Image{Source=screen,Width=Width,Height=Height,Stretch=Stretch.Fill};
                RenderOptions.SetBitmapScalingMode(photo,BitmapScalingMode.NearestNeighbor);
                canvas.Children.Add(photo);
            }
            bool region=tool=="sticker";
            if(region) {
                dim.Width=Width;dim.Height=Height;
                canvas.Children.Add(dim);canvas.Children.Add(box);
            }
            label.Text=(region?L.T("框选后贴在屏幕上"):L.T("点击窗口置顶或取消置顶"))+L.T("   ·   Esc 取消");
            var bar=new StackPanel{Orientation=Orientation.Horizontal};
            if(mode=="picker")bar.Children.Add(swatch);
            bar.Children.Add(label);
            hint=new Border{Child=bar,CornerRadius=new CornerRadius(10),Background=UI.Brush("#132942",.97),
                Padding=new Thickness(14,9,14,9),IsHitTestVisible=false};
            canvas.Children.Add(hint);
            Loaded+=(s,e)=>{Activate();Update(Mouse.GetPosition(this));};
            PreviewKeyDown+=(s,e)=>{if(e.Key==Key.Escape)Close();};
            MouseRightButtonUp+=(s,e)=>Close();
            MouseMove+=(s,e)=>Update(e.GetPosition(this));
            MouseLeftButtonDown+=(s,e)=>{
                var p=e.GetPosition(this);
                if(region) {start=p;CaptureMouse();Update(p);return;}
                var pixel=Pixel(p);
                Target=new Drawing.Point(bounds.X+pixel.X,bounds.Y+pixel.Y);
                if(tool=="picker")Hex=ReadHex(screen,pixel.X,pixel.Y);
                DialogResult=true;
            };
            MouseLeftButtonUp+=(s,e)=>{
                if(!start.HasValue)return;
                ReleaseMouseCapture();
                var a=Pixel(start.Value);var b=Pixel(e.GetPosition(this));
                start=null;
                var area=Region(a,b);
                if(area.Width<3 || area.Height<3) {box.Width=box.Height=0;dim.Clip=null;label.Text=L.T("请拖动框选更大的区域   ·   Esc 取消");return;}
                Crop=Extract(screen,area);
                DialogResult=true;
            };
        }
        internal static Int32Rect Region(Drawing.Point a,Drawing.Point b) {
            return new Int32Rect(Math.Min(a.X,b.X),Math.Min(a.Y,b.Y),Math.Abs(a.X-b.X)+1,Math.Abs(a.Y-b.Y)+1);
        }
        // A CroppedBitmap would retain the complete monitor in every sticker.
        internal static BitmapSource Extract(BitmapSource image,Int32Rect area) {
            int stride=area.Width*4;
            var pixels=new byte[stride*area.Height];
            image.CopyPixels(area,pixels,stride,0);
            var result=BitmapSource.Create(area.Width,area.Height,96,96,image.Format,null,pixels,stride);
            result.Freeze();return result;
        }
        internal static string ReadHex(BitmapSource image,int x,int y) {
            var pixel=new byte[4];
            image.CopyPixels(new Int32Rect(x,y,1,1),pixel,4,0);
            return String.Format("#{0:X2}{1:X2}{2:X2}",pixel[2],pixel[1],pixel[0]);
        }
        Drawing.Point Pixel(Point p) {
            return new Drawing.Point((int)WheelLayout.Limit(p.X*bounds.Width/ActualWidth,0,bounds.Width-1),
                (int)WheelLayout.Limit(p.Y*bounds.Height/ActualHeight,0,bounds.Height-1));
        }
        void Update(Point p) {
            if(!IsLoaded)return;
            if(mode=="picker") {
                var pixel=Pixel(p);
                string color=ReadHex(screen,pixel.X,pixel.Y);
                swatch.Background=UI.Brush(color);
                label.Text=color+L.T("   ·   单击复制   ·   Esc 取消");
            } else if(start.HasValue) {
                var rect=new Rect(start.Value,p);
                box.Width=rect.Width;box.Height=rect.Height;
                Canvas.SetLeft(box,rect.X);Canvas.SetTop(box,rect.Y);
                dim.Clip=new CombinedGeometry(GeometryCombineMode.Exclude,
                    new RectangleGeometry(new Rect(0,0,Width,Height)),new RectangleGeometry(rect));
                var area=Region(Pixel(start.Value),Pixel(p));
                label.Text=area.Width+" × "+area.Height+L.T("   ·   松开贴图");
            }
            Canvas.SetLeft(hint,Math.Max(4,p.X+340>Width?p.X-330:p.X+20));
            Canvas.SetTop(hint,Math.Max(4,p.Y+80>Height?p.Y-66:p.Y+20));
        }
    }

    sealed partial class Drawer {
        void SelectScreen(string mode) {
            var m=PresentationSource.FromVisual(this).CompositionTarget.TransformFromDevice;
            var selection=new ScreenSelection(mode,m);
            if(selection.ShowDialog()!=true || closed)return;
            if(mode=="ontop") {
                Flash(WindowTools.Toggle(selection.Target)?L.T("已置顶 · 再选一次取消"):L.T("已取消置顶"));
            } else if(mode=="picker") {
                Clipboard.SetText(selection.Hex);Flash(L.T("已复制  ")+selection.Hex);
            } else if(mode=="sticker") {
                var sticker=new Sticker(selection.Crop);
                ToolUI.Place(sticker);sticker.Show();
            }
        }
        static void Flash(string message) {
            var w=new Window{Width=260,Height=52,Topmost=true,ShowActivated=false,IsHitTestVisible=false};
            UI.Configure(w);
            var label=UI.Text(message,14,"#93F8E2",true);
            label.TextAlignment=TextAlignment.Center;
            w.Content=new Border{Child=label,Background=UI.Brush("#132943",.97),CornerRadius=new CornerRadius(14)};
            ToolUI.Place(w);w.Show();
            var timer=new DispatcherTimer{Interval=TimeSpan.FromSeconds(1.1)};
            timer.Tick+=(s,e)=>{timer.Stop();w.Close();};
            w.Closed+=(s,e)=>timer.Stop();timer.Start();
        }
    }
}
