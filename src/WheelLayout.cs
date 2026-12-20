using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;

namespace LightDrawer {
    public sealed class WheelLayout {
        public const int Capacity=8;
        static readonly StringComparer Same=StringComparer.OrdinalIgnoreCase;
        public string[] Favorites {get;set;}
        public string[] ToolIds {get;set;}
        public Dictionary<string,int> Launches {get;set;}
        public int Trigger {get;set;} // 0 normal, 1 desktop only, 2 manual
        public bool Recommend {get;set;}

        public WheelLayout() {
            Favorites=new string[Capacity];
            ToolIds=WheelTools.Defaults();
            Launches=new Dictionary<string,int>(Same);
        }
        static bool Valid(string path) {
            return !String.IsNullOrWhiteSpace(path) && path.IndexOfAny(Path.GetInvalidPathChars())<0 && Path.IsPathRooted(path);
        }
        public void Normalize() {
            ToolIds=WheelTools.Resolve(ToolIds).Select(t=>t.Icon).ToArray();
            var pins=Favorites??new string[0];
            Favorites=new string[Capacity];
            for(int i=0;i<Math.Min(pins.Length,Capacity);i++)
                if(Valid(pins[i]) && !IsFavorite(pins[i]))Favorites[i]=pins[i];
            var scores=new Dictionary<string,int>(Same);
            if(Recommend && Launches!=null)
                foreach(var entry in Launches.Where(p=>Valid(p.Key) && p.Value>0))scores[entry.Key]=entry.Value;
            Launches=scores;
            if(Trigger<0 || Trigger>2)Trigger=0;
        }
        public bool IsFavorite(string path) {return path!=null && Favorites.Contains(path,Same);}
        public int EmptySlot() { return Array.IndexOf(Favorites,null); }
        public bool Pin(string path,int slot=-1) {
            if(slot<0)slot=EmptySlot();
            if(!Valid(path) || slot<0 || slot>=Capacity)return false;
            int old=Array.FindIndex(Favorites,s=>Same.Equals(s,path));
            if(old>=0)Favorites[old]=Favorites[slot];
            Favorites[slot]=path;
            return true;
        }
        public void Unpin(string path) {
            for(int i=0;i<Capacity;i++)if(Same.Equals(Favorites[i],path))Favorites[i]=null;
            Launches.Remove(path);
        }
        public void SetRecommend(bool enabled) {
            Recommend=enabled;
            if(!enabled)Launches.Clear();
        }
        public void Record(string path) {
            if(!Recommend)return;
            int count;
            Launches.TryGetValue(path,out count);
            Launches[path]=Math.Min(count,1000000)+1;
        }
        public string[] Entries(IEnumerable<Group> groups) {
            var result=(string[])Favorites.Clone();
            if(!Recommend)return result;
            // Keep the pin order stable. Only draw suggestions from current drawers.
            var candidates=groups.SelectMany(g=>g.Items).Distinct(Same).Where(p=>!IsFavorite(p) && Launches.ContainsKey(p))
                .OrderByDescending(p=>Launches[p]);
            foreach(var path in candidates) {
                int next=Array.IndexOf(result,null);
                if(next<0)break;
                result[next]=path;
            }
            return result;
        }
        // Insert a separate tool sector between slots 4 and 5. The original
        // eight compass directions and number keys still hit the same pins.
        internal const int Tools=Capacity, FirstTool=Tools+1;
        internal static double ToolStep(int count) {return Math.Min(22,198.0/count);}
        static readonly double[] edges={-21,21,63,103,140,175,214,253,295,339};
        static int Sector(int slot) { return slot==Tools?4:slot<4?slot:slot+1; }
        internal static double Start(int slot) {return edges[Sector(slot)];}
        internal static double End(int slot) {return edges[Sector(slot)+1];}
        internal static double Angle(int slot) {return (Start(slot)+End(slot))/2;}
        internal static double ToolAngle(int index,int count) {
            return (count==1?Angle(Tools):180)+(index-(count-1)/2.0)*ToolStep(count);
        }
        internal static int Hit(double dx,double dy,int count=0) {
            double r2=dx*dx+dy*dy;
            if(r2<70*70 || r2>302*302)return -1;
            double angle=Math.Atan2(dx,-dy)*180/Math.PI;
            if(angle<edges[0])angle+=360;
            if(r2>206*206) {
                if(count==0)return -1;
                int index=(int)Math.Floor((angle-ToolAngle(0,count))/ToolStep(count)+.5);
                return index>=0 && index<count?FirstTool+index:-1;
            }
            for(int i=0;i<=Tools;i++)if(angle>=Start(i) && angle<End(i))return i;
            return -1;
        }
        internal static double Limit(double value,double min,double max) {
            return Math.Max(min,Math.Min(max,value));
        }
    }
}
