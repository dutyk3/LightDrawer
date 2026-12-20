using System;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace LightDrawer {
    sealed partial class Drawer {
        Border dragSource;
        Point dragOrigin;
        bool moving;
        Popup ghost;

        void Report(List<string> errors) {
            if(preview)throw new InvalidOperationException(String.Join("\n",errors));
            Notice(L.T("以下项目的桌面显示未改变：\n")+String.Join("\n",errors.Take(8)));
        }
        // An internal mouse drag never hands CF_HDROP to Explorer. Dropping a
        // reference onto its original desktop must not create a copy or overwrite it.
        void EnableReturn(Border tile,Group group,string path) {
            tile.ToolTip=path+L.T("\n按住拖回桌面空白处，或拖到另一分类");
            tile.PreviewMouseLeftButtonDown+=(s,e)=>{
                if(dragSource!=null)return;
                tile.Focus();
                if(!tile.CaptureMouse())return;
                dragSource=tile;dragOrigin=e.GetPosition(surface);
                moving=false;
                e.Handled=true;
            };
            tile.PreviewMouseMove+=(s,e)=>{
                if(dragSource!=tile)return;
                if(e.LeftButton!=MouseButtonState.Pressed){CancelDrag();return;}
                Vector delta=e.GetPosition(surface)-dragOrigin;
                if(!moving && Math.Abs(delta.X)<SystemParameters.MinimumHorizontalDragDistance &&
                    Math.Abs(delta.Y)<SystemParameters.MinimumVerticalDragDistance)return;
                if(!moving) {
                    moving=true;
                    tile.Opacity=.46;
                    ghost=new Popup{AllowsTransparency=true,IsHitTestVisible=false,StaysOpen=true,
                        Placement=PlacementMode.Relative,PlacementTarget=surface,
                        Child=new Border{CornerRadius=new CornerRadius(10),Padding=new Thickness(12,8,12,8),
                            Background=UI.Brush("#173555",.97),Child=UI.Text(L.T("放到桌面空白处恢复图标"),13)}};
                }
                Point point=e.GetPosition(surface);
                ghost.HorizontalOffset=point.X+18;
                ghost.VerticalOffset=point.Y+18;
                ghost.IsOpen=true;
                int index=TabAt(point);
                bool valid=index>=0 || Native.OnDesktop();
                Mouse.OverrideCursor=valid?Cursors.Hand:Cursors.No;
                ((TextBlock)((Border)ghost.Child).Child).Text=index>=0?L.T("移至「")+model.Groups[index].DisplayName()+(L.English?"”":"」"):
                    valid?L.T("松开放回桌面"):L.T("拖到桌面空白处，Esc 取消");
                e.Handled=true;
            };
            tile.PreviewMouseLeftButtonUp+=(s,e)=>{
                e.Handled=true;
                if(dragSource!=tile)return;
                bool wasMoving=moving;
                int index=TabAt(e.GetPosition(surface));
                if(ghost!=null)ghost.IsOpen=false;
                bool desktopTarget=wasMoving && index<0 && Native.OnDesktop();
                bool click=!wasMoving && new Rect(tile.RenderSize).Contains(e.GetPosition(tile));
                CancelDrag();
                if(click)Launch(path);
                else if(wasMoving && index>=0) {
                    Group target=model.Groups[index];
                    model.Transfer(group,target,path);
                    Changed(target);
                } else if(desktopTarget) ReturnItem(group,path);
            };
            tile.LostMouseCapture+=(s,e)=>{if(dragSource==tile)CancelDrag();};
        }
        int TabAt(Point pos) {
            if(!new Rect(rail.RenderSize).Contains(surface.TranslatePoint(pos,rail)))return -1;
            return tabViews.FindIndex(t=>new Rect(t.RenderSize).Contains(surface.TranslatePoint(pos,t)));
        }
        void CancelDrag() {
            Border tile=dragSource;
            dragSource=null;
            if(ghost!=null) {ghost.IsOpen=false;ghost=null;}
            Mouse.OverrideCursor=null;
            if(tile!=null) {tile.Opacity=1;tile.ReleaseMouseCapture();}
            moving=false;idle=0;
        }
        internal void ReturnItem(Group group,string path) {
            try {
                desktop.Release(path);
                group.Items.Remove(path);
                cache.Remove(path);
                Save();desktop.Refresh();PaintTabs();Fill();grace=10;
            } catch(Exception e) {Notice(L.T("没有移除收纳记录，恢复桌面图标失败。\n")+e.Message);}
        }
        void RestoreAll() {
            var errors=new List<string>();
            foreach(var item in model.Collected.ToArray()) {
                try {desktop.Release(item.Path);}
                catch(Exception e){errors.Add(Group.Label(item.Path)+" · "+e.Message);}
            }
            Save();desktop.Refresh();PaintTabs();Fill();
            if(errors.Count>0)Report(errors);
        }
        internal bool ReleaseGroup(Group group) {
            try {
                foreach(var path in group.Items) {
                    if(model.Groups.Any(g=>g!=group && g.Items.Contains(path,StringComparer.OrdinalIgnoreCase)))continue;
                    desktop.Release(path);
                }
                desktop.Refresh();
                return true;
            } catch(Exception ex) {Notice(L.T("未删除分类，有项目无法放回桌面。\n")+ex.Message);return false;}
        }
    }
}
