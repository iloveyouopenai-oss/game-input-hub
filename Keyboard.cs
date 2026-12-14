using System;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Threading;

namespace PlayInput
{
    static partial class NativeMethods
    {
        [StructLayout(LayoutKind.Sequential)]
        internal struct Sticky { public uint size, flags; }

        [DllImport("user32.dll", EntryPoint="SystemParametersInfoW", SetLastError=true)]
        internal static extern bool Parameters(uint action, uint size, ref Sticky data, uint flags);
        [DllImport("user32.dll", SetLastError=true)]
        internal static extern bool RegisterHotKey(IntPtr window, int id, uint modifiers, uint vk);
        [DllImport("user32.dll")]
        internal static extern bool UnregisterHotKey(IntPtr window, int id);

        internal delegate IntPtr HookProc(int n, IntPtr msg, IntPtr data);
        [DllImport("user32.dll", CharSet=CharSet.Unicode, SetLastError=true)]
        internal static extern IntPtr SetWindowsHookEx(int type, HookProc proc, IntPtr module, uint thread);
        [DllImport("user32.dll", SetLastError=true)]
        internal static extern bool UnhookWindowsHookEx(IntPtr hook);
        [DllImport("user32.dll")]
        internal static extern IntPtr CallNextHookEx(IntPtr hook, int n, IntPtr msg, IntPtr data);
        [DllImport("kernel32.dll", CharSet=CharSet.Unicode)]
        internal static extern IntPtr GetModuleHandle(string name);
    }

    // Change just the shortcut flags for this session. Never switch Sticky Keys on or off.
    sealed class StickyShortcut : IDisposable
    {
        const uint Get = 0x3A, Set = 0x3B, Hotkey = 4, Confirm = 8, Mask = Hotkey | Confirm;
        uint owned;
        public bool Active { get; private set; }

        internal static uint Read()
        {
            var data = new NativeMethods.Sticky { size=(uint)Marshal.SizeOf(typeof(NativeMethods.Sticky)) };
            if (!NativeMethods.Parameters(Get, data.size, ref data, 0)) throw new Win32Exception();
            return data.flags;
        }
        static void Write(uint flags)
        {
            var data = new NativeMethods.Sticky { size=8, flags=flags };
            // fWinIni = 0 leaves the saved Windows profile alone.
            if (!NativeMethods.Parameters(Set, data.size, ref data, 0)) throw new Win32Exception();
        }
        public void SetActive(bool value)
        {
            if (Active == value) return;
            if (value)
            {
                uint before = Read();
                if ((before & Hotkey) != 0)
                {
                    if ((before & 1) != 0)
                        throw new InvalidOperationException("粘滞键正在使用，已保留原设置。");
                    owned = before & Mask;
                    Write(before & ~Mask);
                    Active = true;
                    if ((Read() & Hotkey) != 0)
                    {
                        SetActive(false);
                        throw new InvalidOperationException("Windows 未关闭五连按 Shift 快捷键。");
                    }
                }
                Active = true;
            }
            else
            {
                if (owned != 0)
                {
                    uint current = Read();
                    if ((current & Hotkey) == 0)
                    {
                        Write((current & ~Mask) | owned);
                        if ((Read() & Hotkey) == 0) throw new InvalidOperationException("请重试恢复粘滞键快捷键。");
                    }
                    owned = 0;
                }
                Active = false;
            }
        }
        public void Dispose() { SetActive(false); }
    }

    // The keyboard callback runs on its own message pump. No text logging or key translation.
    sealed class WindowsKey : IDisposable
    {
        readonly NativeMethods.HookProc callback;
        IntPtr handle;
        Dispatcher pump;
        Thread thread;
        bool passLeft, passRight;
        public WindowsKey() { callback = Filter; }
        public bool Active { get { return handle != IntPtr.Zero; } }

        internal static bool ShouldBlock(int vk, bool up, ref bool left, ref bool right)
        {
            // If a Win key was down before enabling, its original key-up must still reach Windows.
            if (vk == 0x5B) { bool pass=left; if(up) left=false; return !pass; }
            if (vk == 0x5C) { bool pass=right; if(up) right=false; return !pass; }
            return false;
        }
        IntPtr Filter(int n, IntPtr msg, IntPtr data)
        {
            if (n == 0 && data != IntPtr.Zero)
            {
                int m=msg.ToInt32();
                if (ShouldBlock(Marshal.ReadInt32(data), m==0x101 || m==0x105, ref passLeft, ref passRight))
                    return new IntPtr(1);
            }
            return NativeMethods.CallNextHookEx(IntPtr.Zero, n, msg, data);
        }
        public void SetActive(bool value)
        {
            if (Active == value) return;
            if (value)
            {
                int error=0;
                using(var ready=new ManualResetEvent(false))
                {
                    thread=new Thread(new ThreadStart(delegate
                    {
                        pump=Dispatcher.CurrentDispatcher;
                        passLeft=NativeMethods.IsKeyDown(0x5B);
                        passRight=NativeMethods.IsKeyDown(0x5C);
                        handle=NativeMethods.SetWindowsHookEx(13, callback, NativeMethods.GetModuleHandle(null), 0);
                        if (handle==IntPtr.Zero) error=Marshal.GetLastWin32Error();
                        ready.Set();
                        if (handle==IntPtr.Zero) return;
                        try { Dispatcher.Run(); }
                        finally { NativeMethods.UnhookWindowsHookEx(handle); handle=IntPtr.Zero; }
                    }));
                    thread.Name="Windows key filter";
                    thread.IsBackground=true;
                    thread.SetApartmentState(ApartmentState.STA);
                    thread.Start();
                    ready.WaitOne();
                }
                if (!Active) throw new Win32Exception(error);
            }
            else
            {
                pump.BeginInvokeShutdown(DispatcherPriority.Send);
                thread.Join();
                pump=null;
                thread=null;
            }
        }
        public void Dispose() { SetActive(false); }
    }
}
