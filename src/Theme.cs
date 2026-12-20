using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Shape = System.Windows.Shapes.Path;

namespace LightDrawer {
    static class UI {
        public static readonly string[] Colors={"#56E5FF","#C6A4FF","#FFD36A","#61E9BD","#FF94B6","#8DAFFF","#FFAB72","#EDF5FF"};
        public static readonly string[] Icons={"game","code","folder","chat","star","music","image","work","book","heart","globe","box"};
        public static readonly string[] IconNames={"游戏","代码","文件夹","聊天","收藏","音乐","相册","工作","阅读","喜欢","网络","收纳"};
        static readonly Dictionary<string,string> Shapes=new Dictionary<string,string>{
            {"picker","M14,5 L17,2 Q19,0 22,3 Q24,5 21,8 L18,11 M11,5 L19,13 M13,7 L4,16 L3,21 L8,20 L17,11 M7,14 L11,18"},
            {"sticker","M5,3 H19 Q21,3 21,5 V14 L14,21 H5 Q3,21 3,19 V5 Q3,3 5,3 Z M14,21 V14 H21 M7,8 H16 M7,12 H11"},
            {"history","M8,5 H5 V22 H19 V5 H16 M8,3 H16 V7 H8 Z M9,12 H15 M9,16 H13"},
            {"timer","M3,14 A9,9 0 1 1 21,14 A9,9 0 1 1 3,14 M12,9 V14 L15,16 M9,1 H15 M12,1 V5 M19,7 L21,5"},
            {"ontop","M3,10 V20 H15 V16 M8,4 H22 V15 H8 Z M12,10 L15,7 18,10 M15,7 V12"},
            {"check","M4,12 L10,18 L21,6"},
            {"tools","M3,4 H10 V11 H3 Z M15,4 H21 V10 H15 Z M3,16 H9 V22 H3 Z M18,14 V22 M14,18 H22"},
            {"clip","M3,9 V5 Q3,3 5,3 H9 M15,3 H19 Q21,3 21,5 V9 M21,15 V19 Q21,21 19,21 H15 M9,21 H5 Q3,21 3,19 V15 M7,12 H17 M12,7 V17"},
            {"calc","M6,2 H18 Q20,2 20,4 V20 Q20,22 18,22 H6 Q4,22 4,20 V4 Q4,2 6,2 Z M8,6 H16 V9 H8 Z M8,14 h.3 M12,14 h.3 M16,14 h.3 M8,18 h.3 M12,18 h.3 M16,18 h.3"},
            {"note","M5,4 H19 Q21,4 21,6 V20 Q21,22 19,22 H5 Q3,22 3,20 V6 Q3,4 5,4 Z M8,2 V6 M16,2 V6 M8,11 H16 M8,16 H13"},
            {"pulse","M2,12 H6 L9,5 L14,19 L17,12 H22 M3,20 H7 M17,4 H21"},
            {"sliders","M3,7 H6 M12,7 H21 M3,17 H12 M18,17 H21 M6,7 A3,3 0 1 0 12,7 A3,3 0 1 0 6,7 M12,17 A3,3 0 1 0 18,17 A3,3 0 1 0 12,17"},
            {"chevron","M5,9 L12,16 19,9"},
            {"wheel","M12,2 A10,10 0 1 0 12,22 A10,10 0 1 0 12,2 M12,8 A4,4 0 1 0 12,16 A4,4 0 1 0 12,8 M12,2 V8 M12,16 V22 M2,12 H8 M16,12 H22 M5,5 L9,9 M15,15 L19,19 M5,19 L9,15 M15,9 L19,5"},
            {"game","M4,7 Q5,4 9,6 L15,6 Q19,4 20,7 L22,17 Q22,22 18,19 L15,16 H9 L6,19 Q2,22 2,17 Z M6,11 H10 M8,9 V13 M15,12 h0.4 M18,10 h0.4"},
            {"code","M7,6 L1.8,12 7,18 M17,6 L22.2,12 17,18 M14.5,3 L9.5,21"},
            {"folder","M2,7 Q2,4 4,4 H9 L12,7 H20 Q22,7 22,9 V18 Q22,20 20,20 H4 Q2,20 2,18 Z M2,10 H22"},
            {"chat","M16,14 H10 L5,18 V14 H4 Q2,14 2,11 V6 Q2,3 5,3 H15 Q18,3 18,6 V11 Q18,14 16,14 M21,9 Q22,9 22,12 V16 Q22,18 20,18 H19 V22 L14,18 H10"},
            {"star","M12,2 L15,8.5 22,9 17,14 18.5,21 12,17.5 5.5,21 7,14 2,9 9,8.5 Z"},
            {"music","M9,18 V6 L21,3 V15 M9,18 A3.5,2.7 0 1 1 8.9,17.9 M21,15 A3.5,2.7 0 1 1 20.9,14.9"},
            {"image","M5,3 H19 Q22,3 22,6 V18 Q22,21 19,21 H5 Q2,21 2,18 V6 Q2,3 5,3 M2,17 L8,11 14,17 17,14 22,19 M17,8 A2,2 0 1 1 16.9,7.9"},
            {"work","M3,7 H21 V20 H3 Z M8,7 V4 H16 V7 M3,11 Q12,15 21,11 M12,12 V15"},
            {"book","M12,6 Q7,3 2,5 V20 Q7,18 12,21 Q17,18 22,20 V5 Q17,3 12,6 V21"},
            {"heart","M12,21 L4,13 C-2,6 6,0 12,7 C18,0 26,6 20,13 Z"},
            {"globe","M2,12 A10,10 0 1 0 22,12 A10,10 0 1 0 2,12 M2,12 H22 M12,2 Q3,12 12,22 Q21,12 12,2"},
            {"box","M2,7 L12,2 22,7 12,12 Z M2,7 V17 L12,22 22,17 V7 M12,12 V22 M7,4.5 L17,9.5"},
            {"pin","M14,2 L22,10 19,10 15,15 15,20 4,9 9,9 14,4 Z M9,15 L2,22"},
            {"plus","M12,3 V21 M3,12 H21"},
            {"dots","M3,12 H3.2 M12,12 H12.2 M21,12 H21.2"},
            {"file","M5,2 H14 L20,8 V22 H5 Z M14,2 V8 H20 M9,13 H16 M9,17 H14"},
            {"close","M5,5 L19,19 M19,5 L5,19"}
        };
        public static Color Tone(string value) {
            try {return (Color)ColorConverter.ConvertFromString(value);}
            catch {return Color.FromRgb(86,229,255);}
        }
        public static SolidColorBrush Brush(string value,double alpha=1) {
            var b=new SolidColorBrush(Tone(value)){Opacity=alpha}; b.Freeze(); return b;
        }
        public static TextBlock Text(string text,double size,string color="#F4F8FF",bool bold=false) {
            return new TextBlock{Text=text,FontSize=size,Foreground=Brush(color),
                FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal,VerticalAlignment=VerticalAlignment.Center,
                TextTrimming=TextTrimming.CharacterEllipsis};
        }
        public static Viewbox Icon(string key,string color,double size) {
            var canvas=new Canvas{Width=24,Height=24};
            string def;
            if(key==null || !Shapes.TryGetValue(key,out def)) def=Shapes["folder"];
            canvas.Children.Add(new Shape{Data=Geometry.Parse(def),Stroke=Brush(color),
                StrokeThickness=key=="dots"?4:1.85,StrokeLineJoin=PenLineJoin.Round,
                StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round});
            return new Viewbox{Width=size,Height=size,Child=canvas,VerticalAlignment=VerticalAlignment.Center};
        }
        public static Border Hit(UIElement child,string tip,Action action,int radius=10) {
            var b=new Border{Child=child,CornerRadius=new CornerRadius(radius),Background=Brushes.Transparent,
                Cursor=Cursors.Hand,Focusable=true,ToolTip=tip};
            ToolTipService.SetInitialShowDelay(b,550);
            b.MouseEnter+=(s,e)=>b.Background=Brush("#FFFFFF",0.12);
            b.MouseLeave+=(s,e)=>b.Background=Brushes.Transparent;
            b.GotKeyboardFocus+=(s,e)=>b.Background=Brush("#FFFFFF",0.12);
            b.LostKeyboardFocus+=(s,e)=>b.Background=Brushes.Transparent;
            b.MouseLeftButtonUp+=(s,e)=>{e.Handled=true; action();};
            b.KeyDown+=(s,e)=>{if(e.Key==Key.Enter || e.Key==Key.Space) {e.Handled=true;action();}};
            return b;
        }
        public static MenuItem Option(string title,Action act,bool check=false) {
            var m=new MenuItem{Header=title,IsChecked=check,Padding=new Thickness(8,6,12,6)};
            if(act!=null) m.Click+=(s,e)=>act();
            return m;
        }
        public static Brush ClearBackground() {
            var bg=new LinearGradientBrush{StartPoint=new Point(0,0),EndPoint=new Point(.85,1)};
            bg.GradientStops.Add(new GradientStop(Tone("#253754"),0));
            bg.GradientStops.Add(new GradientStop(Tone("#18273F"),.48));
            bg.GradientStops.Add(new GradientStop(Tone("#101B30"),1));
            bg.Freeze();
            return bg;
        }
        public static LinearGradientBrush Glass(int opacity) {
            return new LinearGradientBrush(Tone("#324D72"),Tone("#162942"),65){Opacity=opacity/100.0};
        }
        public static FontFamily InterfaceFont() {
            return new FontFamily(L.English?"Segoe UI, Microsoft YaHei UI":"Microsoft YaHei UI, Segoe UI");
        }
        public static void Configure(Window w) {
            w.WindowStyle=WindowStyle.None;
            w.AllowsTransparency=true;
            w.Background=Brushes.Transparent;
            w.ShowInTaskbar=false;
            w.ResizeMode=ResizeMode.NoResize;
            w.FontFamily=InterfaceFont();
            w.UseLayoutRounding=true;
            TextOptions.SetTextFormattingMode(w,TextFormattingMode.Display);
            RenderOptions.SetBitmapScalingMode(w,BitmapScalingMode.HighQuality);
        }
    }

    sealed class GroupDialog : Window {
        readonly Layout model;
        readonly Group original;
        readonly TextBox name;
        readonly WrapPanel icons,colors;
        readonly TextBlock error;
        string glyph,tint;
        public Group Result {get;private set;}
        public GroupDialog(Layout layout,Group group) {
            model=layout; original=group;
            glyph=group==null?"star":group.Glyph;
            tint=group==null?UI.Colors[layout.Groups.Count%UI.Colors.Length]:group.Color;
            UI.Configure(this);
            Title=group==null?L.T("新建分类"):L.T("编辑分类");
            Topmost=true;
            WindowStartupLocation=WindowStartupLocation.CenterScreen;
            Width=388;
            SizeToContent=SizeToContent.Height;
            var body=new StackPanel();
            Content=new Border{Background=UI.ClearBackground(),BorderBrush=UI.Brush("#455B76"),
                BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(20),Padding=new Thickness(24),Child=body};
            var head=UI.Text(Title,20,"#F7FBFF",true);
            head.MouseLeftButtonDown+=(s,e)=>DragMove();
            body.Children.Add(head);
            name=new TextBox{Text=group==null?"":group.DisplayName(),MaxLength=24,FontSize=16,Padding=new Thickness(9,7,9,7),
                Margin=new Thickness(0,16,0,0),Background=UI.Brush("#0E1D33"),Foreground=Brushes.White,CaretBrush=Brushes.White,
                BorderBrush=UI.Brush("#6982A3"),ToolTip=L.T("输入分类名称")};
            body.Children.Add(name);
            error=UI.Text("",12,"#FFA9AE");error.Height=22;
            body.Children.Add(error);
            body.Children.Add(UI.Text(L.T("分类图标"),13,"#C6D9F3"));
            icons=new WrapPanel{Margin=new Thickness(0,6,0,12)};body.Children.Add(icons);
            body.Children.Add(UI.Text(L.T("标签颜色"),13,"#C6D9F3"));
            colors=new WrapPanel{Margin=new Thickness(0,6,0,20)};body.Children.Add(colors);
            PaintChoices();
            var actions=new Grid();
            var cancel=UI.Hit(UI.Text(L.T("取消"),15),null,()=>DialogResult=false);
            cancel.Padding=new Thickness(18,9,18,9);
            cancel.HorizontalAlignment=HorizontalAlignment.Left;
            actions.Children.Add(cancel);
            var label=UI.Text(group==null?L.T("创建分类"):L.T("保存修改"),15,"#10243A",true);
            var save=UI.Hit(label,null,Accept);
            save.Padding=new Thickness(22,10,22,10);
            actions.Children.Add(new Border{Background=UI.Brush("#79EFDA"),CornerRadius=new CornerRadius(10),
                HorizontalAlignment=HorizontalAlignment.Right,Child=save});
            body.Children.Add(actions);
            Loaded+=(s,e)=>{name.Focus();name.SelectAll();};
            PreviewKeyDown+=(s,e)=>{
                if(e.Key==Key.Escape) {e.Handled=true;DialogResult=false;}
                else if(e.Key==Key.Enter && name.IsKeyboardFocused) {e.Handled=true;Accept();}
            };
        }
        void PaintChoices() {
            icons.Children.Clear();
            colors.Children.Clear();
            for(int i=0;i<UI.Icons.Length;i++) {
                var id=UI.Icons[i];
                var pick=UI.Hit(UI.Icon(id,tint,23),L.T(UI.IconNames[i]),()=>{glyph=id;PaintChoices();});
                icons.Children.Add(Frame(id==glyph,pick,54,46));
            }
            foreach(string color in UI.Colors) {
                var dot=new Border{Background=UI.Brush(color),Width=21,Height=21,CornerRadius=new CornerRadius(12)};
                colors.Children.Add(Frame(tint==color,UI.Hit(dot,color,()=>{tint=color;PaintChoices();}),41,38));
            }
        }
        Border Frame(bool active,UIElement child,int width,int height) {
            return new Border{Width=width-4,Height=height-4,Margin=new Thickness(2),Child=child,
                Background=UI.Brush("#FFFFFF",active?0.12:0.03),BorderBrush=active?UI.Brush(tint):Brushes.Transparent,
                BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(9)};
        }
        void Accept() {
            string text=name.Text.Trim();
            if(original!=null && text==original.DisplayName())text=original.Name;
            if(!model.Available(text,original)) {
                error.Text=text.Length==0?L.T("请填写分类名称"):L.T("这个分类名已经用过了");
                name.Focus();return;
            }
            Result=new Group(text,glyph,tint);
            DialogResult=true;
        }
    }
}
