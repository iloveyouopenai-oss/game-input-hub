using System;
using System.Globalization;
using System.Runtime.InteropServices;
// Based on Game Input Lock by iloveyouopenai-oss (MIT).
namespace PlayInput
{
    [StructLayout(LayoutKind.Sequential)]
    public struct TF_INPUTPROCESSORPROFILE
    {
        public uint dwProfileType;
        public ushort langid;
        public Guid clsid;
        public Guid guidProfile;
        public Guid catid;
        public IntPtr hklSubstitute;
        public uint dwCaps;
        public IntPtr hkl;
        public uint dwFlags;
    }

    [ComImport]
    [Guid("71C6E74C-0F28-11D8-A82A-00065B84435C")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface ITfInputProcessorProfileMgr
    {
        [PreserveSig]
        int ActivateProfile(
            uint dwProfileType,
            ushort langid,
            [In] ref Guid clsid,
            [In] ref Guid guidProfile,
            IntPtr hkl,
            uint dwFlags);

        [PreserveSig]
        int DeactivateProfile(
            uint dwProfileType,
            ushort langid,
            [In] ref Guid clsid,
            [In] ref Guid guidProfile,
            IntPtr hkl,
            uint dwFlags);

        [PreserveSig]
        int GetProfile(
            uint dwProfileType,
            ushort langid,
            [In] ref Guid clsid,
            [In] ref Guid guidProfile,
            IntPtr hkl,
            out TF_INPUTPROCESSORPROFILE pProfile);

        [PreserveSig]
        int EnumProfiles(
            ushort langid,
            out IntPtr ppEnum);

        [PreserveSig]
        int ReleaseInputProcessor(
            [In] ref Guid rclsid,
            uint dwFlags);

        [PreserveSig]
        int RegisterProfile(
            [In] ref Guid rclsid,
            ushort langid,
            [In] ref Guid guidProfile,
            [MarshalAs(UnmanagedType.LPWStr)] string pchDesc,
            uint cchDesc,
            [MarshalAs(UnmanagedType.LPWStr)] string pchIconFile,
            uint cchFile,
            uint uIconIndex,
            IntPtr hklSubstitute,
            uint dwPreferredLayout,
            [MarshalAs(UnmanagedType.Bool)] bool bEnabledByDefault,
            uint dwFlags);

        [PreserveSig]
        int UnregisterProfile(
            [In] ref Guid rclsid,
            ushort langid,
            [In] ref Guid guidProfile,
            uint dwFlags);

        [PreserveSig]
        int GetActiveProfile(
            [In] ref Guid catid,
            out TF_INPUTPROCESSORPROFILE pProfile);
    }

    static partial class NativeMethods
    {
        public const ushort LANG_EN_US = 0x0409;
        public const uint WM_INPUTLANGCHANGEREQUEST = 0x0050;
        public const uint WM_IME_CONTROL = 0x0283;
        public static readonly IntPtr IMC_GETOPENSTATUS = new IntPtr(0x0005);
        public static readonly IntPtr IMC_SETOPENSTATUS = new IntPtr(0x0006);
        public const uint SMTO_ABORTIFHUNG = 0x0002;

        public const uint EVENT_SYSTEM_FOREGROUND = 0x0003;
        public const uint WINEVENT_OUTOFCONTEXT = 0x0000;

        public const uint TF_PROFILETYPE_INPUTPROCESSOR = 0x00000001;
        public const uint TF_PROFILETYPE_KEYBOARDLAYOUT = 0x00000002;
        public const uint TF_IPPMF_FORSESSION = 0x20000000;

        public static readonly Guid CLSID_TF_InputProcessorProfiles = new Guid("33C53A68-FC56-4310-AA4B-3D279E5946DD");
        public static readonly Guid GUID_TFCAT_TIP_KEYBOARD = new Guid("34745C63-B2F0-4784-8B67-5E12C8701A31");

        public delegate void WinEventDelegate(
            IntPtr hWinEventHook,
            uint eventType,
            IntPtr hwnd,
            int idObject,
            int idChild,
            uint dwEventThread,
            uint dwmsEventTime);

        [StructLayout(LayoutKind.Sequential)]
        public struct RECT
        {
            public int Left, Top, Right, Bottom;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct GUITHREADINFO
        {
            public int cbSize;
            public uint flags;
            public IntPtr hwndActive;
            public IntPtr hwndFocus;
            public IntPtr hwndCapture;
            public IntPtr hwndMenuOwner;
            public IntPtr hwndMoveSize;
            public IntPtr hwndCaret;
            public RECT rcCaret;
        }

        [DllImport("user32.dll")]
        public static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        public static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

        [DllImport("user32.dll")]
        public static extern bool GetGUIThreadInfo(uint idThread, ref GUITHREADINFO lpgui);

        [DllImport("user32.dll")]
        public static extern IntPtr GetKeyboardLayout(uint idThread);

        [DllImport("user32.dll")]
        public static extern int GetKeyboardLayoutList(int nBuff, [Out] IntPtr[] lpList);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern IntPtr LoadKeyboardLayout(string pwszKLID, uint Flags);

        [DllImport("user32.dll")]
        public static extern bool UnloadKeyboardLayout(IntPtr hkl);

        [DllImport("user32.dll")]
        public static extern IntPtr ActivateKeyboardLayout(IntPtr hkl, uint Flags);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool PostMessage(IntPtr hWnd, uint Msg, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern IntPtr SendMessageTimeout(
            IntPtr hWnd,
            uint Msg,
            IntPtr wParam,
            IntPtr lParam,
            uint fuFlags,
            uint uTimeout,
            out IntPtr lpdwResult);

        [DllImport("imm32.dll")]
        public static extern IntPtr ImmGetDefaultIMEWnd(IntPtr hWnd);

        [DllImport("msctf.dll")]
        public static extern int TF_CreateInputProcessorProfiles([MarshalAs(UnmanagedType.IUnknown)] out object ppipr);

        [DllImport("user32.dll")]
        public static extern IntPtr SetWinEventHook(
            uint eventMin,
            uint eventMax,
            IntPtr hmodWinEventProc,
            WinEventDelegate lpfnWinEventProc,
            uint idProcess,
            uint idThread,
            uint dwFlags);

        [DllImport("user32.dll")]
        public static extern bool UnhookWinEvent(IntPtr hWinEventHook);

        public static ushort GetLangId(IntPtr hkl)
        {
            return (ushort)(hkl.ToInt64() & 0xFFFF);
        }

        public static string DescribeHkl(IntPtr hkl)
        {
            if (hkl == IntPtr.Zero) return "未知";
            ushort langId = GetLangId(hkl);
            if (langId == 0x0409) return "美式英语";
            if (langId == 0x0804) return "简体中文";
            if (langId == 0x0404) return "繁体中文";
            try
            {
                CultureInfo ci = new CultureInfo(langId);
                return ci.NativeName;
            }
            catch
            {
                return string.Format("Language 0x{0:X4}", langId);
            }
        }
    }

    public class ImeLockController : IDisposable
    {
        private ITfInputProcessorProfileMgr _profileMgr;
        private IntPtr _englishHkl = IntPtr.Zero;
        private bool _loadedTempEnglish = false;

        private bool _isLocked = false;
        private bool _hasSavedProfile = false;
        private TF_INPUTPROCESSORPROFILE _savedProfile;
        private IntPtr _savedHkl = IntPtr.Zero;
        private int _lastSessionSwitchTick = 0;
        private int _interceptCount = 0;

        public bool IsLocked { get { return _isLocked; } }
        public int InterceptCount { get { return _interceptCount; } }

        public ImeLockController()
        {
            try
            {
                object rawObj;
                if (NativeMethods.TF_CreateInputProcessorProfiles(out rawObj) == 0 && rawObj != null)
                {
                    _profileMgr = rawObj as ITfInputProcessorProfileMgr;
                }
            }
            catch
            {
                _profileMgr = null;
            }
        }

        public bool TryGetActiveProfile(out TF_INPUTPROCESSORPROFILE profile)
        {
            profile = new TF_INPUTPROCESSORPROFILE();
            if (_profileMgr == null) return false;
            try
            {
                Guid cat = NativeMethods.GUID_TFCAT_TIP_KEYBOARD;
                int hr = _profileMgr.GetActiveProfile(ref cat, out profile);
                return hr == 0;
            }
            catch
            {
                return false;
            }
        }

        private IntPtr EnsureEnglishHkl()
        {
            if (_englishHkl != IntPtr.Zero) return _englishHkl;

            // Prefer an already-installed US English layout so we don't add/remove layouts needlessly
            int count = NativeMethods.GetKeyboardLayoutList(0, null);
            if (count > 0)
            {
                IntPtr[] list = new IntPtr[count];
                int actual = NativeMethods.GetKeyboardLayoutList(count, list);
                for (int i = 0; i < actual; i++)
                {
                    if (NativeMethods.GetLangId(list[i]) == NativeMethods.LANG_EN_US)
                    {
                        _englishHkl = list[i];
                        _loadedTempEnglish = false;
                        return _englishHkl;
                    }
                }
            }

            // Fallback: temporarily load US English layout into current session only (never edits language list)
            _englishHkl = NativeMethods.LoadKeyboardLayout("00000409", 0);
            if (_englishHkl != IntPtr.Zero)
            {
                _loadedTempEnglish = true;
            }
            return _englishHkl;
        }

        public void Lock()
        {
            if (_isLocked) return;

            // Capture the actual starting layout, even when it is already English.
            IntPtr fg = NativeMethods.GetForegroundWindow();
            uint pid;
            uint tid = fg != IntPtr.Zero ? NativeMethods.GetWindowThreadProcessId(fg, out pid) : 0;
            IntPtr currentHkl = NativeMethods.GetKeyboardLayout(tid);

            _savedHkl = currentHkl;
            _hasSavedProfile = false;

            TF_INPUTPROCESSORPROFILE activeProf;
            if (TryGetActiveProfile(out activeProf) && activeProf.langid == NativeMethods.GetLangId(currentHkl))
            {
                _savedProfile = activeProf;
                _hasSavedProfile = true;
            }

            if (EnsureEnglishHkl() == IntPtr.Zero)
                throw new InvalidOperationException("找不到美式英语键盘，请先在 Windows 中添加。");
            _interceptCount = 0;
            _isLocked = true;
            _lastSessionSwitchTick = 0;

            EnforceEnglishNow(false);
        }

        public void Unlock()
        {
            if (!_isLocked) return;
            _isLocked = false;

            // Restore the user's previous IME / layout smoothly
            bool restoredViaTsf = false;
            if (_hasSavedProfile && _profileMgr != null)
            {
                try
                {
                    Guid clsid = _savedProfile.clsid;
                    Guid guidProfile = _savedProfile.guidProfile;
                    int hr = _profileMgr.ActivateProfile(
                        _savedProfile.dwProfileType,
                        _savedProfile.langid,
                        ref clsid,
                        ref guidProfile,
                        _savedProfile.dwProfileType == NativeMethods.TF_PROFILETYPE_INPUTPROCESSOR
                            ? IntPtr.Zero : _savedHkl,
                        NativeMethods.TF_IPPMF_FORSESSION);
                    restoredViaTsf = (hr == 0);
                }
                catch
                {
                    restoredViaTsf = false;
                }
            }

            IntPtr restoreHkl = _savedHkl;
            if (restoreHkl != IntPtr.Zero && (!restoredViaTsf || GetCurrentForegroundHkl() != restoreHkl))
            {
                IntPtr fg = NativeMethods.GetForegroundWindow();
                if (fg != IntPtr.Zero)
                {
                    PostLayoutSwitch(fg, restoreHkl);
                }
                NativeMethods.ActivateKeyboardLayout(restoreHkl, 0);
            }

            if (_loadedTempEnglish && _englishHkl != IntPtr.Zero)
            {
                try { NativeMethods.UnloadKeyboardLayout(_englishHkl); } catch { }
                _englishHkl = IntPtr.Zero;
                _loadedTempEnglish = false;
            }
        }

        public bool EnforceEnglishNow(bool countAsIntercept)
        {
            if (!_isLocked) return false;
            IntPtr enHkl = EnsureEnglishHkl();
            if (enHkl == IntPtr.Zero) return false;

            bool neededFix = false, closeEnglishIme = false;
            IntPtr fg = NativeMethods.GetForegroundWindow();
            uint fgTid = 0;
            if (fg != IntPtr.Zero)
            {
                uint pid;
                fgTid = NativeMethods.GetWindowThreadProcessId(fg, out pid);
                IntPtr curHkl = NativeMethods.GetKeyboardLayout(fgTid);
                if (curHkl != enHkl)
                {
                    neededFix = true;
                }
                else
                {
                    // Even if HKL looks English, make sure IME composition isn't somehow open
                    IntPtr imeWnd = NativeMethods.ImmGetDefaultIMEWnd(fg);
                    if (imeWnd != IntPtr.Zero)
                    {
                        IntPtr openStatus;
                        IntPtr res = NativeMethods.SendMessageTimeout(
                            imeWnd,
                            NativeMethods.WM_IME_CONTROL,
                            NativeMethods.IMC_GETOPENSTATUS,
                            IntPtr.Zero,
                            NativeMethods.SMTO_ABORTIFHUNG,
                            10,
                            out openStatus);
                        if (res != IntPtr.Zero && openStatus != IntPtr.Zero)
                        {
                            neededFix = closeEnglishIme = true;
                        }
                    }
                }
            }

            if (!neededFix && countAsIntercept)
            {
                return false;
            }

            if (neededFix && countAsIntercept)
            {
                _interceptCount++;
            }

            // 1. Session-wide TSF profile switch (throttled to avoid flooding ctfmon)
            int now = Environment.TickCount;
            if (_profileMgr != null && (!countAsIntercept || unchecked(now - _lastSessionSwitchTick) >= 120))
            {
                _lastSessionSwitchTick = now;
                try
                {
                    Guid empty1 = Guid.Empty;
                    Guid empty2 = Guid.Empty;
                    _profileMgr.ActivateProfile(
                        NativeMethods.TF_PROFILETYPE_KEYBOARDLAYOUT,
                        NativeMethods.LANG_EN_US,
                        ref empty1,
                        ref empty2,
                        enHkl,
                        NativeMethods.TF_IPPMF_FORSESSION);
                }
                catch
                {
                    // Fallback to PostMessage below
                }
            }

            // 2. Switch our own thread and foreground window directly
            NativeMethods.ActivateKeyboardLayout(enHkl, 0);

            if (fg != IntPtr.Zero)
            {
                PostLayoutSwitch(fg, enHkl);
                if (closeEnglishIme) ForceCloseIme(fg);

                NativeMethods.GUITHREADINFO gti = new NativeMethods.GUITHREADINFO();
                gti.cbSize = Marshal.SizeOf(typeof(NativeMethods.GUITHREADINFO));
                if (fgTid != 0 && NativeMethods.GetGUIThreadInfo(fgTid, ref gti))
                {
                    if (gti.hwndFocus != IntPtr.Zero && gti.hwndFocus != fg)
                    {
                        PostLayoutSwitch(gti.hwndFocus, enHkl);
                        if (closeEnglishIme) ForceCloseIme(gti.hwndFocus);
                    }
                }
            }

            return neededFix;
        }

        private static void PostLayoutSwitch(IntPtr hwnd, IntPtr hkl)
        {
            NativeMethods.PostMessage(hwnd, NativeMethods.WM_INPUTLANGCHANGEREQUEST, IntPtr.Zero, hkl);
        }

        private static void ForceCloseIme(IntPtr hwnd)
        {
            IntPtr imeWnd = NativeMethods.ImmGetDefaultIMEWnd(hwnd);
            if (imeWnd != IntPtr.Zero)
            {
                IntPtr ignored;
                NativeMethods.SendMessageTimeout(
                    imeWnd,
                    NativeMethods.WM_IME_CONTROL,
                    NativeMethods.IMC_SETOPENSTATUS,
                    IntPtr.Zero,
                    NativeMethods.SMTO_ABORTIFHUNG,
                    30,
                    out ignored);
            }
        }

        public static IntPtr GetCurrentForegroundHkl()
        {
            IntPtr fg = NativeMethods.GetForegroundWindow();
            if (fg == IntPtr.Zero) return NativeMethods.GetKeyboardLayout(0);
            uint pid;
            uint tid = NativeMethods.GetWindowThreadProcessId(fg, out pid);
            return NativeMethods.GetKeyboardLayout(tid);
        }

        public void Dispose()
        {
            Unlock();
            if (_profileMgr != null)
            {
                try { Marshal.ReleaseComObject(_profileMgr); } catch { }
                _profileMgr = null;
            }
        }
    }
}
