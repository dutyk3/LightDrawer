using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Text;

namespace LightDrawer {
    static class WindowTools {
        [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(System.Drawing.Point p);
        [DllImport("user32.dll")] static extern IntPtr GetAncestor(IntPtr handle,int kind);
        [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr handle,out uint process);
        [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetClassName(IntPtr handle,StringBuilder result,int max);
        [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr handle,int index);
        [DllImport("user32.dll",SetLastError=true)] static extern bool SetWindowPos(IntPtr handle,IntPtr after,int x,int y,int cx,int cy,uint flags);
        [DllImport("user32.dll",SetLastError=true)] static extern uint SendInput(uint count,KeyInput[] events,int size);
        [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);
        // x64 INPUT union, padded to the size of MOUSEINPUT.
        [StructLayout(LayoutKind.Explicit,Size=40)]
        struct KeyInput {
            [FieldOffset(0)]public uint Type;
            [FieldOffset(8)]public ushort Key;
            [FieldOffset(12)]public uint Flags;
            public static KeyInput Event(ushort key,bool up) {
                return new KeyInput{Type=1,Key=key,Flags=up?2u:0u};
            }
        }
        internal static void ClipboardHistory() {
            foreach(var k in new[]{0x11,0x12,0x10,0x5B,0x5C,0x56})
                if(GetAsyncKeyState(k)<0)throw new InvalidOperationException(L.T("请松开组合键，或按 Win + V 打开。"));
            var keys=new[]{KeyInput.Event(0x5B,false),KeyInput.Event(0x56,false),
                KeyInput.Event(0x56,true),KeyInput.Event(0x5B,true)};
            if(SendInput(4,keys,Marshal.SizeOf(typeof(KeyInput)))!=4)
                throw new InvalidOperationException(L.T("系统未接受快捷键，请按 Win + V 打开。"));
        }
        static readonly Dictionary<IntPtr,uint> pinned=new Dictionary<IntPtr,uint>();
        static bool IsTop(IntPtr hwnd) {return (GetWindowLong(hwnd,-20)&8)!=0;}
        static bool SetTop(IntPtr hwnd,bool value) {
            return SetWindowPos(hwnd,new IntPtr(value?-1:-2),0,0,0,0,0x13);
        }
        internal static bool Toggle(System.Drawing.Point point) {
            var hwnd=GetAncestor(WindowFromPoint(point),2);
            uint pid;
            var name=new StringBuilder(128);
            GetClassName(hwnd,name,128);
            if(hwnd==IntPtr.Zero || GetWindowThreadProcessId(hwnd,out pid)==0 ||
                pid==System.Diagnostics.Process.GetCurrentProcess().Id ||
                Array.IndexOf(new[]{"Progman","WorkerW","Shell_TrayWnd","Shell_SecondaryTrayWnd","#32768"},name.ToString())>=0)
                throw new InvalidOperationException(L.T("请点击需要置顶的应用窗口。"));
            bool desired=!IsTop(hwnd);
            if(!SetTop(hwnd,desired))throw new Win32Exception(Marshal.GetLastWin32Error());
            if(IsTop(hwnd)!=desired)throw new InvalidOperationException(L.T("目标应用不允许改变置顶状态。"));
            if(desired)pinned[hwnd]=pid;else pinned.Remove(hwnd);
            return desired;
        }
        internal static void Release() {
            foreach(var item in pinned) {
                uint pid;
                if(GetWindowThreadProcessId(item.Key,out pid)!=0 && pid==item.Value && IsTop(item.Key))SetTop(item.Key,false);
            }
            pinned.Clear();
        }
    }
}
