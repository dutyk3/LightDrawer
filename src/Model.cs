using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Web.Script.Serialization;

namespace LightDrawer {
    public sealed class Group {
        public string Name {get;set;}
        public string Glyph {get;set;}
        public string Color {get;set;}
        public List<string> Items {get;set;}
        public string DisplayName() {
            // Only the original built-in labels have localized display names.
            if((Name=="游戏娱乐" && Glyph=="game") || (Name=="开发工具" && Glyph=="code") ||
                (Name=="常用文件" && Glyph=="folder") || (Name=="社交沟通" && Glyph=="chat") ||
                (Name=="我的抽屉" && Glyph=="folder"))return L.T(Name);
            return Name;
        }
        public Group() { Items=new List<string>(); }
        public Group(string name,string glyph,string color) : this() {
            Name=name; Glyph=glyph; Color=color;
        }
        public int Add(IEnumerable<string> paths) {
            int old=Items.Count;
            var known=new HashSet<string>(Items,StringComparer.OrdinalIgnoreCase);
            foreach(var p in paths) {
                if(String.IsNullOrWhiteSpace(p) || !Path.IsPathRooted(p)) continue;
                if(known.Add(p)) Items.Add(p);
            }
            return Items.Count-old;
        }
        public static string Label(string path) {
            string name=Path.GetFileName(path.TrimEnd('\\'));
            if(String.IsNullOrEmpty(name)) return path;
            var ext=Path.GetExtension(name).ToLowerInvariant();
            return ext==".lnk" || ext==".url" || ext==".exe" ? Path.GetFileNameWithoutExtension(name) : name;
        }
    }

    public sealed class Layout {
        public List<Group> Groups {get;set;}
        public List<Collected> Collected {get;set;}
        public WheelLayout Wheel {get;set;}
        public int Opacity {get;set;}
        public bool? ClearPanel {get;set;}
        public bool UseClearPanel() {return ClearPanel??(Opacity==86);}
        public bool LeftEdge {get;set;}
        public bool ClickOnly {get;set;}
        public string Language {get;set;}
        public bool AutoHide {get;set;}
        public bool DesktopOnly {get;set;}
        public double Vertical {get;set;}
        public Layout() {
            Groups=new List<Group>();
            Collected=new List<Collected>();
            Wheel=new WheelLayout();
            Opacity=86;
            Language="zh-CN";
            AutoHide=true;
            Vertical=0.5;
        }

        public static Layout Initial() {
            var model=new Layout();
            var games=new Group("游戏娱乐","game","#C6A4FF");
            var dev=new Group("开发工具","code","#56E5FF");
            var files=new Group("常用文件","folder","#FFD36A");
            var chat=new Group("社交沟通","chat","#61E9BD");
            model.Groups.AddRange(new[]{games,dev,files,chat});
            // Use installed shortcuts only. No recursive scan or copying of desktop contents.
            string[] roots={
                Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
                Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory),
                Environment.GetFolderPath(Environment.SpecialFolder.Programs),
                Environment.GetFolderPath(Environment.SpecialFolder.CommonPrograms)
            };
            foreach(string[] options in new[]{
                new[]{@"Visual Studio Code\Visual Studio Code.lnk","Visual Studio Code.lnk","VS Code.lnk"},
                new[]{"Godot.lnk",@"Godot\Godot.lnk"},
                new[]{"Unity Hub.lnk",@"Unity Hub\Unity Hub.lnk"},
                new[]{@"Git\Git Bash.lnk","Git Bash.lnk"}
            }) {
                var match=options.SelectMany(name=>roots.Where(r=>r.Length>0).Select(r=>Path.Combine(r,name))).FirstOrDefault(File.Exists);
                if(match!=null) dev.Add(new[]{match});
            }
            var system=Environment.GetFolderPath(Environment.SpecialFolder.System);
            dev.Add(new[]{Path.Combine(system,"cmd.exe"),Path.Combine(system,"notepad.exe")}.Where(File.Exists));
            files.Add(new[]{Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                            Environment.GetFolderPath(Environment.SpecialFolder.MyPictures),
                            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),"Downloads")}.Where(Directory.Exists));
            return model;
        }
        public bool Available(string text, Group except) {
            return !String.IsNullOrWhiteSpace(text) && !Groups.Any(g=>g!=except && String.Equals(g.Name,text.Trim(),StringComparison.OrdinalIgnoreCase));
        }
        public void Move(Group group,int delta) {
            var i=Groups.IndexOf(group);
            if(i<0 || i+delta<0 || i+delta>=Groups.Count) return;
            Groups.RemoveAt(i);
            Groups.Insert(i+delta,group);
        }
        public void Transfer(Group from,Group to,string path) {
            if(from==to || !from.Items.Contains(path)) return;
            to.Add(new[]{path});
            from.Items.Remove(path);
        }
        public void Remove(Group group) {
            Groups.Remove(group);
            if(Groups.Count==0) Groups.Add(new Group("我的抽屉","folder","#56E5FF"));
        }
    }

    sealed class Store {
        readonly string file;
        public Store(string path) { file=path; }
        public bool Exists {get{return File.Exists(file);}}
        public Layout Load() {
            if(!Exists) return Layout.Initial();
            var layout=new JavaScriptSerializer().Deserialize<Layout>(File.ReadAllText(file,Encoding.UTF8));
            if(layout==null || layout.Groups==null || layout.Groups.Count==0 ||
               layout.Groups.Any(g=>g==null || String.IsNullOrWhiteSpace(g.Name) || g.Items==null ||
                  g.Items.Any(p=>String.IsNullOrEmpty(p) || p.IndexOfAny(Path.GetInvalidPathChars())>=0)))
                throw new InvalidDataException(L.T("分类数据不完整，已保留原配置。"));
            layout.Opacity=Math.Min(100,Math.Max(55,layout.Opacity));
            if(layout.Collected==null)layout.Collected=new List<Collected>();
            if(layout.Wheel==null)layout.Wheel=new WheelLayout();
            layout.Wheel.Normalize();
            layout.Vertical=Math.Min(1,Math.Max(0,layout.Vertical));
            return layout;
        }
        public void Save(Layout model) {
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            string temp=file+".tmp";
            File.WriteAllText(temp,new JavaScriptSerializer().Serialize(model),new UTF8Encoding(false));
            if(Exists) File.Replace(temp,file,file+".bak",true);
            else File.Move(temp,file);
        }
    }
}
