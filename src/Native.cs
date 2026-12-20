using System;
using System.IO;
using System.Text;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace LightDrawer {
    internal static class Native {
        [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(System.Drawing.Point point);
        [DllImport("user32.dll")] static extern IntPtr GetAncestor(IntPtr window,uint flag);
        public static bool OnDesktop() {
            IntPtr hit=WindowFromPoint(System.Windows.Forms.Cursor.Position);
            var name=new StringBuilder(128);
            GetClassName(GetAncestor(hit,2),name,128);
            return name.ToString()=="Progman" || name.ToString()=="WorkerW";
        }
        [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetClassName(IntPtr h,StringBuilder cls,int n);
        [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h,out Box rect);
        [StructLayout(LayoutKind.Sequential)] struct Box { public int l,t,r,b; }
        [DllImport("user32.dll")] static extern bool DestroyIcon(IntPtr icon);
        [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)] struct Info {
            public IntPtr icon;
            public int index;
            public uint attributes;
            [MarshalAs(UnmanagedType.ByValTStr,SizeConst=260)] public string name;
            [MarshalAs(UnmanagedType.ByValTStr,SizeConst=80)] public string type;
        }
        [DllImport("shell32.dll",CharSet=CharSet.Unicode)] static extern IntPtr SHGetFileInfo(string path,uint attrs,out Info info,uint bytes,uint flags);
        [DllImport("shell32.dll",CharSet=CharSet.Unicode)] static extern int SHCreateItemFromParsingName(string path,IntPtr context,ref Guid iid,[MarshalAs(UnmanagedType.Interface)] out IImageFactory factory);
        [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr obj);
        [StructLayout(LayoutKind.Sequential)] struct Pixels { public int w,h; }
        [ComImport,InterfaceType(ComInterfaceType.InterfaceIsIUnknown),Guid("BCC18B79-BA16-442F-80C4-8A59C30C463B")]
        interface IImageFactory {
            [PreserveSig] int GetImage(Pixels size,int flags,out IntPtr bitmap);
        }

        // Shell icons only, never read document thumbnails. Release the native handles
        // after transferring the pixels to a frozen WPF image.
        public static ImageSource Icon(string path) {
            if(path.StartsWith(@"\\",StringComparison.Ordinal)) return null;
            if(String.Equals(Path.GetExtension(path),".url",StringComparison.OrdinalIgnoreCase)) {
                bool game;
                var local=ShortcutIcon.Read(path,out game);
                if(local!=null)return local;
                // A missing Steam icon should not be cached as a blank system document.
                if(game)return ShortcutIcon.GameFallback();
            }
            var id=typeof(IImageFactory).GUID;
            IImageFactory factory;
            if(SHCreateItemFromParsingName(path,IntPtr.Zero,ref id,out factory)==0 && factory!=null) {
                IntPtr bitmap=IntPtr.Zero;
                try {
                    if(factory.GetImage(new Pixels{w=64,h=64},4,out bitmap)==0 && bitmap!=IntPtr.Zero) {
                        var image=Imaging.CreateBitmapSourceFromHBitmap(bitmap,IntPtr.Zero,Int32Rect.Empty,BitmapSizeOptions.FromEmptyOptions());
                        // Shell returns premultiplied BGRA, even if WPF reads the HBITMAP as BGR32.
                        if(image.Format.BitsPerPixel==32) {
                            int stride=image.PixelWidth*4;
                            var data=new byte[stride*image.PixelHeight];
                            image.CopyPixels(data,stride,0);
                            bool alpha=false;
                            for(int i=3;i<data.Length;i+=4) if(data[i]!=0) {alpha=true;break;}
                            if(alpha) {
                                var rgba=BitmapSource.Create(image.PixelWidth,image.PixelHeight,96,96,PixelFormats.Pbgra32,null,data,stride);
                                rgba.Freeze();
                                return rgba;
                            }
                        }
                    }
                } finally {
                    if(bitmap!=IntPtr.Zero) DeleteObject(bitmap);
                    Marshal.ReleaseComObject(factory);
                }
            }
            Info info;
            SHGetFileInfo(path,0,out info,(uint)Marshal.SizeOf(typeof(Info)),0x100);
            if(info.icon==IntPtr.Zero) return null;
            try {
                var image=Imaging.CreateBitmapSourceFromHIcon(info.icon,Int32Rect.Empty,BitmapSizeOptions.FromEmptyOptions());
                image.Freeze();
                return image;
            } finally {DestroyIcon(info.icon);}
        }
        public static bool ShouldHide(IntPtr self,bool desktopOnly) {
            var w=GetForegroundWindow();
            if(w==self || w==IntPtr.Zero) return false;
            var name=new StringBuilder(128);
            GetClassName(w,name,128);
            string cls=name.ToString();
            if(cls=="Progman" || cls=="WorkerW" || cls=="Shell_TrayWnd" || cls=="#32768") return false;
            if(desktopOnly) return true;
            Box rect;
            var screen=System.Windows.Forms.Screen.PrimaryScreen.Bounds;
            return GetWindowRect(w,out rect) && rect.l<=screen.Left && rect.r>=screen.Right &&
                   rect.t<=screen.Top && rect.b>=screen.Bottom;
        }
    }
}
