using System;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace LightDrawer {
    sealed class Sticker:Window {
        readonly BitmapSource picture;
        public Sticker(BitmapSource picture) {
            this.picture=picture;
            UI.Configure(this);Topmost=true;
            var img=new Image{Source=picture,Stretch=Stretch.Uniform,Cursor=Cursors.SizeAll};
            Content=new Border{Child=img,Background=UI.Brush("#10213A"),BorderThickness=new Thickness(1),
                BorderBrush=UI.Brush("#80F0D6")};
            var area=SystemParameters.WorkArea;
            double scale=Math.Min(1,Math.Min(area.Width*.78/picture.PixelWidth,area.Height*.78/picture.PixelHeight));
            Width=Math.Max(20,picture.PixelWidth*scale)+2;Height=Math.Max(20,picture.PixelHeight*scale)+2;
            Localize();
            MouseLeftButtonDown+=(s,e)=>{if(e.ClickCount==2)Close();else DragMove();};
            MouseWheel+=(s,e)=>{
                double ratio=e.Delta>0?1.12:1/1.12;
                var p=e.GetPosition(this);
                double w=Width*ratio,h=Height*ratio;
                if(w<20 || h<20 || w>area.Width || h>area.Height)return;
                Left+=p.X*(1-ratio);Top+=p.Y*(1-ratio);
                Width=w;Height=h;
            };
            KeyDown+=(s,e)=>{
                if(e.Key==Key.Escape)Close();
                else if(e.Key==Key.C && Keyboard.Modifiers==ModifierKeys.Control)Copy();
            };
        }
        internal void Localize() {
            Title=L.T("轻屉 · 贴图");
            var menu=new ContextMenu();
            menu.Items.Add(UI.Option(L.T("复制图片    Ctrl+C"),Copy));
            menu.Items.Add(UI.Option(L.T("关闭贴图    双击"),Close));
            ContextMenu=menu;
        }
        void Copy() {
            try {Clipboard.SetImage(picture);}
            catch(Exception ex) {MessageBox.Show(this,ex.Message,L.T("复制图片失败"));}
        }
    }
    sealed class Countdown:Window {
        readonly Stopwatch clock=new Stopwatch();
        readonly DispatcherTimer tick=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(150)};
        readonly TextBlock digits=UI.Text("05:00",38,"#8DFFE6",true);
        readonly TextBox minutes=Field("5"),seconds=Field("00");
        readonly Border toggle,resetButton;
        readonly TextBlock minLabel=UI.Text("",14),secLabel=UI.Text("",14);
        TextBlock heading;
        Border dismiss;
        int duration;
        bool started;
        static TextBox Field(string value) {
            return new TextBox{Text=value,Width=53,FontSize=16,Padding=new Thickness(5),MaxLength=3,
                TextAlignment=TextAlignment.Center,Foreground=Brushes.White,Background=UI.Brush("#132B45"),
                BorderThickness=new Thickness(0),CaretBrush=Brushes.White};
        }
        public Countdown() {
            var panel=ToolUI.Frame(this,L.T("倒计时"),306,240,(h,d)=>{heading=h;dismiss=d;});
            var body=new StackPanel();
            digits.TextAlignment=TextAlignment.Center;body.Children.Add(digits);
            var input=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Center,
                Margin=new Thickness(0,12,0,18)};
            input.Children.Add(minutes);input.Children.Add(minLabel);
            input.Children.Add(seconds);input.Children.Add(secLabel);body.Children.Add(input);
            var actions=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Center};
            toggle=ToolUI.ActionButton(L.T("开始"),Toggle,true);toggle.Width=100;
            actions.Children.Add(toggle);
            resetButton=ToolUI.ActionButton(L.T("重置"),Reset);resetButton.Margin=new Thickness(12,0,0,0);resetButton.Width=86;
            actions.Children.Add(resetButton);Localize();body.Children.Add(actions);panel.Children.Add(body);
            minutes.TextChanged+=Preview;seconds.TextChanged+=Preview;
            tick.Tick+=(s,e)=>Update();
            Closed+=(s,e)=>{tick.Stop();clock.Stop();};
        }
        internal void Localize() {
            FontFamily=UI.InterfaceFont();
            heading.Text=L.T("倒计时");
            Title=L.T("轻屉 · ")+heading.Text;
            dismiss.ToolTip=L.T("关闭");
            minLabel.Text=L.T(" 分    ");secLabel.Text=L.T(" 秒");
            ((TextBlock)resetButton.Child).Text=L.T("重置");
            resetButton.ToolTip=L.T("重置");
            if(!digits.Text.Contains(":"))digits.Text=L.T("时间到");
            ShowAction();
        }
        void ShowAction() {
            string action=clock.IsRunning?L.T("暂停"):started?L.T("继续"):L.T("开始");
            ((TextBlock)toggle.Child).Text=action;
            toggle.ToolTip=action;
        }
        internal static int Parse(string min,string sec) {
            int m,s;
            if(!Int32.TryParse(min==""?"0":min,out m) || !Int32.TryParse(sec==""?"0":sec,out s)
                || m<0 || m>999 || s<0 || s>59)return 0;
            return m*60+s;
        }
        static string Format(int value) {return String.Format("{0:00}:{1:00}",value/60,value%60);}
        void Preview(object sender,TextChangedEventArgs e) {
            if(!started)digits.Text=Format(Parse(minutes.Text,seconds.Text));
        }
        void Reset() {
            clock.Reset();tick.Stop();started=false;minutes.IsEnabled=seconds.IsEnabled=true;
            digits.Text=Format(Parse(minutes.Text,seconds.Text));ShowAction();
        }
        void Toggle() {
            if(clock.IsRunning) {clock.Stop();tick.Stop();ShowAction();return;}
            if(!started) {
                duration=Parse(minutes.Text,seconds.Text);
                if(duration==0){MessageBox.Show(this,L.T("请输入有效时长，秒数为 0 到 59。"),L.T("倒计时"));return;}
                minutes.IsEnabled=seconds.IsEnabled=false;started=true;
            }
            clock.Start();ShowAction();tick.Start();Update();
        }
        void Update() {
            int remaining=duration-(int)clock.Elapsed.TotalSeconds;
            if(remaining>0){digits.Text=Format(remaining);return;}
            Reset();digits.Text=L.T("时间到");
            System.Media.SystemSounds.Exclamation.Play();
            Activate();
        }
    }
}
