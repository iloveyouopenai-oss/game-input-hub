using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;

namespace PlayInput
{
    // Use the same XBUTTON polling and SendInput approach as the original. No mouse-move hook.
    internal class MousePort
    {
        [StructLayout(LayoutKind.Sequential)] struct Point { public int X,Y; }
        [DllImport("user32.dll")] static extern bool GetCursorPos(out Point p);
        [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(Point p);
        [DllImport("user32.dll")] static extern IntPtr GetAncestor(IntPtr hwnd, uint flags);
        [DllImport("user32.dll")] static extern IntPtr GetShellWindow();

        readonly uint pid=(uint)Process.GetCurrentProcess().Id;
        readonly IntPtr shell=GetShellWindow();
        sealed class TestArea { public IntPtr Window; public int Left,Top,Right,Bottom; }
        volatile TestArea test;
        public void AllowTest(IntPtr hwnd,int l,int t,int r,int b)
        {
            test = hwnd==IntPtr.Zero ? null : new TestArea {Window=hwnd,Left=l,Top=t,Right=r,Bottom=b};
        }
        internal virtual bool Side(int button)
        {
            return (button!=2 && NativeMethods.IsKeyDown(NativeMethods.VK_XBUTTON1)) ||
                   (button!=1 && NativeMethods.IsKeyDown(NativeMethods.VK_XBUTTON2));
        }
        internal virtual bool InFront(IntPtr window)
        {
            return NativeMethods.GetForegroundWindow()==window;
        }
        internal virtual bool LeftHeld() { return NativeMethods.IsKeyDown(1); }
        internal virtual IntPtr Target()
        {
            var hwnd=NativeMethods.GetForegroundWindow();
            Point p;
            if(hwnd==IntPtr.Zero || hwnd==shell || !GetCursorPos(out p)) return IntPtr.Zero;
            var under=WindowFromPoint(p);
            if(under==IntPtr.Zero || GetAncestor(under,2)!=hwnd) return IntPtr.Zero;
            uint owner;
            if(NativeMethods.GetWindowThreadProcessId(hwnd,out owner)==0) return IntPtr.Zero;
            if(owner==pid)
            {
                var a=test;
                if(a==null || hwnd!=a.Window || p.X<a.Left || p.X>=a.Right ||
                   p.Y<a.Top || p.Y>=a.Bottom) return IntPtr.Zero;
            }
            return hwnd;
        }
        internal virtual bool Send(bool down)
        {
            return NativeMethods.SendLeftMouseEvent(down?NativeMethods.MOUSEEVENTF_LEFTDOWN:NativeMethods.MOUSEEVENTF_LEFTUP);
        }
    }

    // Every activation starts with a fresh edge. Switching windows, pausing and changing
    // options all disarm a hold or latch until the next press.
    sealed class Clicker : IDisposable
    {
        readonly MousePort port;
        readonly Action failed;
        readonly AutoResetEvent wake = new AutoResetEvent(false);
        readonly Thread worker;
        internal sealed class Mode
        {
            public readonly int Button,Cps;
            public readonly bool Toggle;
            public Mode(int button,int cps,bool toggle)
            {
                Button=Math.Max(0,Math.Min(2,button));
                Cps=Math.Max(5,Math.Min(30,cps)); Toggle=toggle;
            }
        }
        volatile Mode mode;
        volatile bool closing;
        public volatile bool Clicking;
        public bool Active { get {return mode!=null;} }
        public Clicker(MousePort port, Action onFailure)
        {
            this.port=port;
            failed=onFailure;
            worker = new Thread(Loop) { Name="Side button", IsBackground=true };
            worker.Start();
        }
        public void Configure(Mode value)
        {
            mode=value; wake.Set();
        }
        static double Now {get {return Stopwatch.GetTimestamp()*(1000.0/Stopwatch.Frequency);}}
        void Loop()
        {
            bool down=false,boost=false,prev=false,run=false;
            Mode current=null;
            IntPtr target=IntPtr.Zero;
            double due=0,upAt=0;
            try
            {
                while (!closing)
                {
                    Mode m=mode;
                    if(m!=current)
                    {
                        current=m; run=false;
                        prev=m!=null && port.Side(m.Button);
                    }
                    if(m!=null)
                    {
                        bool held=port.Side(m.Button);
                        if (held && !prev)
                        {
                            if (m.Toggle && run) run=false;
                            else
                            {
                                target=port.Target();
                                run=target!=IntPtr.Zero;
                                due=Now;
                            }
                        }
                        prev=held;
                        if(!held && !m.Toggle) run=false;
                        if(run && !port.InFront(target)) run=false;
                    }
                    if (down && (!run || Now>=upAt))
                    {
                        if(port.Send(false)) down=false;
                        else { run=false; }
                    }
                    if (run && !down && Now>=due)
                    {
                        if (port.LeftHeld() || port.Target()!=target || mode!=m || closing) {run=false; continue;}
                        if(!boost) boost=NativeMethods.timeBeginPeriod(1)==0;
                        double now=Now;
                        double interval=1000.0/m.Cps;
                        if(port.Send(true))
                        {
                            down=true; upAt=now+Math.Max(14,Math.Min(25,interval*0.35));
                            // Accumulate deadlines, not sleep durations. Never burst to catch up.
                            due+=interval;
                            if (due<now+interval*0.75) due=now+interval;
                        }
                        else
                        {
                            run=false;
                            if(failed!=null) failed();
                        }
                    }
                    Clicking=run;
                    if(!run && !down && boost) {NativeMethods.timeEndPeriod(1); boost=false;}
                    if (down && !run) wake.WaitOne(10);
                    else if(!run) wake.WaitOne(m==null?Timeout.Infinite:7);
                    else wake.WaitOne(Math.Max(1,Math.Min(4,(int)((down?upAt:due)-Now))));
                }
            }
            finally
            {
                if(down) port.Send(false);
                if(boost) NativeMethods.timeEndPeriod(1);
                Clicking=false;
            }
        }
        public void Dispose()
        {
            if(closing) return;
            closing=true; mode=null; wake.Set();
            if(worker.Join(800)) wake.Dispose();
        }
    }
}
