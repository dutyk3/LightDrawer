using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using System.Collections.Generic;

namespace LightDrawer {
    static class Checks {
        static void Check(bool ok,string what) {if(!ok)throw new Exception(what);}
        static IEnumerable<DependencyObject> Descend(DependencyObject root) {
            for(int i=0;i<VisualTreeHelper.GetChildrenCount(root);i++) {
                var node=VisualTreeHelper.GetChild(root,i);
                yield return node;
                foreach(var child in Descend(node)) yield return child;
            }
        }
        static void Click(Border button) {
            button.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice,Environment.TickCount,MouseButton.Left)
                               {RoutedEvent=UIElement.MouseLeftButtonUpEvent});
        }
        static void CheckEditor(Layout layout) {
            var editor=new GroupDialog(layout,null){Opacity=0,ShowActivated=false};
            Exception failure=null;
            editor.ContentRendered+=(s,e)=>{
                try {
                    var nodes=Descend(editor).ToArray();
                    var name=nodes.OfType<TextBox>().Single();
                    var save=nodes.OfType<Border>().Single(x=>x.Child is TextBlock && ((TextBlock)x.Child).Text=="创建分类");
                    name.Text=layout.Groups[0].Name;
                    Click(save);
                    Check(editor.Result==null,"Duplicate refused");
                    name.Text="  图片与灵感  ";
                    Click(nodes.OfType<Border>().Single(x=>Equals(x.ToolTip,"相册")));
                    Click(Descend(editor).OfType<Border>().Single(x=>Equals(x.ToolTip,"#FFAB72")));
                    Click(save);
                } catch(Exception ex) {failure=ex;}
                finally {if(editor.IsVisible)editor.Close();}
            };
            bool? accepted=editor.ShowDialog();
            if(failure!=null)throw failure;
            Check(accepted==true && editor.Result.Name=="图片与灵感" && editor.Result.Glyph=="image" &&
                  editor.Result.Color=="#FFAB72","Custom group controls");
            Console.WriteLine("PASS custom category dialog, name validation, glyph and color selection");
        }
        static void Render(Window w,string name,double width,double height) {
            var root=(FrameworkElement)w.Content;
            root.Measure(new Size(width,height));
            root.Arrange(new Rect(0,0,width,height));
            root.UpdateLayout();
            var frame=new RenderTargetBitmap((int)width,(int)height,96,96,PixelFormats.Pbgra32);
            frame.Render(root);
            var encoder=new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(frame));
            using(var output=File.Create("build/"+name+".png"))encoder.Save(output);
        }
        [STAThread]
        public static int Main() {
            try {Run();return 0;}
            catch(Exception ex){Console.Error.WriteLine(ex);return 1;}
        }
        static void Run() {
            var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
            var temp=Directory.CreateDirectory(Path.Combine(Environment.CurrentDirectory,"build",Guid.NewGuid().ToString("N")));
            string test=Path.Combine(temp.FullName,"布局.json");
            string original=Path.Combine(temp.FullName,"测试 & 报告.txt");
            File.WriteAllText(original,"unchanged");
            try {
                var store=new Store(test);
                var model=store.Load();
                CheckSidebar(model,store,temp.FullName);
                CheckShortcut(temp.FullName);
                Check(model.UseClearPanel() && UI.ClearBackground().Opacity==1.0,"Solid background by default");
                CheckDesktop(temp.FullName,original,store);
                Check(model.Groups.Count==4,"Defaults");
                var a=new Group("我的应用","heart","#FF94B6");
                var b=new Group("设计工具","image","#FFD36A");
                model.Groups.Add(a);model.Groups.Add(b);
                Check(!model.Available(" 我的应用 ",null) && model.Available("我的应用",a) && !model.Available("  ",a),"Names");
                Check(a.Add(new[]{original,original.ToUpperInvariant(),temp.FullName})==2,"Deduplication");
                model.Transfer(a,b,original);
                Check(a.Items.Count==1 && b.Items.Single()==original,"Reference transfer");
                model.Move(b,-1);
                b.Name="美术 & 设计";
                b.Glyph="star";
                model.LeftEdge=true;model.ClickOnly=true;
                store.Save(model);store.Save(model);store.Save(model);
                var saved=store.Load();
                Check(saved.Groups[4].Name==b.Name && saved.Groups[4].Glyph==b.Glyph &&
                      saved.Groups[4].Color==b.Color && saved.Groups[4].Items.Single()==original &&
                      saved.LeftEdge && saved.ClickOnly,"Persistence");
                model.Remove(b);model.Remove(a);
                Check(File.ReadAllText(original)=="unchanged","Original retained");
                var single=new Layout();
                single.Groups.Add(new Group("临时分类","box","#56E5FF"));
                single.Remove(single.Groups[0]);
                Check(single.Groups.Count==1 && single.Groups[0].Items.Count==0,"Last group");
                Console.WriteLine("PASS categories, ordering, persistence, deduplication, move, delete and original preservation");
                model.LeftEdge=false;
                var group=model.Groups[1];
                group.Items.Clear();
                var system=Environment.GetFolderPath(Environment.SpecialFolder.System);
                group.Add(new[]{Path.Combine(system,"cmd.exe"),Path.Combine(system,"notepad.exe"),Path.Combine(system,"calc.exe"),
                    Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),"explorer.exe"),
                    Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                    Path.Combine(Environment.CurrentDirectory,"build","LightDrawer.exe")});
                CheckWheel(store,group);
                CheckCommonDesktop(temp.FullName,store);
                var w=new Drawer(model,store,true);
                var sample=Environment.GetEnvironmentVariable("LIGHTDRAWER_PREVIEW_URL");
                if(!String.IsNullOrEmpty(sample)) {
                    bool isGame;
                    var source=ShortcutIcon.Read(sample,out isGame);
                    Check(source!=null && source.IsFrozen && isGame,"Local Steam artwork");
                    var worker=System.Threading.Tasks.Task.Run(()=>Native.Icon(sample)).Result;
                    Check(worker!=null && worker.IsFrozen && worker is BitmapSource,"Worker icon decoding");
                    model.Groups[0].Items.Add(sample);
                    w.Reveal(model.Groups[0]);
                    Render(w,"shortcut-preview",w.Width,w.Height);
                    model.Groups[0].Items.Clear();
                    Console.WriteLine("PASS Steam shortcut image resolution: "+source.PixelWidth+" x "+source.PixelHeight);
                }
                w.Reveal(group);
                Render(w,"panel",w.Width,w.Height);
                var liveTimer=new Countdown();
                ((MenuItem)w.LanguageMenu().Items[1]).RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
                Check(liveTimer.Title=="LightDrawer · Timer","Running tool language");
                Render(liveTimer,"timer-en",liveTimer.Width,liveTimer.Height);
                Check(store.Load().Language=="en" && group.Name=="开发工具" && group.DisplayName()=="Development","English preference and built-in label");
                Check(b.DisplayName()=="美术 & 设计" && WheelTools.Items[0].Name=="Color picker","Custom names and localized tools");
                Render(w,"panel-en",w.Width,w.Height);
                var tools=new ToolChooser(model.Wheel.ToolIds);
                Render(tools,"tool-chooser-en",tools.Width,tools.Height);tools.Close();
                var englishWheel=new WheelWindow(new Layout(),false,p=>{},i=>{},(i,p)=>{},(p,el)=>{});
                englishWheel.Select(WheelLayout.Tools);
                Render(englishWheel,"wheel-en",englishWheel.Width,englishWheel.Height);
                englishWheel.Close();
                using(var languages=w.TrayLanguages())languages.DropDownItems[0].PerformClick();
                Check(liveTimer.Title=="轻屉 · 倒计时","Tray Chinese");
                liveTimer.Close();
                Check(store.Load().Language=="zh-CN" && WheelTools.Items[0].Name=="取色器","Switch back to Chinese");
                Console.WriteLine("PASS live language switching, persistence, built-in and custom names");
                w.Collapse();
                Render(w,"tabs",w.Width,w.Height);
                w.Add(model.Groups[0],new[]{original,original});
                Check(store.Load().Groups[0].Items.Count==1,"Drop and save");
                var editor=new GroupDialog(model,b);
                Render(editor,"category",388,430);
                var create=new GroupDialog(model,null);
                Render(create,"new-group",388,430);
                w.Close();
                CheckEditor(model);
                Console.WriteLine("PASS WPF drawer, category editor, icon rendering and drop state");
            } finally {
                foreach(string path in new[]{test,test+".tmp",test+".bak",original})if(File.Exists(path))File.Delete(path);
                temp.Delete();
                app.Shutdown();
            }
        }
        static void CheckShortcut(string root) {
            string path=Path.Combine(root,"我的 游戏.url");
            string icon=Path.Combine(root,"本地图标.ico");
            try {
                File.Copy(Path.GetFullPath("build/LightDrawer.ico"),icon);
                File.WriteAllText(path,"[InternetShortcut]\r\nIconIndex=0\r\nURL=steam://rungameid/1\r\nIconFile=\""+icon+"\"\r\n");
                File.SetAttributes(path,FileAttributes.Hidden|FileAttributes.System);
                var image=System.Threading.Tasks.Task.Run(()=>Native.Icon(path)).Result;
                Check(image is BitmapSource && image.IsFrozen,"Hidden .url custom icon");
                File.Delete(icon);
                Check(Native.Icon(path) is DrawingImage,"Missing game icon fallback");
                File.SetAttributes(path,FileAttributes.Normal);
                File.WriteAllText(path,"[InternetShortcut]\nURL=steam://rungameid/1\nIconFile=\\\\example.invalid\\x.ico");
                Check(Native.Icon(path) is DrawingImage,"Ignore remote icon");
                Console.WriteLine("PASS local game icon, hidden file, unavailable and remote fallback");
            } finally {File.Delete(icon);File.Delete(path);}
        }
        static void CheckSidebar(Layout model,Store store,string temp) {
            Check(model.AutoHide,"Auto-hide default");
            foreach(bool left in new[]{false,true}) {
                model.LeftEdge=left;
                var drawer=new Drawer(model,store,true);
                double x=left?1:drawer.Width-1;
                Check(drawer.RailHidden,"Starts hidden");
                drawer.TrackEdge(new Point(x,0));
                Check(drawer.RailHidden,"Outside rail span");
                drawer.TrackEdge(new Point(x,drawer.Height/2));
                Check(!drawer.RailHidden,"Reveal at docked edge");
                for(int i=0;i<6;i++)drawer.TrackEdge(new Point(-30,-30));
                Check(drawer.RailHidden,"Hide on leave");
                drawer.Reveal(model.Groups[0]);
                for(int i=0;i<8;i++)drawer.TrackEdge(new Point(-30,-30));
                Check(!drawer.RailHidden,"Keep visible with open group");
                drawer.Close();
            }
            model.LeftEdge=false;
            model.AutoHide=false;
            store.Save(model);
            Check(!store.Load().AutoHide,"Auto-hide preference persisted");
            model.AutoHide=true;
            var path=Path.Combine(temp,"轻屉.lnk");
            var exe=System.Reflection.Assembly.GetExecutingAssembly().Location;
            StartupLink.Update(path,exe,true);
            Check(StartupLink.Exists(path,exe),"Startup link target");
            bool refused=false;
            try {StartupLink.Update(path,Path.Combine(temp,"other.exe"),false);}
            catch(IOException){refused=true;}
            Check(refused && File.Exists(path),"Unrelated startup shortcut preserved");
            StartupLink.Update(path,exe,false);
            Check(!File.Exists(path),"Disable startup");
            Console.WriteLine("PASS both sidebar edges, auto-hide, persistence, startup shortcut on/off");
        }
        static void CheckToolbox(Layout data,Store store) {
            var dialog=new ToolChooser(data.Wheel.ToolIds);
            Render(dialog,"tool-chooser",dialog.Width,dialog.Height);
            Click(Descend((FrameworkElement)dialog.Content).OfType<Border>().Single(b=>Equals(b.ToolTip,"取色器")));
            Click(Descend((FrameworkElement)dialog.Content).OfType<Border>().First(b=>Equals(b.ToolTip,"上移") && b.IsEnabled));
            Check(dialog.Selection[0]=="sliders" && !dialog.Selection.Contains("picker"),"Toggle and reorder");
            dialog.Close();
            var ids=data.Wheel.ToolIds;
            data.Wheel.ToolIds=new[]{"timer","ocr","timer","sticker","unknown"};
            store.Save(data);
            Check(store.Load().Wheel.ToolIds.SequenceEqual(new[]{"timer","sticker"}),"Save order, remove invalid and duplicate");
            for(int n=1;n<=ids.Length;n++) {
                data.Wheel.ToolIds=ids.Reverse().Take(n).ToArray();
                int actual=-1;
                var wheel=new WheelWindow(data,false,p=>{},i=>{},(i,p)=>{},(p,b)=>{},i=>actual=i);
                wheel.Choose(WheelLayout.Tools);
                for(int j=0;j<n;j++) {
                    double a=WheelLayout.ToolAngle(j,n)*Math.PI/180;
                    Check(WheelLayout.Hit(255*Math.Sin(a),-255*Math.Cos(a),n)==WheelLayout.FirstTool+j,"Custom count "+n);
                }
                wheel.Choose(WheelLayout.FirstTool+n-1);
                Check(actual==ids.Length-n,"Mapping to catalog");
            }
            data.Wheel.ToolIds=ids;store.Save(data);
            Check(Countdown.Parse("2","17")==137 && Countdown.Parse("0","60")==0 && Countdown.Parse("-2","1")==0,"Timer validation");
            var timer=new Countdown();
            Render(timer,"countdown",timer.Width,timer.Height);
            var controls=Descend((FrameworkElement)timer.Content).OfType<Border>().ToArray();
            var play=controls.Single(b=>Equals(b.ToolTip,"开始"));
            Click(play);Check(((TextBlock)play.Child).Text=="暂停","Countdown starts");
            Click(play);Check(((TextBlock)play.Child).Text=="继续","Countdown pauses");
            Click(play);Click(controls.Single(b=>Equals(b.ToolTip,"重置")));
            Check(((TextBlock)play.Child).Text=="开始","Countdown resets");
            timer.Close();
            var sample=new Border{Background=Brushes.White,Padding=new Thickness(25),
                Child=UI.Text("贴图  TEST  12345",44,"#000000",true)};
            sample.Measure(new Size(640,132));sample.Arrange(new Rect(0,0,640,132));
            var bitmap=new RenderTargetBitmap(640,132,96,96,PixelFormats.Pbgra32);
            bitmap.Render(sample);bitmap.Freeze();
            var region=ScreenSelection.Region(new System.Drawing.Point(514,122),new System.Drawing.Point(5,3));
            Check(region.Width==510 && region.Height==120 && ScreenSelection.ReadHex(bitmap,1,1)=="#FFFFFF","Crop and pixel");
            var crop=ScreenSelection.Extract(bitmap,region);
            Check(crop.PixelWidth==510 && crop.PixelHeight==120 && crop.IsFrozen,"Detached sticker pixels");
            var sticker=new Sticker(crop);sticker.Close();
            Console.WriteLine("PASS tools ordering, settings, 1-10 slots, timer, color and crop");
        }
        static void CheckWheel(Store store,Group apps) {
            var inputs=new List<bool>();
            bool enabled=true;
            var point=new System.Drawing.Point(503,227);
            using(var button=new WheelButton(()=>enabled,(p,down)=>{Check(p==point,"Middle press position");inputs.Add(down);})) {
                Check(button.Handle(true,point) && inputs.SequenceEqual(new[]{true}),"Immediate down, no hold");
                Check(button.Handle(true,point) && inputs.Count==1,"No repeat while held");
                enabled=false;
                Check(button.Handle(false,point) && inputs.SequenceEqual(new[]{true,false}),"Paired release after focus changes");
                Check(!button.Handle(true,point),"Inactive mode passes through");
                enabled=true;
                Check(!button.Handle(false,point),"Unclaimed release passes through");
                button.Handle(true,point);button.Handle(false,point);
                Check(inputs.SequenceEqual(new[]{true,false,true,false}),"Back-to-back middle click");
            }
            Console.WriteLine("PASS immediate middle down, quick click, no repeat and pass-through");
            var data=new Layout();
            data.Groups.Add(apps);
            var wheel=data.Wheel;
            string a=apps.Items[0],b=apps.Items[1],c=apps.Items[2];
            wheel.Record(a);
            Check(!wheel.Recommend && wheel.Launches.Count==0 && wheel.Entries(data.Groups).All(p=>p==null),"No automatic recording");
            Check(wheel.Pin(a,2) && wheel.Pin(b,6),"Pin specific slots");
            Check(wheel.Pin(b,2) && wheel.Favorites[6]==a,"Swap two slots");
            wheel.SetRecommend(true);
            wheel.Record(c);wheel.Record(c);wheel.Record(a);wheel.Record(apps.Items[3]);
            var entries=wheel.Entries(data.Groups);
            Check(entries[2]==b && entries[6]==a && entries[0]==c && entries[1]==apps.Items[3] &&
                entries[3]==null && entries.Count(p=>p==a)==1,"Recommend only unpinned items in free positions");
            wheel.Pin(apps.Items[4],4);
            wheel.Pin(apps.Items[5],7);
            store.Save(data);
            var saved=store.Load();
            Check(saved.Wheel.Favorites[6]==a && saved.Wheel.Launches[c]==2,"Wheel reload");
            Action<string,Border> icon=(path,target)=>target.Child=new Image{Source=Native.Icon(path)};
            var win=new WheelWindow(data,false,p=>{},n=>{},(n,s)=>{},icon);
            win.Place(new System.Drawing.Point(1919,1079),new System.Drawing.Rectangle(0,0,1920,1080),.8,.8);
            Check(win.Left>=0 && win.Left+win.Width<=1536 && win.Top+win.Height<=864,"Stay on screen");
            win.Select(2);
            Render(win,"wheel",win.Width,win.Height);
            win.Select(WheelLayout.Tools);
            win.Select(4);
            Check(win.Expanded,"Diagonal path stays open");
            win.Select(WheelLayout.FirstTool+2);
            Render(win,"wheel-tools",win.Width,win.Height);
            win.Select(-1);
            Check(!win.Expanded,"Center dismisses tools");
            win.Close();
            int tool=-1,calls=0;
            var fan=new WheelWindow(data,true,p=>Check(false,"Unexpected launch"),n=>{},(n,s)=>{},icon,n=>{tool=n;calls++;});
            fan.TrackSelection(WheelLayout.Tools,true,true);
            Check(fan.Expanded && calls==0,"Hover only expands");
            fan.TrackSelection(WheelLayout.FirstTool+2,false,true);
            Check(tool==2 && calls==1,"Release launches tool exactly once");
            var tap=new WheelWindow(data,true,p=>Check(false,"Unexpected launch"),n=>{},(n,s)=>{},icon,n=>{tool=n;calls++;});
            tap.TrackSelection(WheelLayout.Tools,false,true);
            Check(tap.Expanded && !tap.Holding && calls==1,"Release on parent waits for click");
            tap.Choose(WheelLayout.FirstTool+1);
            Check(tool==1 && calls==2,"Click launches sticker action");
            for(int j=0;j<WheelTools.Items.Length;j++) {
                double angle=WheelLayout.ToolAngle(j,WheelTools.Items.Length)*Math.PI/180;
                double x=256*Math.Sin(angle),y=-256*Math.Cos(angle);
                Check(WheelLayout.Hit(x,y)<0 && WheelLayout.Hit(x,y,WheelTools.Items.Length)==WheelLayout.FirstTool+j,"Outer hit "+j);
                tap=new WheelWindow(data,false,p=>Check(false,"Unexpected launch"),n=>{},(n,s)=>{},(p,el)=>{},n=>tool=n);
                tap.Choose(WheelLayout.Tools);
                int hit=-1;
                for(int k=0;k<=50;k++) {
                    double t=k/50.0;
                    hit=WheelLayout.Hit(54+(x-54)*t,130+(y-130)*t,tap.Expanded?WheelTools.Items.Length:0);
                    tap.Select(hit);
                    Check(tap.Expanded,"Fan stays open along route "+j);
                }
                tool=-1;
                tap.Choose(hit);
                Check(tool==j,"Click route "+j);
            }
            Check(WheelLayout.Hit(54,130)==WheelLayout.Tools,"Tool sector");
            CheckToolbox(data,store);
            Console.WriteLine("PASS tool arc hover, diagonal crossing, return, click, drag and release");
            string chosen=null;
            var drag=new WheelWindow(data,true,p=>chosen=p,n=>{},(n,s)=>{},(p,el)=>{});
            drag.TrackSelection(2,true,true);
            Check(chosen==null,"No launch while hovering");
            drag.TrackSelection(2,false,true);
            Check(chosen==b,"Launch selected on release");
            chosen=null;
            var cancel=new WheelWindow(data,true,p=>chosen=p,n=>{},(n,s)=>{},(p,el)=>{});
            cancel.TrackSelection(2,true,true);
            cancel.TrackSelection(-1,false,true);
            Check(chosen==null,"Return to center cancels");
            var manual=new WheelWindow(data,true,p=>chosen=p,n=>{},(n,s)=>{},(p,el)=>{});
            manual.TrackSelection(-1,false,false);
            Check(!manual.Holding && chosen==null,"Stationary release awaits click");
            manual.Close();
            for(int i=0;i<8;i++) {
                double t=i*Math.PI/4;
                Check(WheelLayout.Hit(140*Math.Sin(t),-140*Math.Cos(t))==i,"Direction "+i);
            }
            Check(WheelLayout.Hit(0,0)<0 && WheelLayout.Hit(222,0)<0,"Cancel zones");
            data.Remove(apps);
            Check(wheel.Entries(data.Groups)[6]==a && wheel.Entries(data.Groups)[0]==null,"Collection deletion preserves pins");
            wheel.SetRecommend(false);
            wheel.Record(c);
            Check(wheel.Launches.Count==0,"Disable clears launch counts");
            wheel.Unpin(b);
            Check(wheel.Favorites[2]==null && wheel.Favorites[6]==a,"Unpin without reordering");
            var blank=new WheelWindow(new Layout(),false,p=>{},n=>{},(n,s)=>{},icon);
            Render(blank,"wheel-empty",blank.Width,blank.Height);
            blank.Close();
            Console.WriteLine("PASS wheel 8 directions, manual defaults, pin, swap, empty spaces, ranking, persistence, clear counts");
        }
        static void CheckCommonDesktop(string root,Store store) {
            var common=Directory.CreateDirectory(Path.Combine(root,"Public")).FullName;
            string link=Path.Combine(common,"Shared.lnk");
            File.WriteAllText(link,"test-only");
            var data=new Layout();
            var source=new Group("测试","game","#56E5FF");
            var other=new Group("其他","work","#56E5FF");
            data.Groups.Add(source);data.Groups.Add(other);
            var drawer=new Drawer(data,store,true,root,common);
            try {
                Check(DesktopItems.PublicShortcut(common,link) && !DesktopItems.PublicShortcut(common,Path.Combine(common,"test.txt")) &&
                      !DesktopItems.PublicShortcut(common,Path.Combine(common,"nested","test.lnk")),"Common desktop scope");
                source.Add(new[]{link});
                other.Add(new[]{link});
                data.Wheel.Pin(link,2);
                drawer.Add(source,new[]{link});
                Check((File.GetAttributes(link)&FileAttributes.Hidden)!=0,"Collect shared shortcut");
                Check(drawer.ReleaseGroup(source) && (File.GetAttributes(link)&FileAttributes.Hidden)!=0,"Duplicate stays hidden");
                data.Remove(source);
                Check(drawer.ReleaseGroup(other) && (File.GetAttributes(link)&FileAttributes.Hidden)==0 && data.Wheel.IsFavorite(link),
                    "Last reference restored even with wheel favorite");
                Check(File.ReadAllText(link)=="test-only","Original remains untouched");
                Console.WriteLine("PASS simulated public desktop link, shared group delete, last group restore, wheel independent");
            } finally {drawer.Close(); File.Delete(link);Directory.Delete(common);}
        }
        static void CheckDesktop(string root,string file,Store store) {
            var original=File.GetAttributes(file);
            var m=new Layout();
            var g=new Group("文件","folder","#FFD36A");
            m.Groups.Add(g);
            var desktop=new DesktopItems(m,store,root);
            var w=new Drawer(m,store,true,root);
            string folder=Path.Combine(root,"模拟桌面文件夹");
            Directory.CreateDirectory(folder);
            string outside=Path.Combine(folder,"内部.txt");
            File.WriteAllText(outside,"inner");
            try {
                g.Add(new[]{file});
                w.Add(g,new[]{file,folder,outside});
                Check(m.Collected.Count==2 && desktop.Has(file) && desktop.Has(folder),"Collect existing and folder");
                Check((File.GetAttributes(file)&FileAttributes.Hidden)!=0 &&
                      (File.GetAttributes(folder)&FileAttributes.Hidden)!=0 &&
                      (File.GetAttributes(outside)&FileAttributes.Hidden)==0,"Desktop only");
                var saved=store.Load();
                var recover=new DesktopItems(saved,store,root);
                Check(recover.Sync(true).Count==0 && File.GetAttributes(file)==original,"Restore after restart");
                Check(recover.Sync(false).Count==0 && (File.GetAttributes(file)&FileAttributes.Hidden)!=0,"Collect on restart");
                w.ReturnItem(g,file);
                Check(File.GetAttributes(file)==original && File.ReadAllText(file)=="unchanged" &&
                    !g.Items.Contains(file) && !desktop.Has(file),"Drag out restores original");
                Check(w.ReleaseGroup(g) && (File.GetAttributes(folder)&FileAttributes.Hidden)==0,"Delete group");
                File.SetAttributes(file,original|FileAttributes.ReadOnly);
                w.Add(g,new[]{file});
                w.ReturnItem(g,file);
                Check(File.GetAttributes(file)==(original|FileAttributes.ReadOnly),"Retain original attributes");
                File.SetAttributes(file,original);
                string slot=Path.Combine(root,"other.txt");
                w.Add(g,new[]{file});
                File.Move(file,slot);
                try {
                    File.WriteAllText(file,"replacement");
                    File.SetAttributes(file,FileAttributes.Hidden);
                    w.ReturnItem(g,file);
                    Check((File.GetAttributes(file)&FileAttributes.Hidden)!=0,"Same name replacement untouched");
                    Check(File.GetAttributes(slot)==original,"Renamed original restored");
                } finally {
                    File.Delete(file);File.Move(slot,file);
                }
                Console.WriteLine("PASS desktop hide, drag back, other directories, attributes, exit, restart, same-name replacement");
            } finally {
                w.Close();
                File.SetAttributes(file,original);
                File.Delete(outside);
                Directory.Delete(folder);
            }
        }
    }
}
