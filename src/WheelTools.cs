using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows;
using System.Threading.Tasks;

namespace LightDrawer {
    sealed class WheelTools {
        readonly string title;
        public string Name {get{return L.T(title);}}
        public readonly string Icon,Color,Command;
        WheelTools(string name,string icon,string color,string command=null) {
            title=name;Icon=icon;Color=color;Command=command;
        }
        public static readonly WheelTools[] Items={
            new WheelTools("取色器","picker","#FFADA2"),
            new WheelTools("贴图","sticker","#FFDE88"),
            new WheelTools("系统设置","sliders","#BBC9FF","ms-settings:"),
            new WheelTools("截图","clip","#81FFE3","ms-screenclip:"),
            new WheelTools("计算器","calc","#FFDA87","calc.exe"),
            new WheelTools("记事本","note","#90DCFF","notepad.exe"),
            new WheelTools("任务管理器","pulse","#CDAAFF","Taskmgr.exe"),
            new WheelTools("剪贴板","history","#82DAFF"),
            new WheelTools("倒计时","timer","#FFCE7D"),
            new WheelTools("窗口置顶","ontop","#FEB4DB")
        };
        public static string[] Defaults() {return Items.Select(t=>t.Icon).ToArray();}
        public static WheelTools[] Resolve(string[] ids) {
            var chosen=(ids??new string[0]).Distinct().Select(id=>Items.FirstOrDefault(t=>t.Icon==id))
                .Where(t=>t!=null).ToArray();
            return chosen.Length==0?Items:chosen;
        }
        public string Target {
            get {return Command.EndsWith(":")?Command:Path.Combine(Environment.SystemDirectory,Command);}
        }
    }
    sealed partial class Drawer {
        Countdown timerTool;
        void ConfigureTools() {
            if(closed || paused)return;
            paused=true;
            try {
                var dialog=new ToolChooser(model.Wheel.ToolIds);
                ToolUI.Place(dialog);
                if(dialog.ShowDialog()==true) {
                    model.Wheel.ToolIds=dialog.Selection;
                    Save();
                }
            } finally {paused=false;grace=8;}
        }
        async void OpenTool(int index) {
            var tool=WheelTools.Items[index];
            try {
                if(tool.Icon=="timer") {
                    if(timerTool==null) {
                        timerTool=new Countdown();
                        timerTool.Closed+=(s,e)=>timerTool=null;
                        ToolUI.Place(timerTool);
                        timerTool.Show();
                    } else timerTool.Activate();
                    return;
                }
                if(tool.Command==null) {
                    paused=true;
                    try {
                        await Task.Delay(135);
                        if(closed)return;
                        if(tool.Icon=="history")WindowTools.ClipboardHistory();
                        else SelectScreen(tool.Icon);
                    } finally {paused=false;grace=8;}
                    return;
                }
                // Let the compositor clear the overlay before starting the snipping UI.
                if(tool.Command=="ms-screenclip:")await Task.Delay(140);
                if(closed)return;
                using(var process=Process.Start(new ProcessStartInfo(tool.Target){UseShellExecute=true})) {}
            } catch(Exception ex) {
                if(!closed)Notice(L.T("无法打开")+tool.Name+L.T("。请检查 Windows 中的相关应用。\n")+ex.Message);
            }
        }
    }
}
