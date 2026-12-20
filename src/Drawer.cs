using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Threading;
using Microsoft.Win32;
using Forms=System.Windows.Forms;

namespace LightDrawer {
    sealed partial class Drawer : Window {
        readonly Layout model;
        readonly Store store;
        readonly DesktopItems desktop;
        readonly Grid surface=new Grid();
        readonly StackPanel tabs=new StackPanel();
        readonly ScrollViewer rail=new ScrollViewer();
        readonly Border card=new Border();
        readonly DispatcherTimer pulse=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(100)};
        readonly Dictionary<string,ImageSource> cache=new Dictionary<string,ImageSource>(StringComparer.OrdinalIgnoreCase);
        readonly Forms.NotifyIcon tray=new Forms.NotifyIcon();
        readonly List<Border> tabViews=new List<Border>();
        readonly TranslateTransform slide=new TranslateTransform();
        readonly bool preview;
        Group active,hover;
        bool pinned,paused,hidden,closed,folding;
        int idle,ticks,grace,hoverTicks;
        double tabSize,cardWidth;
        IntPtr handle;
        Rect work;
        ContextMenu popup;

        public Drawer(Layout layout,Store config,bool test=false,string testRoot=null,string testCommon=null) {
            model=layout;L.English=model.Language=="en";store=config;preview=test;
            desktop=new DesktopItems(layout,config,test?testRoot??"":null,testCommon);
            UI.Configure(this);
            Title="轻屉 · LightDrawer";
            Topmost=true;
            ShowActivated=false;
            WindowStartupLocation=WindowStartupLocation.Manual;
            Content=surface;
            surface.ClipToBounds=true;
            card.CornerRadius=new CornerRadius(22);
            card.BorderThickness=new Thickness(1);
            card.BorderBrush=UI.Brush("#A8C4E9",0.32);
            card.Padding=new Thickness(19,14,19,17);
            card.VerticalAlignment=VerticalAlignment.Center;
            card.RenderTransform=slide;
            card.Visibility=Visibility.Collapsed;
            card.Effect=new DropShadowEffect{BlurRadius=18,ShadowDepth=4,Opacity=0.27};
            surface.Children.Add(card);
            rail.VerticalAlignment=VerticalAlignment.Center;
            rail.HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled;
            rail.VerticalScrollBarVisibility=ScrollBarVisibility.Hidden;
            rail.Content=tabs;
            rail.RenderTransform=railSlide;
            surface.Children.Add(rail);
            AllFiles(card,()=>active);
            card.MouseRightButtonUp+=(s,e)=>{e.Handled=true;Menu(active,card);};
            Position();
            BuildTabs();
            SetRailHidden(model.AutoHide,true);
            PreviewKeyDown+=(s,e)=>{
                if(e.Key==Key.Escape && dragSource!=null) {CancelDrag();e.Handled=true;return;}
                if(e.Key==Key.Escape) {pinned=false;Collapse();}
                if(e.Key==Key.N && Keyboard.Modifiers==ModifierKeys.Control) Edit(null);
            };
            SourceInitialized+=(s,e)=>handle=new WindowInteropHelper(this).Handle;
            Loaded+=(s,e)=>{
                if(preview)return;
                SetupTray();
                StartWheel();
                var errors=desktop.Sync(false);
                if(errors.Count>0) Report(errors);
                pulse.Tick+=(a,b)=>Tick();
                pulse.Start();
                if(!store.Exists) {
                    Save();
                    Reveal(model.Groups[Math.Min(1,model.Groups.Count-1)]);
                    grace=75;
                }
            };
            Closed+=(s,e)=>{
                closed=true;
                pulse.Stop();
                StopWheel();
                if(!preview) {
                    var errors=desktop.Sync(true);
                    if(errors.Count>0) MessageBox.Show(L.T("部分图标未能恢复，请重新打开轻屉后右键放回桌面。\n")+String.Join("\n",errors),L.T("轻屉"));
                    tray.Visible=false;tray.Dispose();
                }
            };
        }
        void Position() {
            work=SystemParameters.WorkArea;
            tabSize=Math.Min(54,Math.Max(40,work.Height/10));
            cardWidth=Math.Min(406,work.Width-tabSize-32);
            Width=cardWidth+tabSize+21;
            Height=Math.Min(work.Height,Math.Max(388,Math.Min(680,model.Groups.Count*tabSize+24)));
            Left=model.LeftEdge ? work.Left : work.Right-Width;
            Top=work.Top+(work.Height-Height)*model.Vertical;
            card.Width=cardWidth;
            card.MaxHeight=Height-18;
            rail.Width=tabSize+4;
            rail.MaxHeight=Height-12;
            rail.HorizontalAlignment=model.LeftEdge ? HorizontalAlignment.Left : HorizontalAlignment.Right;
            card.HorizontalAlignment=rail.HorizontalAlignment;
            double offset=tabSize+5;
            card.Margin=model.LeftEdge ? new Thickness(offset,0,0,0) : new Thickness(0,0,offset,0);
            card.Background=model.UseClearPanel()?UI.ClearBackground():UI.Glass(model.Opacity);
        }
        void SetupTray() {
            tray.Icon=System.Drawing.Icon.ExtractAssociatedIcon(System.Reflection.Assembly.GetExecutingAssembly().Location);
            UpdateTrayMenu();
            tray.MouseClick+=(s,e)=>{if(e.Button==Forms.MouseButtons.Left) Wake();};
            tray.Visible=true;
        }
        void UpdateTrayMenu() {
            var previous=tray.ContextMenuStrip;
            tray.Text=L.T("轻屉 · 单击展开，右键管理");
            var menu=new Forms.ContextMenuStrip();
            menu.Items.Add(L.T("展开轻屉"),null,(s,e)=>Wake());
            menu.Items.Add(L.T("快捷轮盘"),null,(s,e)=>Dispatcher.BeginInvoke(new Action(()=>ShowWheel(false))));
            menu.Items.Add(L.T("新建分类…"),null,(s,e)=>Edit(null));
            menu.Items.Add(L.T("管理分类和外观"),null,(s,e)=>{ Wake();Menu(active,card); });
            var autoHide=new Forms.ToolStripMenuItem(L.T("自动隐藏侧边栏"),null,(s,e)=>ToggleRail());
            var startup=new Forms.ToolStripMenuItem(L.T("开机自启"),null,(s,e)=>ToggleStartup());
            menu.Items.Add(autoHide);
            menu.Items.Add(startup);
            menu.Items.Add(TrayLanguages());
            menu.Opening+=(s,e)=>{autoHide.Checked=model.AutoHide;startup.Checked=StartupLink.Enabled;};
            menu.Items.Add(L.T("恢复所有已收纳的桌面图标"),null,(s,e)=>RestoreAll());
            menu.Items.Add(new Forms.ToolStripSeparator());
            menu.Items.Add(L.T("退出轻屉"),null,(s,e)=>Close());
            tray.ContextMenuStrip=menu;
            if(previous!=null)previous.Dispose();

        }
        public void Wake() {
            if(closed)return;
            if(WindowState==WindowState.Minimized) WindowState=WindowState.Normal;
            hidden=false;surface.Visibility=Visibility.Visible;
            Activate();
            Reveal(active??model.Groups[0]);
            grace=45;
        }
        void Tick() {
            if(paused || popup!=null || closed || dragSource!=null || wheel!=null) return;
            if(++ticks%5==0) {
                if(WindowState==WindowState.Minimized) WindowState=WindowState.Normal;
                if(work!=SystemParameters.WorkArea) {Position();BuildTabs();if(active!=null) Fill();}
                bool hide=grace<=0 && Native.ShouldHide(handle,model.DesktopOnly && !pinned);
                if(hide!=hidden) {
                    hidden=hide;
                    surface.Visibility=hidden?Visibility.Hidden:Visibility.Visible;
                    if(hidden && !pinned) Collapse();
                }
            }
            if(hidden)return;
            if(grace>0) grace--;
            if(model.AutoHide) {
                var pointer=Forms.Cursor.Position;
                TrackEdge(PointFromScreen(new Point(pointer.X,pointer.Y)));
                if(railHidden)return;
            }
            if(hover!=null && !pinned && !model.ClickOnly && hover!=active && ++hoverTicks>=2)
                Reveal(hover);
            // Transparent space outside the drawer should still pass through desktop clicks.
            if(active==null || folding || pinned || grace>0 || rail.IsMouseOver || card.IsMouseOver) {idle=0;return;}
            if(++idle>=5) Collapse();
        }
        void BuildTabs() {
            tabs.Children.Clear();
            tabViews.Clear();
            hover=null;
            foreach(var group in model.Groups) {
                var g=group;
                var tab=new Border{Width=tabSize-2,Height=tabSize-6,Margin=new Thickness(3,3,3,3),
                    Child=UI.Icon(g.Glyph,g.Color,25),Cursor=Cursors.Hand,BorderThickness=new Thickness(1),
                    CornerRadius=new CornerRadius(15),ToolTip=g.DisplayName()+"  ·  "+g.Items.Count+L.T(" 项\n右键管理分类")};
                ToolTipService.SetInitialShowDelay(tab,700);
                tab.MouseEnter+=(s,e)=>{hover=g;hoverTicks=0;idle=0;grace=0;PaintTabs();if(folding && !model.ClickOnly) Reveal(g);};
                tab.MouseLeave+=(s,e)=>{if(hover==g) hover=null;PaintTabs();};
                tab.MouseLeftButtonUp+=(s,e)=>{
                    e.Handled=true;
                    if(active==g && (model.ClickOnly || pinned)) {hover=null;pinned=false;Collapse();}
                    else Reveal(g);
                };
                tab.MouseRightButtonUp+=(s,e)=>{e.Handled=true;Reveal(g);Menu(g,tab);};
                AllFiles(tab,()=>g);
                tabs.Children.Add(tab);
                tabViews.Add(tab);
            }
            PaintTabs();
        }
        void PaintTabs() {
            for(int i=0;i<tabViews.Count;i++) {
                Group g=model.Groups[i]; Border b=tabViews[i];
                bool on=g==active, hot=g==hover;
                var tint=UI.Tone(g.Color);
                b.Background=new LinearGradientBrush(on || hot ?
                    Color.FromRgb((byte)(26+tint.R*.23),(byte)(43+tint.G*.27),(byte)(66+tint.B*.31)):
                    UI.Tone("#253654"),UI.Tone("#101B30"),65){Opacity=on?0.98:model.Opacity/100.0};
                b.BorderBrush=on || hot ? UI.Brush(g.Color):UI.Brush("#BCD9FA",0.22);
                b.Effect=on?new DropShadowEffect{BlurRadius=9,ShadowDepth=0,Color=tint,Opacity=0.31}:null;
                b.ToolTip=g.DisplayName()+"  ·  "+g.Items.Count+L.T(" 项\n右键管理分类");
            }
        }
        internal void Reveal(Group g) {
            if(g==null || !model.Groups.Contains(g))return;
            SetRailHidden(false);
            bool animate=folding || active!=g || card.Visibility!=Visibility.Visible;
            folding=false;
            active=g;idle=0;
            card.Visibility=Visibility.Visible;
            PaintTabs();
            Fill();
            tabViews[model.Groups.IndexOf(g)].BringIntoView();
            if(animate && !preview && SystemParameters.ClientAreaAnimation) {
                var ease=new CubicEase{EasingMode=EasingMode.EaseOut};
                var t=TimeSpan.FromMilliseconds(195);
                slide.BeginAnimation(TranslateTransform.XProperty,new DoubleAnimation(model.LeftEdge?-55:55,0,t){EasingFunction=ease});
                card.BeginAnimation(OpacityProperty,new DoubleAnimation(0,1,t){EasingFunction=ease});
            }
        }
        internal void Collapse() {
            if(active==null || folding)return;
            if(!preview && !hidden && SystemParameters.ClientAreaAnimation) {
                folding=true;
                var t=TimeSpan.FromMilliseconds(125);
                var fade=new DoubleAnimation(0,t);
                fade.Completed+=(s,e)=>{if(folding) FinishCollapse();};
                card.BeginAnimation(OpacityProperty,fade);
                slide.BeginAnimation(TranslateTransform.XProperty,new DoubleAnimation(model.LeftEdge?-40:40,t));
            } else FinishCollapse();
        }
        void FinishCollapse() {
            folding=false;
            active=null;
            card.Visibility=Visibility.Collapsed;
            card.BeginAnimation(OpacityProperty,null);
            slide.BeginAnimation(TranslateTransform.XProperty,null);
            idle=0;
            PaintTabs();
        }
        void AllFiles(Border target,Func<Group> get) {
            target.AllowDrop=true;
            target.DragOver+=(s,e)=>{
                e.Handled=true;
                var g=get();
                if(g==null || !e.Data.GetDataPresent(DataFormats.FileDrop)) {e.Effects=DragDropEffects.None;return;}
                e.Effects=(e.AllowedEffects & DragDropEffects.Link)!=0?DragDropEffects.Link:(e.AllowedEffects & DragDropEffects.Copy);
                if(g!=active || folding) Reveal(g);
                idle=0;grace=9;
            };
            target.Drop+=(s,e)=>{
                e.Handled=true;
                var paths=e.Data.GetData(DataFormats.FileDrop) as string[];
                var g=get();
                if(paths==null || g==null)return;
                e.Effects=(e.AllowedEffects & DragDropEffects.Link)!=0?DragDropEffects.Link:(e.AllowedEffects & DragDropEffects.Copy);
                Dispatcher.BeginInvoke(new Action(()=>{if(!closed && model.Groups.Contains(g))Add(g,paths);}));
            };
        }
        internal void Add(Group g,string[] paths) {
            foreach(string path in paths)cache.Remove(path);
            g.Add(paths);
            var errors=new List<string>();
            foreach(string path in paths.Distinct(StringComparer.OrdinalIgnoreCase)) {
                try {
                    if(desktop.IsDesktop(path))desktop.Collect(path);
                    else if(desktop.IsPublic(path))errors.Add(Group.Label(path)+L.T(" · 公共桌面只收起 .lnk 和 .url 快捷方式。"));
                } catch(Exception ex) {errors.Add(Group.Label(path)+" · "+ex.Message);}
            }
            Save();
            desktop.Refresh();
            Reveal(g);grace=18;
            if(errors.Count>0)Report(errors);
        }
        void Choose() {
            var dlg=new OpenFileDialog{Title=L.T("添加文件或快捷方式"),Filter=L.T("所有文件|*.*"),Multiselect=true,DereferenceLinks=false};
            paused=true;
            try {if(dlg.ShowDialog(this)==true)Add(active,dlg.FileNames);}
            finally {paused=false;grace=12;}
        }
        void Fill() {
            var g=active;
            if(g==null)return;
            var content=new DockPanel();
            var header=new DockPanel{Height=38};
            var more=UI.Hit(UI.Icon("dots","#F0F6FF",19),L.T("分类与外观"),()=>Menu(g,card));
            more.Width=34; DockPanel.SetDock(more,Dock.Right);header.Children.Add(more);
            var pin=UI.Hit(UI.Icon("pin",pinned?g.Color:"#F2F7FF",20),pinned?L.T("取消固定"):L.T("固定展开"),()=>{
                pinned=!pinned;Fill();grace=6;
            });
            pin.Width=36; DockPanel.SetDock(pin,Dock.Right);header.Children.Add(pin);
            var create=UI.Hit(UI.Icon("plus","#F2F7FF",18),L.T("新建分类"),()=>Edit(null));
            create.Width=34;DockPanel.SetDock(create,Dock.Right);header.Children.Add(create);
            var openWheel=UI.Hit(UI.Icon("wheel","#C6F6FF",20),L.T("快捷轮盘 · 单击鼠标中键"),()=>ShowWheel(false));
            openWheel.Width=34;DockPanel.SetDock(openWheel,Dock.Right);header.Children.Add(openWheel);
            var mark=new Border{Width=34,Height=34,CornerRadius=new CornerRadius(11),
                Background=UI.Brush(g.Color,.14),Child=UI.Icon(g.Glyph,g.Color,21),Margin=new Thickness(0,0,10,0)};
            header.Children.Add(mark);
            var title=UI.Text(g.DisplayName(),18,"#F7FAFF",true);
            title.ToolTip=g.DisplayName();
            header.Children.Add(title);
            DockPanel.SetDock(header,Dock.Top);content.Children.Add(header);
            var line=new Border{Height=1,Background=UI.Brush("#AAC9F9",.15),Margin=new Thickness(0,10,0,7)};
            DockPanel.SetDock(line,Dock.Top);content.Children.Add(line);
            var addText=UI.Text(L.T("＋  拖入文件或快捷方式"),13,g.Color,true);
            addText.HorizontalAlignment=HorizontalAlignment.Center;
            var add=UI.Hit(addText,L.T("单击选文件，也可拖入文件夹"),Choose);
            add.Height=43;
            var footer=new Grid{Margin=new Thickness(0,9,0,0)};
            footer.Children.Add(new System.Windows.Shapes.Rectangle{RadiusX=10,RadiusY=10,Stroke=UI.Brush(g.Color,.45),
                StrokeDashArray=new DoubleCollection{3,4},Fill=UI.Brush(g.Color,0.065)});
            footer.Children.Add(add);
            DockPanel.SetDock(footer,Dock.Bottom);
            content.Children.Add(footer);
            if(g.Items.Count==0) {
                var empty=new StackPanel{VerticalAlignment=VerticalAlignment.Center};
                empty.Children.Add(UI.Icon(g.Glyph,g.Color,46));
                var help=UI.Text(L.T("把常用文件拖到这里"),14,"#DAE7F7");
                help.HorizontalAlignment=HorizontalAlignment.Center;help.Margin=new Thickness(0,14,0,0);
                empty.Children.Add(help);
                content.Children.Add(new Border{Height=168,Child=empty});
            } else {
                var items=new System.Windows.Controls.Primitives.UniformGrid{Columns=3};
                foreach(string path in g.Items) items.Children.Add(Tile(g,path));
                var scroller=new ScrollViewer{Content=items,MaxHeight=Math.Min(222,Math.Max(78,Height-170)),
                    VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};
                content.Children.Add(scroller);
            }
            card.Child=content;
        }
        Border Tile(Group g,string path) {
            var stack=new StackPanel{VerticalAlignment=VerticalAlignment.Center};
            ImageSource image;
            cache.TryGetValue(path,out image);
            var icon=new Border{Height=42,Width=42};
            icon.Child=image==null?(UIElement)UI.Icon(path.EndsWith(".url",StringComparison.OrdinalIgnoreCase)?"globe":"file","#D6E6FF",34):new Image{Source=image,Stretch=Stretch.Uniform};
            stack.Children.Add(icon);
            var label=UI.Text(Group.Label(path),13.5);
            label.Margin=new Thickness(4,7,4,0);
            label.TextAlignment=TextAlignment.Center;
            stack.Children.Add(label);
            var tile=UI.Hit(stack,path,()=>Launch(path));
            if(desktop.IsDesktop(path)) EnableReturn(tile,g,path);
            tile.Height=100;tile.Margin=new Thickness(3,4,3,4);
            tile.CornerRadius=new CornerRadius(14);
            tile.BorderThickness=new Thickness(1);
            var rest=UI.Brush("#DBECFF",.048);
            var outline=UI.Brush("#DFF3FF",.07);
            tile.Background=rest;tile.BorderBrush=outline;
            tile.MouseEnter+=(s,e)=>{tile.BorderBrush=UI.Brush(g.Color,.44);tile.Background=UI.Brush(g.Color,.12);};
            tile.MouseLeave+=(s,e)=>{tile.BorderBrush=outline;tile.Background=rest;};
            tile.LostKeyboardFocus+=(s,e)=>tile.Background=rest;
            tile.Tag=path;
            tile.MouseRightButtonUp+=(s,e)=>{e.Handled=true;ItemMenu(g,path,tile);};
            if(image==null && !cache.ContainsKey(path)) {
                if(preview) {
                    try {icon.Child=new Image{Source=Native.Icon(path)};} catch {}
                } else LoadIcon(path,icon);
            }
            return tile;
        }
        readonly Dictionary<string,List<WeakReference>> waiting=new Dictionary<string,List<WeakReference>>(StringComparer.OrdinalIgnoreCase);
        void LoadIcon(string path,Border element) {
            ImageSource saved;
            if(cache.TryGetValue(path,out saved) && saved!=null) {
                element.Child=new Image{Source=saved,Stretch=Stretch.Uniform};
                return;
            }
            List<WeakReference> targets;
            if(waiting.TryGetValue(path,out targets)) {targets.Add(new WeakReference(element));return;}
            waiting[path]=new List<WeakReference>{new WeakReference(element)};
            System.Threading.Tasks.Task.Run(()=>{
                ImageSource image=null;
                try {image=Native.Icon(path);} catch(Exception) { /* keep the generic file icon */ }
                Dispatcher.BeginInvoke(new Action(()=>{
                    if(closed)return;
                    if(cache.Count>400)cache.Clear();
                    cache[path]=image;
                    if(image!=null)
                        foreach(var weak in waiting[path]) {
                            var icon=weak.Target as Border;
                            if(icon!=null) icon.Child=new Image{Source=image};
                        }
                    waiting.Remove(path);
                }));
            });
        }
        void Launch(string path) {
            try {
                Process.Start(new ProcessStartInfo(path){UseShellExecute=true});
                if(model.Wheel.Recommend) {model.Wheel.Record(path);Save();}
                if(!pinned)Collapse();
            } catch(Exception ex) {Notice(L.T("无法打开文件，请检查它是否已移动。\n")+ex.Message);}
        }
        void Notice(string text) {
            paused=true;
            try {MessageBox.Show(this,text,L.T("轻屉"),MessageBoxButton.OK,MessageBoxImage.Information);}
            finally {paused=false;grace=10;}
        }
        void Save() {
            try {store.Save(model);}
            catch(Exception e){Notice(L.T("未能保存布局。\n")+e.Message);}
        }
    }
}
