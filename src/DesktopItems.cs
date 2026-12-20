using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.ComponentModel;
using System.Diagnostics;
using Microsoft.Win32;
using Microsoft.Win32.SafeHandles;

namespace LightDrawer {
    // Only explicitly collected desktop entries have a record. Legacy layout links
    // and app suggestions never acquire one merely by appearing in a drawer.
    public sealed class Collected {
        public string Path {get;set;}
        public string Identity {get;set;}
        public int Added {get;set;}
    }

    sealed class DesktopItems {
        readonly Layout model;
        readonly Store store;
        readonly string desktop;
        readonly string common;
        readonly bool testing;
        bool changedView;
        public void Refresh() {
            if(changedView && !testing) ExplorerDesktop.Refresh();
            changedView=false;
        }
        const int HideBits=(int)(FileAttributes.Hidden|FileAttributes.System);
        static readonly StringComparer Same=StringComparer.OrdinalIgnoreCase;

        public DesktopItems(Layout m, Store s, string testRoot=null,string testCommon=null) {
            model=m; store=s;
            testing=testRoot!=null;
            desktop=testRoot??Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
            common=testing?testCommon:Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory);
        }
        public bool IsDesktop(string path) {
            if(String.IsNullOrEmpty(desktop) || String.IsNullOrEmpty(path))return false;
            if(IsPublic(path))return PublicShortcut(common,path);
            return Same.Equals(Path.GetDirectoryName(path),desktop) &&
                   !Same.Equals(Path.GetFileName(path),"desktop.ini") &&
                   !Same.Equals(Path.GetFileName(path),"thumbs.db");
        }
        public bool IsPublic(string path) {
            return !String.IsNullOrEmpty(common) && Same.Equals(Path.GetDirectoryName(path),common);
        }
        internal static bool PublicShortcut(string root,string path) {
            if(String.IsNullOrEmpty(root) || String.IsNullOrEmpty(path) ||
                !Same.Equals(Path.GetDirectoryName(path),root) ||
                Path.GetFileName(path).IndexOfAny(Path.GetInvalidFileNameChars())>=0 ||
                !Same.Equals(Path.GetFullPath(path),path))return false;
            var ext=Path.GetExtension(path);
            return Same.Equals(ext,".lnk") || Same.Equals(ext,".url");
        }
        public bool Has(string path) { return Find(path)!=null; }
        Collected Find(string path) {return model.Collected.FirstOrDefault(x=>Same.Equals(x.Path,path));}
        [StructLayout(LayoutKind.Sequential)]
        struct Info {
            public int attributes;
            public System.Runtime.InteropServices.ComTypes.FILETIME created,accessed,written;
            public uint volume,high,low,links,indexHigh,indexLow;
            public string Id {
                get { return String.Format("{0:X8}-{1:X8}{2:X8}-{3:X8}{4:X8}",
                    volume,indexHigh,indexLow,created.dwHighDateTime,created.dwLowDateTime); }
            }
        }
        [StructLayout(LayoutKind.Sequential)] struct Basic {
            public long created,accessed,written,changed;
            public int attributes;
        }
        [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]
        static extern SafeFileHandle CreateFile(string file,uint access,uint share,IntPtr unused,uint mode,uint flags,IntPtr template);
        [DllImport("kernel32.dll",SetLastError=true)]
        static extern bool GetFileInformationByHandle(SafeFileHandle h,out Info info);
        [DllImport("kernel32.dll",SetLastError=true)]
        static extern bool SetFileInformationByHandle(SafeFileHandle h,int type,ref Basic info,int length);
        [DllImport("shell32.dll",CharSet=CharSet.Unicode)]
        static extern void SHChangeNotify(int evt,uint flags,string path,IntPtr unused);

        SafeFileHandle Open(string path,out Info info,out bool needsConsent) {
            // Attributes only. Open reparse points themselves, never a link's target.
            var h=CreateFile(path,0x180,7,IntPtr.Zero,3,0x02200000,IntPtr.Zero);
            needsConsent=false;
            if(h.IsInvalid && Marshal.GetLastWin32Error()==5 && !testing && PublicShortcut(common,path)) {
                h.Dispose();
                // Read the identity first. Hold without FILE_SHARE_DELETE so the
                // shortcut cannot be replaced between confirmation and attrib.
                h=CreateFile(path,0x80,3,IntPtr.Zero,3,0x02200000,IntPtr.Zero);
                needsConsent=true;
            }
            if(h.IsInvalid || !GetFileInformationByHandle(h,out info)) {
                int error=Marshal.GetLastWin32Error();
                h.Dispose();
                throw new Win32Exception(error);
            }
            if(IsPublic(path) && (info.links!=1 ||
               (info.attributes & (int)(FileAttributes.ReparsePoint|FileAttributes.Directory))!=0)) {
                h.Dispose();
                throw new InvalidOperationException(L.T("公共桌面只支持普通快捷方式。"));
            }
            return h;
        }
        void Update(SafeFileHandle h,string path,int before,int after,bool needsConsent) {
            if(after==before)return;
            if(needsConsent) {
                if(testing || !PublicShortcut(common,path))throw new UnauthorizedAccessException();
                int delta=(before^after)&HideBits;
                string args="";
                if((delta&2)!=0)args+=(after&2)!=0?"+H ":"-H ";
                if((delta&4)!=0)args+=(after&4)!=0?"+S ":"-S ";
                // UAC elevates only Windows' attribute utility for one explicit shortcut.
                // The drawer, launched apps and drag-and-drop remain unelevated.
                var start=new ProcessStartInfo(Path.Combine(Environment.SystemDirectory,"attrib.exe"),args+"\""+path+"\" /L") {
                    UseShellExecute=true, Verb="runas", WorkingDirectory=Environment.SystemDirectory,
                    WindowStyle=ProcessWindowStyle.Hidden
                };
                try {
                    using(var p=Process.Start(start))p.WaitForExit();
                } catch(Win32Exception ex) {
                    if(ex.NativeErrorCode==1223)throw new InvalidOperationException(L.T("未授权，桌面图标保持原样。"));
                    throw;
                }
                if((((int)File.GetAttributes(path)^after)&HideBits)!=0)
                    throw new IOException(L.T("Windows 未能更改公共快捷方式的显示状态。"));
            } else {
                int writable=after & (int)(FileAttributes.ReadOnly|FileAttributes.Hidden|FileAttributes.System|
                    FileAttributes.Archive|FileAttributes.NotContentIndexed|FileAttributes.Temporary|FileAttributes.Offline);
                var basic=new Basic{attributes=writable==0?(int)FileAttributes.Normal:writable};
                if(!SetFileInformationByHandle(h,0,ref basic,Marshal.SizeOf(typeof(Basic))))
                    throw new Win32Exception(Marshal.GetLastWin32Error());
            }
            changedView=true;
            if(!testing)SHChangeNotify(0x800,0x2005,path,IntPtr.Zero);
        }
        static int Needed() {
            const string key=@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced";
            if(Convert.ToInt32(Registry.GetValue(key,"Hidden",2))!=1)return (int)FileAttributes.Hidden;
            if(Convert.ToInt32(Registry.GetValue(key,"ShowSuperHidden",0))==1)
                throw new InvalidOperationException(L.T("系统正在显示受保护的隐藏文件，无法单独收起此图标。"));
            return HideBits;
        }
        public void Collect(string path) {
            if(!IsDesktop(path))return;
            var entry=Find(path);
            Info info;
            bool needsConsent;
            using(var h=Open(path,out info,out needsConsent)) {
                if(entry!=null && entry.Identity!=info.Id)
                    throw new InvalidOperationException(L.T("同名文件已经更换，请先移除旧记录再添加。"));
                bool fresh=entry==null;
                if(entry==null) {
                    int added=Needed() & ~info.attributes;
                    if(added==0)return;
                    entry=new Collected{Path=path,Identity=info.Id,Added=added};
                    // Persist the recovery data before changing the shell-visible flags.
                    model.Collected.Add(entry);
                    try {store.Save(model);}
                    catch {model.Collected.Remove(entry);throw;}
                }
                try {Update(h,path,info.attributes,info.attributes|(entry.Added & HideBits),needsConsent);}
                catch {
                    if(fresh) {model.Collected.Remove(entry);store.Save(model);}
                    throw;
                }
            }
        }
        bool RestoreAt(Collected entry,string path) {
            try {
                Info info;
                bool needsConsent;
                using(var h=Open(path,out info,out needsConsent)) {
                    if(info.Id!=entry.Identity)return false;
                    Update(h,path,info.attributes,info.attributes & ~(entry.Added & HideBits),needsConsent);
                    return true;
                }
            } catch(Win32Exception e) {
                if(e.NativeErrorCode!=2 && e.NativeErrorCode!=3)throw;
                return false;
            }
        }
        void Restore(Collected entry) {
            if(!IsDesktop(entry.Path) || RestoreAt(entry,entry.Path))return;
            // A rename must not strand the original under a new name or change a
            // replacement at the old name. Only inspect the top-level desktop.
            foreach(string other in Directory.EnumerateFileSystemEntries(IsPublic(entry.Path)?common:desktop)) {
                if(!IsDesktop(other) || Same.Equals(entry.Path,other))continue;
                Info info;
                using(var h=CreateFile(other,0x80,7,IntPtr.Zero,3,0x02200000,IntPtr.Zero)) {
                    if(h.IsInvalid || !GetFileInformationByHandle(h,out info) || entry.Identity!=info.Id)continue;
                }
                if(RestoreAt(entry,other))return;
            }
        }
        public void Release(string path) {
            var entry=Find(path);
            if(entry==null)return;
            Restore(entry);
            model.Collected.Remove(entry);
        }
        public List<string> Sync(bool exiting) {
            var errors=new List<string>();
            bool changed=false;
            var known=new HashSet<string>(model.Groups.SelectMany(g=>g.Items),Same);
            foreach(var entry in model.Collected.ToArray()) {
                try {
                    if(exiting) Restore(entry);
                    else if(!IsDesktop(entry.Path) || !known.Contains(entry.Path)) {Release(entry.Path);changed=true;}
                    else Collect(entry.Path);
                } catch(Exception e) {errors.Add(Path.GetFileName(entry.Path)+" · "+e.Message);}
            }
            if(changed)store.Save(model);
            Refresh();
            return errors;
        }
    }
}
