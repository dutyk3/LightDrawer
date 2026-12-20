using System;
using System.Runtime.InteropServices;

namespace LightDrawer {
    // Refresh only Explorer's desktop view, once per batch. A change notification
    // alone can leave old entries visible when "show hidden items" is enabled.
    static class ExplorerDesktop {
        [ComImport,Guid("6D5140C1-7436-11CE-8034-00AA006009FA"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface Services {
            void QueryService(ref Guid service,ref Guid iid,[MarshalAs(UnmanagedType.Interface)] out object value);
        }
        [ComImport,Guid("000214E2-0000-0000-C000-000000000046"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface Browser {
            void GetWindow();void ContextSensitiveHelp();void InsertMenusSB();void SetMenuSB();
            void RemoveMenusSB();void SetStatusTextSB();void EnableModelessSB();void TranslateAcceleratorSB();
            void BrowseObject();void GetViewStateStream();void GetControlWindow();void SendControlMsg();
            void QueryActiveShellView([MarshalAs(UnmanagedType.Interface)] out object view);
        }
        [ComImport,Guid("000214E3-0000-0000-C000-000000000046"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface ShellView {
            void GetWindow();void ContextSensitiveHelp();void TranslateAccelerator();
            void EnableModeless();void UIActivate();void Refresh();
        }
        public static void Refresh() {
            try {
                dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application"));
                object empty=null,loc=0,browser,view;
                int hwnd;
                object desk=shell.Windows().FindWindowSW(ref loc,ref empty,8,out hwnd,1);
                if(desk==null)return;
                var service=new Guid("4C96BE40-915C-11CF-99D3-00AA004AE837");
                var iid=typeof(Browser).GUID;
                ((Services)desk).QueryService(ref service,ref iid,out browser);
                ((Browser)browser).QueryActiveShellView(out view);
                ((ShellView)view).Refresh();
            } catch(Exception e) {
                // Explorer may be restarting. The per-item notifications still apply.
                System.Diagnostics.Debug.WriteLine(e);
            }
        }
    }
}
