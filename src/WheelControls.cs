using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using Microsoft.Win32;
using Forms=System.Windows.Forms;

namespace LightDrawer {
    sealed partial class Drawer {
        WheelButton middle;
        WheelWindow wheel;
        void StartWheel() {
            middle=new WheelButton(CanUseMiddle,(point,down)=>{
                // Both events are queued in order, without creating windows in the input callback.
                Dispatcher.BeginInvoke(DispatcherPriority.Input,new Action(()=>MiddleChanged(point,down)));
            });
            ConfigureMiddle();
        }
        void ConfigureMiddle() {
            if(model.Wheel.Trigger==2)middle.Dispose();
            else if(!middle.Start())Notice(L.T("未能启用中键。仍可点击抽屉标题栏的圆形按钮打开轮盘。"));
        }
        void StopWheel() {
            WindowTools.Release();
            if(middle!=null)middle.Dispose();
            if(wheel!=null)wheel.Close();
        }
        bool CanUseMiddle() {
            if(closed || paused || popup!=null || dragSource!=null || model.Wheel.Trigger==2)return false;
            return wheel!=null || (!Native.ShouldHide(handle,false) &&
                (model.Wheel.Trigger==0 || Native.OnDesktop() || IsMouseOver));
        }
        void MiddleChanged(System.Drawing.Point point,bool down) {
            if(closed)return;
            if(down) {
                if(wheel!=null)wheel.Close();
                else ShowWheel(true,point);
            } else if(wheel!=null && wheel.Holding)wheel.Track(point,false);
        }
        void ShowWheel(bool holding,System.Drawing.Point? origin=null) {
            if(closed || paused || wheel!=null)return;
            if(!pinned && active!=null)Collapse();
            hover=null;
            var w=new WheelWindow(model,holding,Launch,PickFavorite,AssignSlot,LoadIcon,OpenTool,ConfigureTools);
            wheel=w;
            w.Closed+=(s,e)=>{if(wheel==w)wheel=null;grace=6;};
            var p=origin??Forms.Cursor.Position;
            var screen=Forms.Screen.FromPoint(p).WorkingArea;
            var matrix=PresentationSource.FromVisual(this).CompositionTarget.TransformFromDevice;
            w.Place(p,screen,matrix.M11,matrix.M22);
            w.Show();
            w.Activate();
        }
        void AssignSlot(int index,string path) {
            if(index<0)model.Wheel.Unpin(path);
            else model.Wheel.Pin(path,index);
            Save();
        }
        void ToggleFavorite(string path) {
            if(model.Wheel.IsFavorite(path))model.Wheel.Unpin(path);
            else if(!model.Wheel.Pin(path)) {
                Notice(L.T("轮盘的 8 个位置都已固定。右键一个轮盘图标取消固定后，再添加新项目。"));
                return;
            }
            Save();
        }
        void PickFavorite(int index) {
            if(index<0) {Notice(L.T("已固定 8 项，请右键选中需要替换的位置。"));return;}
            var picker=new OpenFileDialog{Title=L.T("固定到快捷轮盘"),Filter=L.T("文件或快捷方式|*.*"),DereferenceLinks=false};
            paused=true;
            try {
                if(picker.ShowDialog(this)==true) {
                    AssignSlot(index,picker.FileName);
                }
            } finally {paused=false;grace=8;}
        }
        MenuItem WheelMenu() {
            var settings=UI.Option(L.T("快捷轮盘"),null);
            settings.Items.Add(UI.Option(L.T("打开轮盘"),()=>Dispatcher.BeginInvoke(new Action(()=>ShowWheel(false)))));
            settings.Items.Add(UI.Option(L.T("添加固定项目…"),()=>PickFavorite(model.Wheel.EmptySlot())));
            settings.Items.Add(UI.Option(L.T("选择和排列小工具…"),()=>Dispatcher.BeginInvoke(new Action(ConfigureTools))));
            settings.Items.Add(new Separator());
            var labels=new[]{L.T("单击中键 · 非全屏窗口"),L.T("单击中键 · 仅桌面和轻屉"),L.T("仅通过按钮打开")};
            for(int i=0;i<labels.Length;i++) {
                int mode=i;
                settings.Items.Add(UI.Option(labels[i],()=>{model.Wheel.Trigger=mode;ConfigureMiddle();Save();},model.Wheel.Trigger==i));
            }
            settings.Items.Add(new Separator());
            settings.Items.Add(UI.Option(L.T("自动推荐到空位"),()=>{
                if(!model.Wheel.Recommend && MessageBox.Show(this,L.T("开启后只在本机统计通过轻屉打开各项的次数，用于推荐到空位。关闭后清除计数。"),L.T("自动推荐"),
                    MessageBoxButton.OKCancel,MessageBoxImage.Information)!=MessageBoxResult.OK)return;
                model.Wheel.SetRecommend(!model.Wheel.Recommend);Save();
            },model.Wheel.Recommend));
            return settings;
        }
    }
}
