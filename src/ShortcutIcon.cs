using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace LightDrawer {
    internal static class ShortcutIcon {
        // Steam writes InternetShortcut files. Only read the local icon; never
        // resolve the URL, run the shortcut, or request an external image.
        internal static BitmapSource Read(string path,out bool game) {
            game=false;
            try {
                if(new FileInfo(path).Length>65536)return null;
                string icon=null;
                bool section=false;
                using(var input=new StreamReader(path,Encoding.UTF8,true)) {
                    string line;
                    while((line=input.ReadLine())!=null) {
                        line=line.Trim();
                        if(line.StartsWith("[")) {
                            section=String.Equals(line,"[InternetShortcut]",StringComparison.OrdinalIgnoreCase);
                            continue;
                        }
                        if(!section)continue;
                        int eq=line.IndexOf('=');
                        if(eq<1)continue;
                        string name=line.Substring(0,eq).Trim();
                        string value=line.Substring(eq+1).Trim().Trim('"');
                        if(String.Equals(name,"IconFile",StringComparison.OrdinalIgnoreCase))icon=value;
                        if(String.Equals(name,"URL",StringComparison.OrdinalIgnoreCase))
                            game=value.StartsWith("steam://",StringComparison.OrdinalIgnoreCase);
                    }
                }
                if(String.IsNullOrWhiteSpace(icon))return null;
                icon=Environment.ExpandEnvironmentVariables(icon);
                if(icon.Length<4 || icon[1]!=':' || (icon[2]!='\\' && icon[2]!='/') ||
                   !icon.EndsWith(".ico",StringComparison.OrdinalIgnoreCase) ||
                   new DriveInfo(icon.Substring(0,1)).DriveType!=DriveType.Fixed)return null;
                using(var file=new FileStream(icon,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete)) {
                    if(file.Length>8*1024*1024)return null;
                    var decoder=new IconBitmapDecoder(file,BitmapCreateOptions.PreservePixelFormat,BitmapCacheOption.OnLoad);
                    var frame=decoder.Frames.OrderBy(f=>f.PixelWidth>=64 ? f.PixelWidth-64 : 512-f.PixelWidth)
                        .ThenByDescending(f=>f.Format.BitsPerPixel).First();
                    var bitmap=new FormatConvertedBitmap(frame,PixelFormats.Pbgra32,null,0);
                    bitmap.Freeze();
                    return bitmap;
                }
            } catch(Exception ex) {
                System.Diagnostics.Debug.WriteLine(ex);
                return null;
            }
        }

        internal static ImageSource GameFallback() {
            var shapes=new DrawingGroup();
            using(var drawing=shapes.Open()) {
                drawing.DrawRoundedRectangle(UI.Brush("#305690"),null,new System.Windows.Rect(0,0,24,24),6,6);
                var pen=new Pen(UI.Brush("#DCFCFF"),1.6){StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round};
                drawing.DrawGeometry(null,pen,Geometry.Parse("M4,9 Q5,5 9,7 L15,7 Q19,5 20,9 L21,16 Q21,20 18,18 L15,15 H9 L6,18 Q3,20 3,16 Z M6,11 H10 M8,9 V13 M15,12 h0.3 M18,10 h0.3"));
            }
            var image=new DrawingImage(shapes);
            image.Freeze();
            return image;
        }
    }
}
