using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Forms=System.Windows.Forms;

namespace LightDrawer {
    static class ToolUI {
        internal static void Place(Window w) {
            var p=Forms.Cursor.Position;
            var area=Forms.Screen.FromPoint(p).WorkingArea;
            var m=PresentationSource.FromVisual(Application.Current.MainWindow).CompositionTarget.TransformFromDevice;
            w.Width=Math.Min(w.Width,area.Width*m.M11);
            w.Height=Math.Min(w.Height,area.Height*m.M22);
            w.Left=WheelLayout.Limit(p.X*m.M11-w.Width/2,area.Left*m.M11,area.Right*m.M11-w.Width);
            w.Top=WheelLayout.Limit(p.Y*m.M22-w.Height/2,area.Top*m.M22,area.Bottom*m.M22-w.Height);
        }
        public static Border ActionButton(string title,Action action,bool primary=false) {
            var label=UI.Text(title,13,primary?"#102C3F":"#DCEEFF",true);
            label.TextAlignment=TextAlignment.Center;
            var button=UI.Hit(label,title,action,8);
            button.Padding=new Thickness(12,7,12,7);
            var idle=UI.Brush(primary?"#7AF1DD":"#334F70");
            button.Background=idle;
            button.MouseLeave+=(s,e)=>button.Background=idle;
            button.MouseEnter+=(s,e)=>button.Background=UI.Brush(primary?"#ADFFF2":"#436487");
            return button;
        }
        public static DockPanel Frame(Window w,string title,double width,double height,Action<TextBlock,Border> onHeader=null) {
            UI.Configure(w);w.Title=L.T("轻屉 · ")+title;
            w.Width=width;w.Height=height;w.Topmost=true;
            w.WindowStartupLocation=WindowStartupLocation.Manual;
            var panel=new DockPanel();
            w.Content=new Border{Background=UI.ClearBackground(),BorderBrush=UI.Brush("#455B76"),
                BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(18),Padding=new Thickness(20,16,20,18),Child=panel};
            var header=new DockPanel{Margin=new Thickness(0,0,0,12)};
            var dismiss=UI.Hit(UI.Icon("close","#B9D3E9",19),L.T("关闭"),w.Close);
            dismiss.Width=dismiss.Height=30;
            DockPanel.SetDock(dismiss,Dock.Right);header.Children.Add(dismiss);
            var heading=UI.Text(title,19,"#F3FAFF",true);
            heading.MouseLeftButtonDown+=(s,e)=>{if(e.LeftButton==MouseButtonState.Pressed)w.DragMove();};
            if(onHeader!=null)onHeader(heading,dismiss);
            header.Children.Add(heading);
            DockPanel.SetDock(header,Dock.Top);panel.Children.Add(header);
            w.PreviewKeyDown+=(s,e)=>{if(e.Key==Key.Escape){e.Handled=true;w.Close();}};
            return panel;
        }
    }

    sealed class ToolChooser:Window {
        readonly List<WheelTools> selected;
        readonly StackPanel rows=new StackPanel();
        readonly TextBlock count=UI.Text("",13,"#86F8D9",true);
        readonly Border save;
        public string[] Selection {get{return selected.Select(t=>t.Icon).ToArray();}}
        public ToolChooser(string[] current) {
            selected=WheelTools.Resolve(current).ToList();
            var root=ToolUI.Frame(this,L.T("轮盘小工具"),426,586);
            var summary=new DockPanel{Margin=new Thickness(0,0,0,10)};
            DockPanel.SetDock(count,Dock.Right);summary.Children.Add(count);
            summary.Children.Add(UI.Text(L.T("勾选工具，用上下箭头调整顺时针顺序"),12,"#C4DAEF"));
            DockPanel.SetDock(summary,Dock.Top);root.Children.Add(summary);
            var footer=new DockPanel{Margin=new Thickness(0,14,0,0)};
            save=ToolUI.ActionButton(L.T("保存设置"),()=>DialogResult=true,true);
            DockPanel.SetDock(save,Dock.Right);footer.Children.Add(save);
            var reset=ToolUI.ActionButton(L.T("恢复默认"),()=>{selected.Clear();selected.AddRange(WheelTools.Items);Refresh();});
            DockPanel.SetDock(reset,Dock.Left);footer.Children.Add(reset);
            footer.Children.Add(new Border());
            DockPanel.SetDock(footer,Dock.Bottom);root.Children.Add(footer);
            root.Children.Add(new ScrollViewer{Content=rows,VerticalScrollBarVisibility=ScrollBarVisibility.Auto});
            Refresh();
        }
        internal void Move(WheelTools tool,int direction) {
            int index=selected.IndexOf(tool),next=index+direction;
            if(index<0 || next<0 || next>=selected.Count)return;
            selected.RemoveAt(index);selected.Insert(next,tool);Refresh();
        }
        internal void Toggle(WheelTools tool) {
            if(!selected.Remove(tool))selected.Add(tool);
            Refresh();
        }
        void Refresh() {
            rows.Children.Clear();
            count.Text=selected.Count==0?L.T("至少选 1 个"):selected.Count+" / "+WheelTools.Items.Length;
            save.IsEnabled=selected.Count>0;save.Opacity=save.IsEnabled?1:.45;
            foreach(var tool in selected.Concat(WheelTools.Items.Except(selected))) {
                int n=selected.IndexOf(tool);
                var row=new DockPanel{Height=38};
                if(n>=0)foreach(int delta in new[]{1,-1}) {
                    var arrow=UI.Icon("chevron","#D0E8FF",20);
                    if(delta<0){arrow.RenderTransformOrigin=new Point(.5,.5);arrow.RenderTransform=new RotateTransform(180);}
                    var hit=UI.Hit(arrow,delta<0?L.T("上移"):L.T("下移"),()=>Move(tool,delta));
                    hit.Width=34;hit.IsEnabled=n+delta>=0 && n+delta<selected.Count;
                    if(!hit.IsEnabled)hit.Opacity=.2;
                    DockPanel.SetDock(hit,Dock.Right);row.Children.Add(hit);
                }
                var left=new StackPanel{Orientation=Orientation.Horizontal};
                var box=new Border{VerticalAlignment=VerticalAlignment.Center,Width=17,Height=17,
                    CornerRadius=new CornerRadius(5),Margin=new Thickness(12,0,0,0),BorderThickness=new Thickness(1),
                    BorderBrush=UI.Brush(n>=0?"#78EAD4":"#819CB9"),
                    Background=n>=0?UI.Brush("#78EAD4"):Brushes.Transparent};
                if(n>=0)box.Child=UI.Icon("check","#0A3540",14);
                left.Children.Add(box);
                var number=UI.Text(n<0?"—":(n+1).ToString("00"),11,"#9BBBD8");
                number.Width=36;number.TextAlignment=TextAlignment.Center;left.Children.Add(number);
                left.Children.Add(UI.Icon(tool.Icon,tool.Color,20));
                var label=UI.Text(tool.Icon=="history"?L.T("剪贴板历史"):tool.Name,14);
                label.Margin=new Thickness(12,0,0,0);left.Children.Add(label);
                row.Children.Add(UI.Hit(left,tool.Name,()=>Toggle(tool)));
                rows.Children.Add(new Border{Child=row,Margin=new Thickness(0,0,0,4),CornerRadius=new CornerRadius(10),
                    Background=UI.Brush("#BFDFFF",n>=0?.078:.026)});
            }
        }
    }
}
