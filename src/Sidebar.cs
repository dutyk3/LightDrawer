using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace LightDrawer {
    sealed partial class Drawer {
        readonly TranslateTransform railSlide=new TranslateTransform();
        bool railHidden;
        int railIdle;
        internal bool RailHidden {get{return railHidden;}}
        void SetRailHidden(bool hide,bool instant=false) {
            if(railHidden==hide && !instant)return;
            railHidden=hide;
            railIdle=0;
            if(hide)hover=null;
            double distance=(model.LeftEdge?-1:1)*(rail.Width+4);
            double current=railSlide.X;
            double target=hide?distance:0;
            rail.IsHitTestVisible=!hide;
            rail.Visibility=Visibility.Visible;
            railSlide.BeginAnimation(TranslateTransform.XProperty,null);
            railSlide.X=target;
            if(instant || preview || hidden || !SystemParameters.ClientAreaAnimation) {
                if(hide)rail.Visibility=Visibility.Hidden;
                return;
            }
            var move=new DoubleAnimation(current,target,TimeSpan.FromMilliseconds(hide?155:125)){
                EasingFunction=new CubicEase{EasingMode=EasingMode.EaseOut},FillBehavior=FillBehavior.Stop};
            move.Completed+=(s,e)=>{if(railHidden && hide)rail.Visibility=Visibility.Hidden;};
            railSlide.BeginAnimation(TranslateTransform.XProperty,move);
        }
        internal void TrackEdge(Point p) {
            double inward=model.LeftEdge?p.X:Width-p.X;
            double half=Math.Min(Height-12,model.Groups.Count*tabSize)/2;
            bool near=Math.Abs(p.Y-Height/2)<=half+12 && inward>=0 && inward<=(railHidden?4:rail.Width+5);
            if(!model.AutoHide || near || active!=null || pinned || grace>0 || rail.IsMouseOver) {
                railIdle=0;
                SetRailHidden(false);
            } else if(!railHidden && ++railIdle>=5) SetRailHidden(true);
        }
        void ToggleRail() {
            model.AutoHide=!model.AutoHide;
            SetRailHidden(false);
            Save();
        }
        void ToggleStartup() {
            try {StartupLink.Set(!StartupLink.Enabled);}
            catch(Exception ex) {Notice(L.T("无法更改开机自启。\n")+ex.Message);}
        }
    }

    static class StartupLink {
        static string Executable {get{return System.Reflection.Assembly.GetExecutingAssembly().Location;}}
        static string LinkPath {
            get {
                var dir=Environment.GetFolderPath(Environment.SpecialFolder.Startup);
                if(String.IsNullOrEmpty(dir))throw new IOException(L.T("找不到当前用户的启动文件夹。"));
                return Path.Combine(dir,"轻屉.lnk");
            }
        }
        public static bool Enabled {
            get {try{return Exists(LinkPath,Executable);}catch{return false;}}
        }
        public static void Set(bool enabled) {Update(LinkPath,Executable,enabled);}
        internal static bool Exists(string path,string exe) {
            return File.Exists(path) && Access(path,exe,false);
        }
        internal static void Update(string path,string exe,bool enabled) {
            if(File.Exists(path)) {
                if(!Exists(path,exe))throw new IOException(L.T("启动文件夹有同名的其他快捷方式，已保留原文件。"));
                if(!enabled)File.Delete(path);
            } else if(enabled) {
                Access(path,exe,true);
                if(!Exists(path,exe))throw new IOException(L.T("未能保存启动快捷方式。"));
            }
        }
        static bool Access(string path,string exe,bool create) {
            dynamic shell=null,link=null;
            try {
                shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell",true));
                link=shell.CreateShortcut(path);
                if(create) {
                    link.TargetPath=exe;
                    link.WorkingDirectory=Path.GetDirectoryName(exe);
                    link.Description=L.T("登录 Windows 时启动轻屉");
                    link.Save();
                }
                return String.Equals((string)link.TargetPath,exe,StringComparison.OrdinalIgnoreCase) &&
                       String.IsNullOrEmpty((string)link.Arguments);
            } finally {
                if(link!=null)Marshal.ReleaseComObject((object)link);
                if(shell!=null)Marshal.ReleaseComObject((object)shell);
            }
        }
    }
}
