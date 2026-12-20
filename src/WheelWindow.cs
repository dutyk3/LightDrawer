using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
using Point=System.Windows.Point;
using PixelPoint=System.Drawing.Point;

namespace LightDrawer {
    sealed class WheelWindow : Window {
        const double CX=320,CY=220,FaceWidth=640,FaceHeight=540;
        const int Tools=WheelLayout.Tools,FirstTool=WheelLayout.FirstTool;
        readonly Canvas face=new Canvas{Width=FaceWidth,Height=FaceHeight,Background=Brushes.Transparent};
        readonly Canvas dial=new Canvas{IsHitTestVisible=false};
        readonly Canvas fan=new Canvas{IsHitTestVisible=false,Opacity=0};
        readonly Path bridge=new Path{Fill=UI.Brush("#0A1324",.89),Opacity=0,IsHitTestVisible=false};
        readonly Path[] petals;
        readonly FrameworkElement[] icons;
        readonly Canvas[] leaves;
        readonly WheelTools[] tools;
        readonly Action<int> openTool;
        readonly Brush toolFill=new LinearGradientBrush(UI.Tone("#206766"),UI.Tone("#124351"),65);
        readonly Brush toolHot=new LinearGradientBrush(UI.Tone("#228F85"),UI.Tone("#115366"),65);
        readonly Brush mint=UI.Brush("#80FCE0");
        readonly Brush outer=new LinearGradientBrush(UI.Tone("#1E334F"),UI.Tone("#112038"),75);
        internal bool Expanded {get;private set;}
        bool Animate {get{return IsLoaded && SystemParameters.ClientAreaAnimation;}}
        readonly TextBlock heading=UI.Text(L.T("快捷轮盘"),L.English?15:17,"#F5FBFF",true);
        readonly TextBlock helper=UI.Text("",L.English?11:12,"#AFC7E7");
        readonly Layout model;
        readonly Action<string> launch;
        readonly Action<int,string> assign;
        readonly Action<int> add;
        readonly Action<string,Border> load;
        readonly Brush normal=new LinearGradientBrush(UI.Tone("#293C59"),UI.Tone("#152239"),64);
        readonly Brush hot=new LinearGradientBrush(UI.Tone("#197B97"),UI.Tone("#174066"),64);
        readonly Brush line=UI.Brush("#99BCEB",.30);
        readonly Brush accent=UI.Brush("#75EDFF");
        string[] entries;
        int selected=-2;
        bool moved,done,menuOpen;
        PixelPoint start;
        public bool Holding {get;private set;}

        public WheelWindow(Layout data,bool holding,Action<string> open,Action<int> pick,
                            Action<int,string> setSlot,Action<string,Border> iconLoader,Action<int> toolLauncher=null,Action configure=null) {
            openTool=toolLauncher;
            tools=WheelTools.Resolve(data.Wheel.ToolIds);
            leaves=new Canvas[tools.Length];
            petals=new Path[FirstTool+tools.Length];
            icons=new FrameworkElement[petals.Length];
            model=data;Holding=holding;launch=open;add=pick;assign=setSlot;load=iconLoader;
            UI.Configure(this);
            Title=L.T("轻屉 · 快捷轮盘");
            Topmost=true;
            WindowStartupLocation=WindowStartupLocation.Manual;
            Width=FaceWidth;Height=FaceHeight;
            Content=new Viewbox{Child=face};
            Build();
            PreviewKeyDown+=(s,e)=>{
                if(e.Key==Key.Escape) {e.Handled=true;Close();}
                else if(e.Key>=Key.D1 && e.Key<=Key.D8) {e.Handled=true;Choose(e.Key-Key.D1);}
            };
            MouseMove+=(s,e)=>{
                if(menuOpen || done)return;
                if(Holding)Track(System.Windows.Forms.Cursor.Position,true);
                else Select(At(e.GetPosition(face)));
            };
            MouseLeave+=(s,e)=>{if(!Holding && !menuOpen)Select(-1);};
            MouseLeftButtonUp+=(s,e)=>{
                if(menuOpen || done)return;
                int i=At(e.GetPosition(face));
                if(i<0)Close(); else Choose(i);
            };
            MouseRightButtonUp+=(s,e)=>{
                e.Handled=true;
                int i=At(e.GetPosition(face));
                if(i<0)Close();
                else if(i>=Tools) {Close();if(configure!=null)configure();}
                else Options(i);
            };
            Deactivated+=(s,e)=>{if(!done && !menuOpen)Close();};
            Closing+=(s,e)=>done=true;
            Loaded+=(s,e)=>{
                if(!Animate)return;
                var scale=new ScaleTransform(1,1,CX,CY);
                dial.RenderTransform=scale;
                var pop=new DoubleAnimation(.93,1,TimeSpan.FromMilliseconds(165)){
                    EasingFunction=new BackEase{Amplitude=.45,EasingMode=EasingMode.EaseOut}};
                scale.BeginAnimation(ScaleTransform.ScaleXProperty,pop);
                scale.BeginAnimation(ScaleTransform.ScaleYProperty,pop);
                dial.BeginAnimation(OpacityProperty,Motion(.75,1,90));
            };
        }

        public void Place(PixelPoint cursor,System.Drawing.Rectangle bounds,double sx,double sy) {
            start=cursor;
            double scale=Math.Min(1,Math.Min(bounds.Width*sx/FaceWidth,bounds.Height*sy/FaceHeight));
            Width=FaceWidth*scale;Height=FaceHeight*scale;
            Left=WheelLayout.Limit(cursor.X*sx-CX*scale,bounds.Left*sx,bounds.Right*sx-Width);
            Top=WheelLayout.Limit(cursor.Y*sy-CY*scale,bounds.Top*sy,bounds.Bottom*sy-Height);
        }
        int At(Point p) {return WheelLayout.Hit(p.X-CX,p.Y-CY,Expanded?tools.Length:0);}
        public void Track(PixelPoint p,bool down) {
            if(done || !Holding || menuOpen)return;
            int hit=At(face.PointFromScreen(new Point(p.X,p.Y)));
            if(hit>=0 && (Math.Abs(p.X-start.X)>12 || Math.Abs(p.Y-start.Y)>12))moved=true;
            TrackSelection(moved?hit:-1,down,moved);
        }
        internal void TrackSelection(int slot,bool down,bool didMove) {
            if(done || !Holding || menuOpen)return;
            Select(slot);
            if(down)return;
            Holding=false;
            if(slot>=Tools || (slot>=0 && entries[slot]!=null)) Choose(slot);
            else if(didMove && slot<0)Close();
            else {selected=-2;Select(-1);}
        }
        internal void Choose(int i) {
            if(done)return;
            if(i==Tools) {Holding=false;selected=-2;Select(i);return;}
            if(i>=FirstTool) {
                if(!Expanded)return;
                Close();
                if(openTool!=null)openTool(Array.IndexOf(WheelTools.Items,tools[i-FirstTool]));
                return;
            }
            string path=entries[i];
            if(path==null){Options(i);return;}
            Close();
            launch(path);
        }
        void Options(int index) {
            Holding=false;Select(-1);menuOpen=true;
            string path=entries[index];
            var menu=new ContextMenu{FontFamily=FontFamily,FontSize=14};
            bool pinned=model.Wheel.IsFavorite(path);
            if(path!=null) {
                if(!pinned)menu.Items.Add(UI.Option(L.T("固定在此位置"),()=>{Close();assign(index,path);}));
                var move=UI.Option(L.T("移动或交换位置"),null);
                string[] directions={L.T("上"),L.T("右上"),L.T("右"),L.T("右下"),L.T("下"),L.T("左下"),L.T("左"),L.T("左上")};
                for(int j=0;j<entries.Length;j++) {
                    int dest=j;
                    if(dest==index || (!pinned && model.Wheel.Favorites[dest]!=null))continue;
                    string other=model.Wheel.Favorites[j];
                    move.Items.Add(UI.Option((j+1)+" · "+directions[j]+(other==null?"":"   "+Group.Label(other).Replace("_","__")),
                        ()=>{Close();assign(dest,path);}));
                }
                move.IsEnabled=move.Items.Count>0;
                menu.Items.Add(move);
                menu.Items.Add(UI.Option(pinned?L.T("移出轮盘"):L.T("移除此推荐"),()=>{Close();assign(-1,path);}));
                menu.Items.Add(new Separator());
            }
            var drawers=UI.Option(L.T("从抽屉选择"),null);
            foreach(var group in model.Groups) {
                if(group.Items.Count==0)continue;
                var category=UI.Option(group.DisplayName().Replace("_","__"),null);
                foreach(var item in group.Items) {
                    var choice=item;
                    var option=UI.Option(Group.Label(item).Replace("_","__"),()=>{Close();assign(index,choice);},choice==path);
                    option.ToolTip=item;
                    category.Items.Add(option);
                }
                drawers.Items.Add(category);
            }
            drawers.IsEnabled=drawers.Items.Count>0;
            menu.Items.Add(drawers);
            menu.Items.Add(UI.Option(path==null?L.T("浏览文件或快捷方式…"):L.T("选择文件替换…"),()=>{Close();add(index);}));
            menu.Closed+=(s,e)=>{menuOpen=false; if(!done)Activate();};
            menu.IsOpen=true;
        }
        static Point Polar(double degrees,double r) {
            double angle=degrees*Math.PI/180;
            return new Point(CX+Math.Sin(angle)*r,CY-Math.Cos(angle)*r);
        }
        static Geometry Segment(double start,double end,double inner,double radius) {
            double a=start+.55,b=end-.55,gap=.55*(radius/inner-1);
            var path=new StreamGeometry();
            using(var s=path.Open()) {
                s.BeginFigure(Polar(a,radius),true,true);
                s.ArcTo(Polar(b,radius),new Size(radius,radius),0,b-a>180,SweepDirection.Clockwise,true,false);
                s.LineTo(Polar(b-gap,inner),true,false);
                s.ArcTo(Polar(a+gap,inner),new Size(inner,inner),0,b-a-2*gap>180,SweepDirection.Counterclockwise,true,false);
            }
            path.Freeze();
            return path;
        }
        static void Put(Canvas canvas,FrameworkElement child,Point center,double width,double height) {
            child.Width=width;child.Height=height;
            Canvas.SetLeft(child,center.X-width/2);
            Canvas.SetTop(child,center.Y-height/2);
            canvas.Children.Add(child);
        }
        void Build() {
            entries=model.Wheel.Entries(model.Groups);
            // A completely transparent pixel in a layered window can pass the
            // mouse to the desktop. Bridge both rings even during the first frame.
            double half=WheelLayout.ToolStep(tools.Length)/2;
            bridge.Data=Segment(WheelLayout.ToolAngle(0,tools.Length)-half-1,
                WheelLayout.ToolAngle(leaves.Length-1,tools.Length)+half+1,185,304);
            face.Children.Add(bridge);
            face.Children.Add(fan);
            face.Children.Add(dial);
            var baseCircle=new Ellipse{Fill=UI.Brush("#0A1324",.96),
                Effect=new DropShadowEffect{BlurRadius=16,ShadowDepth=3,Opacity=.45}};
            Put(dial,baseCircle,new Point(CX,CY),415,415);
            for(int i=0;i<=Tools;i++) {
                petals[i]=new Path{Data=Segment(WheelLayout.Start(i),WheelLayout.End(i),78,204),
                    StrokeLineJoin=PenLineJoin.Round};
                dial.Children.Add(petals[i]);
            }
            for(int i=0;i<Tools;i++) {
                var path=entries[i];
                double angle=WheelLayout.Angle(i);
                var pos=Polar(angle,141);
                var icon=new Border{Child=UI.Icon(path==null?"plus":"file",path==null?"#8BAACF":"#DCEEFF",26)};
                icons[i]=icon;
                Put(dial,icon,new Point(pos.X,pos.Y-9),38,38);
                if(path!=null)load(path,icon);
                if(model.Wheel.IsFavorite(path))Put(dial,UI.Icon("star","#FFDA75",13),Polar(angle,189),13,13);
                var label=UI.Text(path==null?L.T("位置 ")+(i+1):Group.Label(path),12.5,path==null?"#AAC2DE":"#F3F8FF",true);
                label.TextAlignment=TextAlignment.Center;
                Put(dial,label,new Point(pos.X,pos.Y+(i==0?19:23)),i==1||i==7?68:80,20);
            }
            double axis=WheelLayout.Angle(Tools);
            var hub=Polar(axis,141);
            icons[Tools]=UI.Icon("tools","#97FFE6",30);
            Put(dial,icons[Tools],new Point(hub.X,hub.Y-10),30,30);
            var caption=UI.Text(L.T("小工具"),13,"#D1FFF3",true);
            caption.TextAlignment=TextAlignment.Center;
            Put(dial,caption,new Point(hub.X,hub.Y+19),66,21);
            var arrow=UI.Icon("chevron","#91FFDD",17);
            arrow.RenderTransformOrigin=new Point(.5,.5);
            arrow.RenderTransform=new RotateTransform(axis-180);
            Put(dial,arrow,Polar(axis,191),17,17);
            for(int j=0;j<leaves.Length;j++) {
                var item=tools[j];
                var leaf=leaves[j]=new Canvas();
                fan.Children.Add(leaf);
                double angle=WheelLayout.ToolAngle(j,tools.Length);
                var wedge=petals[FirstTool+j]=new Path{Data=Segment(angle-half,angle+half,213,301),
                    StrokeLineJoin=PenLineJoin.Round};
                leaf.Children.Add(wedge);
                var pos=Polar(angle,257);
                icons[FirstTool+j]=UI.Icon(item.Icon,item.Color,26);
                Put(leaf,icons[FirstTool+j],new Point(pos.X,pos.Y-11),26,26);
                var label=UI.Text(item.Name,L.English?10.5:12,"#F2FBFF",true);
                label.TextAlignment=TextAlignment.Center;
                Put(leaf,label,new Point(pos.X,pos.Y+17),L.English?82:78,19);
            }
            var center=new Ellipse{Fill=new LinearGradientBrush(UI.Tone("#223955"),UI.Tone("#0E1B2F"),78),
                Stroke=UI.Brush("#517494"),StrokeThickness=1.1};
            Put(dial,center,new Point(CX,CY),142,142);
            Put(dial,UI.Icon("wheel","#86E6F7",22),new Point(CX,CY-32),22,22);
            heading.TextAlignment=helper.TextAlignment=TextAlignment.Center;
            Put(dial,heading,new Point(CX,CY+1),127,26);
            Put(dial,helper,new Point(CX,CY+28),124,20);
            Select(-1);
        }
        static DoubleAnimation Motion(double from,double to,int ms) {
            return new DoubleAnimation(from,to,TimeSpan.FromMilliseconds(ms)){
                EasingFunction=new CubicEase{EasingMode=EasingMode.EaseOut},FillBehavior=FillBehavior.Stop};
        }
        void SetFan(bool show) {
            if(Expanded==show)return;
            Expanded=show;
            double current=fan.Opacity;
            fan.Opacity=show?1:0;
            bridge.Opacity=fan.Opacity;
            if(!Animate)return;
            bridge.BeginAnimation(OpacityProperty,Motion(show?.12:current,show?1:0,100));
            fan.BeginAnimation(OpacityProperty,Motion(current,show?1:0,show?125:95));
            var origin=Polar(WheelLayout.Angle(Tools),175);
            for(int j=0;j<leaves.Length;j++) {
                var pos=Polar(WheelLayout.ToolAngle(j,tools.Length),257);
                var offset=new TranslateTransform();
                leaves[j].RenderTransform=offset;
                double x=(origin.X-pos.X)*.32,y=(origin.Y-pos.Y)*.55;
                int duration=show?140+Math.Abs(j-1)*18:110;
                offset.BeginAnimation(TranslateTransform.XProperty,Motion(show?x:0,show?0:x,duration));
                offset.BeginAnimation(TranslateTransform.YProperty,Motion(show?y:0,show?0:y,duration));
            }
        }
        internal void Select(int i) {
            if(selected==i)return;
            // Keep the arc reachable when the pointer crosses a lower adjacent wedge.
            SetFan(i>=Tools || (Expanded && i>=2 && i<=6));
            selected=i;
            for(int j=0;j<petals.Length;j++) {
                var p=petals[j];
                bool active=i==j || (j==Tools && Expanded);
                p.Fill=j==Tools?(active?toolHot:toolFill):active?hot:j<Tools?normal:outer;
                p.Stroke=j==Tools?mint:active?accent:line;
                p.StrokeThickness=active?1.8:1;
                if(Animate && i==j) {
                    var icon=icons[j];
                    icon.RenderTransformOrigin=new Point(.5,.5);
                    var scale=new ScaleTransform();
                    icon.RenderTransform=scale;
                    scale.BeginAnimation(ScaleTransform.ScaleXProperty,Motion(1.16,1,180));
                    scale.BeginAnimation(ScaleTransform.ScaleYProperty,Motion(1.16,1,180));
                }
            }
            if(i>=FirstTool) {
                heading.Text=tools[i-FirstTool].Name;
                helper.Text=Holding?L.T("松开中键使用"):L.T("单击使用");
            } else if(i==Tools) {
                heading.Text=L.T("小工具");
                helper.Text=L.T("右键自选工具");
            } else if(i>=0) {
                heading.Text=entries[i]==null?L.T("添加收藏"):Group.Label(entries[i]);
                helper.Text=entries[i]==null?L.T("单击选择项目"):Holding?L.T("松开中键打开"):model.Wheel.IsFavorite(entries[i])?L.T("已固定 · 右键管理"):L.T("推荐 · 右键固定");
            } else {
                heading.Text=L.T("快捷轮盘");
                helper.Text=Holding?L.T("滑向图标后松开"):Array.IndexOf(entries,null)>=0?L.T("点 ＋ 添加项目"):L.T("右键管理 · 点此关闭");
            }
            Cursor=i<0?Cursors.Arrow:Cursors.Hand;
        }
    }
}
