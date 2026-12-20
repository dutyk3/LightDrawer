using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Diagnostics;

namespace LightDrawer {
    sealed partial class Drawer {
        void ShowMenu(ContextMenu menu,FrameworkElement anchor) {
            if(popup!=null) popup.IsOpen=false;
            hover=null;
            popup=menu;
            menu.FontFamily=FontFamily;
            menu.FontSize=14;
            menu.PlacementTarget=anchor;
            menu.Placement=PlacementMode.MousePoint;
            menu.Closed+=(s,e)=>{if(popup==menu) popup=null;grace=10;};
            menu.IsOpen=true;
        }
        void ItemMenu(Group g,string path,FrameworkElement anchor) {
            var menu=new ContextMenu();
            menu.Items.Add(UI.Option(L.T("打开"),()=>Launch(path)));
            menu.Items.Add(UI.Option(model.Wheel.IsFavorite(path)?L.T("取消轮盘固定"):L.T("固定到快捷轮盘"),()=>ToggleFavorite(path)));
            menu.Items.Add(UI.Option(L.T("在文件夹中显示"),()=>{
                try { Process.Start("explorer.exe","/select,\""+path+"\""); }
                catch(Exception e) {Notice(e.Message);}
            }));
            var transfer=UI.Option(L.T("移到其他分类"),null);
            foreach(var other in model.Groups) {
                if(other==g)continue;
                var dest=other;
                transfer.Items.Add(UI.Option(dest.DisplayName().Replace("_","__"),()=>{
                    model.Transfer(g,dest,path);
                    Changed(dest);
                }));
            }
            transfer.IsEnabled=transfer.Items.Count>0;
            menu.Items.Add(transfer);
            var first=UI.Option(L.T("移到首位"),()=>{
                g.Items.Remove(path);g.Items.Insert(0,path);Save();Fill();
            });
            first.IsEnabled=g.Items.IndexOf(path)>0;
            menu.Items.Add(first);
            menu.Items.Add(new Separator());
            if(desktop.IsDesktop(path) && !desktop.Has(path))
                menu.Items.Add(UI.Option(desktop.IsPublic(path)?L.T("收起公共桌面图标（需系统确认）"):L.T("收起桌面图标"),()=>Add(g,new[]{path})));
            menu.Items.Add(UI.Option(desktop.IsDesktop(path)?L.T("放回桌面"):L.T("从抽屉移除（保留原件）"),()=>ReturnItem(g,path)));
            ShowMenu(menu,anchor);
        }
        void Menu(Group g, FrameworkElement anchor) {
            var menu=new ContextMenu();
            menu.Items.Add(UI.Option(L.T("新建分类…"),()=>Edit(null)));
            menu.Items.Add(UI.Option(L.T("编辑分类 · 名称、图标和颜色…"),()=>Edit(g)));
            var up=UI.Option(L.T("分类上移"),()=>{model.Move(g,-1);Changed(g);});
            var down=UI.Option(L.T("分类下移"),()=>{model.Move(g,1);Changed(g);});
            int index=model.Groups.IndexOf(g);
            up.IsEnabled=index>0;
            down.IsEnabled=index<model.Groups.Count-1;
            menu.Items.Add(up);menu.Items.Add(down);
            menu.Items.Add(UI.Option(L.T("删除分类…"),()=>Remove(g)));
            menu.Items.Add(new Separator());
            menu.Items.Add(WheelMenu());
            menu.Items.Add(LanguageMenu());
            var place=UI.Option(L.T("停靠位置"),null);
            place.Items.Add(UI.Option(L.T("靠左"),()=>{model.LeftEdge=true;Changed(g);},model.LeftEdge));
            place.Items.Add(UI.Option(L.T("靠右"),()=>{model.LeftEdge=false;Changed(g);},!model.LeftEdge));
            place.Items.Add(new Separator());
            string[] positions={L.T("靠上"),L.T("居中"),L.T("靠下")};
            for(int i=0;i<3;i++) {
                double value=i/2.0;
                place.Items.Add(UI.Option(positions[i],()=>{model.Vertical=value;Changed(g);},model.Vertical==value));
            }
            menu.Items.Add(place);
            var opacity=UI.Option(L.T("抽屉背景"),null);
            opacity.Items.Add(UI.Option(L.T("清晰底色（遮住桌面图标）"),()=>{model.ClearPanel=true;Changed(g);},model.UseClearPanel()));
            opacity.Items.Add(new Separator());
            foreach(int level in new[]{55,70,86,95,100}) {
                int value=level;
                opacity.Items.Add(UI.Option(L.T("不透明度 ")+value+"%",()=>{model.ClearPanel=false;model.Opacity=value;Changed(g);},!model.UseClearPanel() && model.Opacity==value));
            }
            menu.Items.Add(opacity);
            menu.Items.Add(UI.Option(L.T("自动隐藏侧边栏"),ToggleRail,model.AutoHide));
            menu.Items.Add(UI.Option(L.T("开机自启"),ToggleStartup,StartupLink.Enabled));
            menu.Items.Add(UI.Option(L.T("仅点击时展开"),()=>{model.ClickOnly=!model.ClickOnly;Save();},model.ClickOnly));
            menu.Items.Add(UI.Option(L.T("仅在桌面显示"),()=>{model.DesktopOnly=!model.DesktopOnly;Save();},model.DesktopOnly));
            menu.Items.Add(new Separator());
            menu.Items.Add(UI.Option(L.T("使用说明"),()=>Notice(
                L.T("右键标签可以新建、编辑和排列分类。分类较多时滚动鼠标滚轮查看。 \n\n")+
                L.T("拖入文件、文件夹或快捷方式，单击即可打开。右键可以换分类或移除，原件留在原处。\n\n")+
                L.T("桌面文件拖入后会收起。拖回桌面空白处或右键「放回桌面」即可恢复。公共快捷方式可能需要 Windows 确认。\n\n")+
                L.T("单击中键打开轮盘，再按一次收起。也可按住滑向图标后松开启动。右键抽屉项目可固定到轮盘。\n\n")+
                L.T("单击图钉保持展开。右下角托盘图标可重新呼出轻屉。"))));
            menu.Items.Add(UI.Option(L.T("退出轻屉"),Close));
            ShowMenu(menu,anchor);
        }
        void Changed(Group g) {
            Save();
            Position();
            BuildTabs();
            Reveal(g);
            grace=18;
        }
        void Edit(Group g) {
            paused=true;
            try {
                surface.Visibility=Visibility.Visible;
                hidden=false;
                var dlg=new GroupDialog(model,g){Owner=this};
                if(dlg.ShowDialog()!=true)return;
                if(g==null) {
                    g=dlg.Result;
                    model.Groups.Add(g);
                } else {
                    g.Name=dlg.Result.Name;
                    g.Color=dlg.Result.Color;
                    g.Glyph=dlg.Result.Glyph;
                }
                Changed(g);
            } finally {paused=false;grace=20;}
        }
        void Remove(Group g) {
            paused=true;
            try {
                if(MessageBox.Show(this,L.T("删除「")+g.DisplayName()+L.T("」和其中 ")+g.Items.Count+L.T(" 条收纳记录？原文件和快捷方式会保留。")+
                    (model.Groups.Count==1?L.T("\n删除最后一个分类后会创建一个空抽屉。"):""),
                    L.T("删除分类"),MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
                int i=model.Groups.IndexOf(g);
                if(!ReleaseGroup(g))return;
                model.Remove(g);
                Changed(model.Groups[Math.Min(i,model.Groups.Count-1)]);
            } finally {paused=false;}
        }
    }
}
