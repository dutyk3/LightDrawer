using System;
using System.IO;
using System.Threading;
using System.Windows;

[assembly: System.Reflection.AssemblyTitle("LightDrawer")]
[assembly: System.Reflection.AssemblyProduct("LightDrawer")]
[assembly: System.Reflection.AssemblyVersion("1.0.0.0")]
[assembly: System.Reflection.AssemblyFileVersion("1.0.0.0")]
[assembly: System.Reflection.AssemblyInformationalVersion("1.0.0")]

namespace LightDrawer {
    static class Program {
        [STAThread]
        public static int Main() {
            bool first;
            using(var single=new Mutex(true,@"Local\LightDrawer.SingleInstance.v1",out first))
            using(var wake=new EventWaitHandle(false,EventResetMode.AutoReset,@"Local\LightDrawer.Show.v1")) {
                if(!first){wake.Set();return 0;}
                try {
                    var folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"LightDrawer");
                    var store=new Store(Path.Combine(folder,"layout.json"));
                    var layout=store.Load();
                    var app=new Application{ShutdownMode=ShutdownMode.OnMainWindowClose};
                    var window=new Drawer(layout,store);
                    var watcher=ThreadPool.RegisterWaitForSingleObject(wake,(o,timeout)=>{
                        if(!app.Dispatcher.HasShutdownStarted)app.Dispatcher.BeginInvoke(new Action(window.Wake));
                    },null,Timeout.Infinite,false);
                    try {return app.Run(window);}
                    finally {watcher.Unregister(null);}
                } catch(Exception e) {
                    MessageBox.Show(L.T("轻屉无法继续运行。\n")+e.Message,L.T("轻屉"),MessageBoxButton.OK,MessageBoxImage.Warning);
                    return 1;
                }
            }
        }
    }
}
