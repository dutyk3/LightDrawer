using System;
using System.Runtime.InteropServices;
using PixelPoint=System.Drawing.Point;

namespace LightDrawer {
    // Claim only a middle click used by the wheel. Pair the up event with the
    // original down even when the foreground window changes during the gesture.
    sealed class WheelButton : IDisposable {
        const int MouseLowLevel=14, MiddleDown=0x207, MiddleUp=0x208;
        readonly Func<bool> enabled;
        readonly Action<PixelPoint,bool> post;
        readonly Hook callback;
        IntPtr hook;
        bool claimed;

        delegate IntPtr Hook(int code,IntPtr message,IntPtr data);
        [DllImport("user32.dll",SetLastError=true)]
        static extern IntPtr SetWindowsHookEx(int kind,Hook callback,IntPtr module,uint thread);
        [DllImport("user32.dll")] static extern bool UnhookWindowsHookEx(IntPtr hook);
        [DllImport("user32.dll")] static extern IntPtr CallNextHookEx(IntPtr hook,int code,IntPtr message,IntPtr data);
        [DllImport("kernel32.dll",CharSet=CharSet.Unicode)] static extern IntPtr GetModuleHandle(string name);

        public WheelButton(Func<bool> canOpen,Action<PixelPoint,bool> enqueue) {
            enabled=canOpen;
            post=enqueue;
            callback=OnMouse;
        }
        public bool Start() {
            if(hook==IntPtr.Zero)hook=SetWindowsHookEx(MouseLowLevel,callback,GetModuleHandle(null),0);
            return hook!=IntPtr.Zero;
        }
        public void Dispose() {
            if(hook!=IntPtr.Zero)UnhookWindowsHookEx(hook);
            hook=IntPtr.Zero;
            claimed=false;
        }
        IntPtr OnMouse(int code,IntPtr message,IntPtr data) {
            if(code==0 && (message==(IntPtr)MiddleDown || message==(IntPtr)MiddleUp)) {
                try {
                    var point=new PixelPoint(Marshal.ReadInt32(data),Marshal.ReadInt32(data,4));
                    if(Handle(message==(IntPtr)MiddleDown,point))return (IntPtr)1;
                } catch(Exception ex) {
                    claimed=false;
                    System.Diagnostics.Debug.WriteLine(ex);
                }
            }
            return CallNextHookEx(hook,code,message,data);
        }
        internal bool Handle(bool down,PixelPoint point) {
            if(down) {
                if(claimed)return true;
                if(!enabled())return false;
            } else if(!claimed)return false;
            claimed=down;
            post(point,down);
            return true;
        }
    }
}
