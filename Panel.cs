using System;
using System.Collections.Generic;
using System.Threading;
using System.Diagnostics;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Threading;
using Ellipse=System.Windows.Shapes.Ellipse;
using Forms=System.Windows.Forms;
using Icon=System.Drawing.Icon;

[assembly:AssemblyTitle("Game Input Hub")]
[assembly:AssemblyProduct("Game Input Hub")]
[assembly:AssemblyDescription("Game keyboard and mouse controls / 游戏输入助手")]
[assembly:AssemblyVersion("1.0.0.0")]
[assembly:AssemblyFileVersion("1.0.0.0")]
namespace PlayInput
{
    sealed partial class Panel : IDisposable
    {
        public readonly Window Window;
        readonly Session state;
        readonly MousePort port;
        Preferences prefs;
        bool options, updating, busy, closed;
        int registered, alertUntil, lastGuard, failedLayout;
        IntPtr hwnd, foregroundHook;
        readonly NativeMethods.WinEventDelegate focus;
        readonly DispatcherTimer guard, ui;
        readonly Queue<double> hits=new Queue<double>();
        readonly Stopwatch timer=Stopwatch.StartNew();
        readonly Forms.NotifyIcon tray;
        readonly Forms.ContextMenuStrip menu;
        readonly Icon activeIcon, idleIcon, pausedIcon;
        readonly Feature[] Individual={Feature.English,Feature.Click,Feature.Shift,Feature.Win};
        const int HotId=0x5286;
        public Panel(Preferences initial)
        {
            prefs=initial;
            var a=Assembly.GetExecutingAssembly();
            using (var s=a.GetManifestResourceStream("Shell.xaml")) Window=(Window)XamlReader.Load(s);
            double scale=Math.Min(1, Math.Min((SystemParameters.WorkArea.Height-12)/664,(SystemParameters.WorkArea.Width-12)/540));
            if(scale<1 && scale>0)
            {
                Get<Grid>("Screen").LayoutTransform=new ScaleTransform(scale,scale);
                Window.Width=2+Math.Ceiling(538*scale);Window.Height=2+Math.Ceiling(662*scale);
            }
            activeIcon=LoadIcon("game.ico"); idleIcon=LoadIcon("idle.ico");pausedIcon=LoadIcon("paused.ico");
            Window.Icon=Imaging.CreateBitmapSourceFromHIcon(activeIcon.Handle,Int32Rect.Empty,System.Windows.Media.Imaging.BitmapSizeOptions.FromEmptyOptions());
            menu=new Forms.ContextMenuStrip();
            tray=new Forms.NotifyIcon { Icon=idleIcon,ContextMenuStrip=menu };
            tray.DoubleClick+=delegate{Show();};
            port=new MousePort();
            state=new Session(port,delegate
            {
                Window.Dispatcher.BeginInvoke(new Action(delegate
                {
                    if(closed) return;
                    Change(state.Live&~Feature.Click);
                    Warn(L("Windows rejected the click. Check the app's permissions.","Windows 未接受连点，请检查目标程序的运行权限。"));
                }));
            });
            state.Fault+=delegate(Feature part,Exception ex)
            {
                string msg=ex is InvalidOperationException && prefs.Chinese ? ex.Message :
                    L("Could not switch this feature. Check Windows settings.","切换失败，请检查 Windows 设置。");
                if(!prefs.Chinese && part==Feature.Shift) msg="Check Sticky Keys in Accessibility. Existing use is preserved.";
                if(!prefs.Chinese && part==Feature.English) msg="Check that the US English keyboard is available.";
                Warn(Get<TextBlock>(part+"Label").Text+" · "+msg);
            };
            focus=OnForeground;
            guard=new DispatcherTimer(DispatcherPriority.Normal,Window.Dispatcher){Interval=TimeSpan.FromMilliseconds(45)};
            guard.Tick+=delegate {Enforce();};
            ui=new DispatcherTimer(DispatcherPriority.Background,Window.Dispatcher){Interval=TimeSpan.FromMilliseconds(180)};
            ui.Tick+=delegate {RefreshStatus();};
            Wire();
            ReadPrefs();
            Translate();
            Paint();
        }

        static Icon LoadIcon(string name)
        {
            using (var s=Assembly.GetExecutingAssembly().GetManifestResourceStream(name))
            using (var icon=new Icon(s,32,32)) return (Icon)icon.Clone();
        }
        void Wire()
        {
            Window.SourceInitialized+=delegate
            {
                hwnd=new WindowInteropHelper(Window).Handle;
                HwndSource.FromHwnd(hwnd).AddHook(Messages);
                tray.Visible=true;
                ui.Start();
            };
            Window.Closing+=delegate {Dispose();};
            Window.StateChanged+=delegate
            {
                if(Window.WindowState==WindowState.Minimized) {Window.Hide();TestBounds();}
            };
            Window.LocationChanged+=delegate {TestBounds();};
            Window.IsVisibleChanged+=delegate {TestBounds();};
            Window.PreviewKeyDown+=delegate(object sender, KeyEventArgs e)
            {
                if(options && e.Key==Key.Escape) { ShowOptions(false);e.Handled=true; }
            };
            Get<Grid>("TitleBar").MouseLeftButtonDown+=delegate(object sender,MouseButtonEventArgs e)
            {
                if(!e.Handled && e.LeftButton==MouseButtonState.Pressed)
                {
                    try { Window.DragMove(); } catch(InvalidOperationException) {}
                }
            };
            Get<Button>("Min").Click+=delegate {Window.WindowState=WindowState.Minimized;};
            Get<Button>("Quit").Click+=delegate {Window.Close();};
            Get<Button>("Settings").Click+=delegate {ShowOptions(!options);};
            Get<Button>("Language").Click+=delegate
            {
                prefs.Chinese=!prefs.Chinese;
                Get<Border>("Alert").Visibility=Visibility.Collapsed;
                Translate();Save();Paint();
            };
            Get<Button>("All").Click+=delegate {Change(Feature.All);};
            Get<Button>("None").Click+=delegate {Change(Feature.Off);};
            Get<Button>("Pause").Click+=delegate {Pause();};
            Get<Border>("Alert").MouseLeftButtonDown+=delegate {Get<Border>("Alert").Visibility=Visibility.Collapsed;};
            foreach (var item in Individual)
            {
                Feature f=item;
                Get<ToggleButton>(item.ToString()).Click+=delegate {Change(state.Live^f);};
            }
            Get<Button>("TestSwitch").Click+=delegate { Change(state.Live^Feature.Click); };
            Get<Button>("Defaults").Click+=delegate
            {
                prefs=new Preferences { Chinese=prefs.Chinese };
                ReadPrefs();ChangePrefs();
            };
            Get<Button>("Slower").Click+=delegate { Get<Slider>("Speed").Value-=1; };
            Get<Button>("Faster").Click+=delegate { Get<Slider>("Speed").Value+=1; };
            Get<Slider>("Speed").ValueChanged+=delegate {ChangePrefs();};
            foreach(string group in new string[]{"Side","Way","Key"})
            {
                int n=group=="Side"?3:group=="Key"?6:2;
                for(int i=0;i<n;i++)Get<RadioButton>(group+i).Click+=delegate{ChangePrefs();};
            }
            foreach(string key in new string[]{"Pin","Sound"})
                Get<ToggleButton>(key).Click+=delegate { ChangePrefs(); };
            var pad=Get<Border>("TestPad");
            pad.SizeChanged+=delegate {TestBounds();};
            pad.MouseLeftButtonDown+=delegate(object sender,MouseButtonEventArgs e)
            {
                hits.Enqueue(timer.Elapsed.TotalMilliseconds);
                Rate(); e.Handled=true;
            };
            Get<TextBox>("Typing").TextChanged+=delegate
            {
                Get<TextBlock>("Placeholder").Visibility=Get<TextBox>("Typing").Text.Length==0?Visibility.Visible:Visibility.Hidden;
            };
        }
        void ShowOptions(bool show)
        {
            options=show;
            Get<StackPanel>("Home").Visibility=show?Visibility.Collapsed:Visibility.Visible;
            Get<StackPanel>("Options").Visibility=show?Visibility.Visible:Visibility.Collapsed;
            if(!show) {Get<TextBox>("Typing").Clear(); hits.Clear();}
            Paint(); Window.UpdateLayout();TestBounds();
        }
        void ReadPrefs()
        {
            updating=true;
            Get<RadioButton>("Side"+prefs.Side).IsChecked=true;
            Get<RadioButton>(prefs.Toggle?"Way1":"Way0").IsChecked=true;
            Get<RadioButton>("Key"+(prefs.Key==0?5:prefs.Key-6)).IsChecked=true;
            Get<ToggleButton>("Sound").IsChecked=prefs.Sound;
            Get<ToggleButton>("Pin").IsChecked=prefs.Pin;
            Get<Slider>("Speed").Value=prefs.Cps;
            Window.Topmost=prefs.Pin;
            updating=false;
        }
        void Save() { if(!prefs.Save())Warn(L("Options apply until exit. Could not save.","设置保存失败，本次运行期间仍然生效。")); }
        void ChangePrefs()
        {
            if(updating || closed)return;
            for(int i=0;i<3;i++)if(Get<RadioButton>("Side"+i).IsChecked==true) prefs.Side=i;
            for(int i=0;i<6;i++)if(Get<RadioButton>("Key"+i).IsChecked==true) prefs.Key=i==5?0:6+i;
            prefs.Toggle=Get<RadioButton>("Way1").IsChecked==true;
            prefs.Pin=Get<ToggleButton>("Pin").IsChecked==true;
            prefs.Sound=Get<ToggleButton>("Sound").IsChecked==true;
            prefs.Cps=(int)Math.Round(Get<Slider>("Speed").Value);
            Window.Topmost=prefs.Pin;
            if(state.Mouse.Active) state.Mouse.Configure(prefs.Mode);
            Save(); Paint();
        }
        void Rate()
        {
            double cutoff=timer.Elapsed.TotalMilliseconds-1000;
            while(hits.Count>0 && hits.Peek()<=cutoff)hits.Dequeue();
            Get<TextBlock>("Rate").Text=hits.Count.ToString();
        }
        void TestBounds()
        {
            if(closed)return;
            if(options && hwnd!=IntPtr.Zero && Window.IsVisible && Window.WindowState==WindowState.Normal)
            {
                var pad=Get<Border>("TestPad");
                if(pad.IsVisible && pad.ActualHeight>0 && PresentationSource.FromVisual(pad)!=null)
                {
                    var l=pad.PointToScreen(new Point(3,3));
                    var r=pad.PointToScreen(new Point(pad.ActualWidth-3,pad.ActualHeight-3));
                    port.AllowTest(hwnd,(int)l.X,(int)l.Y,(int)r.X,(int)r.Y);return;
                }
            }
            port.AllowTest(IntPtr.Zero,0,0,0,0);
        }
        void Change(Feature target) { RunChange(target,false); }
        void Pause() { RunChange(0,true); }
        void RunChange(Feature target,bool pause)
        {
            if(closed||busy)return;
            busy=true;
            try
            {
                Get<Border>("Alert").Visibility=Visibility.Collapsed;
                if(pause) state.PauseOrResume(prefs); else state.Apply(target,prefs);
                if(pause && prefs.Sound)
                {
                    int pitch=state.Paused!=Feature.Off?500:900;
                    ThreadPool.QueueUserWorkItem(delegate {try{Console.Beep(pitch,65);}catch{}});
                }
                TrackForeground(state.Ime.IsLocked);
                Paint();
            }
            finally { busy=false; }
        }
        void TrackForeground(bool enabled)
        {
            if(enabled)
            {
                if(!guard.IsEnabled)
                {
                    foregroundHook=NativeMethods.SetWinEventHook(3,3,IntPtr.Zero,focus,0,0,0);
                    guard.Start();
                }
            }
            else
            {
                guard.Stop();
                if(foregroundHook!=IntPtr.Zero)
                {
                    NativeMethods.UnhookWinEvent(foregroundHook);foregroundHook=IntPtr.Zero;
                }
                failedLayout=0;
            }
        }
        void OnForeground(IntPtr hook,uint type,IntPtr w,int obj,int child,uint thread,uint tick)
        {
            if(!closed && !busy) Window.Dispatcher.BeginInvoke(DispatcherPriority.Input,new Action(Enforce));
        }
        void Enforce()
        {
            if(busy||closed||!state.Ime.IsLocked)return;
            if(lastGuard!=0 && unchecked(Environment.TickCount-lastGuard)<12)return;
            lastGuard=Environment.TickCount;
            busy=true;
            try {state.Ime.EnforceEnglishNow(true);}
            finally {busy=false;}
        }
        IntPtr Messages(IntPtr window,int msg,IntPtr wp,IntPtr lp,ref bool handled)
        {
            if(msg==0x312 && wp.ToInt32()==HotId && registered!=0)
            {
                handled=true;
                Window.Dispatcher.BeginInvoke(DispatcherPriority.Input,new Action(Pause));
            }
            return IntPtr.Zero;
        }
        void AssignHotkey()
        {
            int want=(state.Live|state.Paused)==Feature.Off?0:prefs.Key;
            if(hwnd==IntPtr.Zero || closed || registered==want)return;
            if(registered!=0) { NativeMethods.UnregisterHotKey(hwnd,HotId);registered=0; }
            if(want==0)return;
            if(NativeMethods.RegisterHotKey(hwnd,HotId,0x4000,(uint)(0x6F+want)))registered=want;
            else Warn(L("F"+want+" is in use. Choose another key or use the tray.","F"+want+" 已被占用，请更换快捷键或从托盘暂停。"));
        }
        void Warn(string msg)
        {
            if(closed)return;
            Get<TextBlock>("Warning").Text=msg;
            Get<Border>("Alert").Visibility=Visibility.Visible;
            alertUntil=unchecked(Environment.TickCount+6000);
            if(!Window.IsVisible && tray.Visible)
                tray.ShowBalloonTip(4000,Title,msg,Forms.ToolTipIcon.Warning);
        }
        void RefreshStatus()
        {
            if(closed)return;
            if(unchecked(Environment.TickCount-alertUntil)>0) Get<Border>("Alert").Visibility=Visibility.Collapsed;
            if(!options && !state.Ime.IsLocked)return;
            var hkl=ImeLockController.GetCurrentForegroundHkl();
            if (state.Ime.IsLocked)
            {
                if(NativeMethods.GetLangId(hkl)!=0x409) failedLayout++;
                else failedLayout=0;
                if(failedLayout==5) Warn(L("English is not active in this window. Check its permissions.","当前窗口没有切到英文，请检查运行权限。"));
                if(failedLayout==5 || failedLayout==0)
                {
                    if(failedLayout==5) Text("EnglishInfo","Could not switch this window to English.","当前窗口未能切换至英文");
                    else Text("EnglishInfo","US English · Monitoring input changes","已锁定美式英语，正在监测输入法切换");
                }
            }
            if(options && Window.IsVisible)
            {
                Rate();
                string layout=LayoutName(hkl);
                Get<TextBlock>("Layout").Text=L("Now · ","当前 · ")+layout;
                Get<TextBlock>("Layout").ToolTip=layout;
            }
        }
        static SolidColorBrush Color(string hex)
        {
            var b=(SolidColorBrush)new BrushConverter().ConvertFromString(hex);b.Freeze();return b;
        }
        void Paint()
        {
            if(closed)return;
            AssignHotkey();
            Feature live=state.Live;
            bool paused=state.Paused!=0;
            bool any=live!=0;
            int n=0;
            foreach(var item in Individual)
            {
                bool on=(live&item)!=0;if(on)n++;
                Get<ToggleButton>(item.ToString()).IsChecked=on;
            }
            for(int i=0;i<4;i++)Get<Border>("Bar"+i).Background=Color(i<n?"#5AF0C3":"#354151");
            var fg=Color(paused?"#FFCA7E":any?"#6FF6CC":"#CEDBE4");
            Get<Ellipse>("Dot").Fill=fg;
            Get<TextBlock>("State").Foreground=fg;
            Get<TextBlock>("State").Text=paused?L("Paused","已暂停"):!any?L("Standby","待机"):
                live==Feature.All?L("All on","全部开启"):L("Custom","部分开启");
            Get<Border>("Pill").Background=Color(paused?"#514333":any?"#184E41":"#334850");
            Text("Count",n+" / 4 on","已开启 "+n+" / 4");
            if(paused) Text("HeroHint","Resume to restore your previous selection.","恢复后将重新开启暂停前的组合");
            else Text("HeroHint","Applies to all windows. Restores on exit.","开启后对所有窗口生效，退出时自动还原");
            bool hasKey=prefs.Key!=0 && (!(any||paused)||registered!=0);
            Get<Border>("KeyCap").Visibility=hasKey?Visibility.Visible:Visibility.Collapsed;
            Get<TextBlock>("HotKey").Text="F"+prefs.Key;
            Get<Button>("Pause").IsEnabled=any||paused;
            Get<TextBlock>("PauseText").Text=paused?L("Resume","恢复原组合"):any?L("Pause","暂停全部"):L("Pause / resume","暂停 / 恢复");
            Text("Footer","Minimize to tray  ·  Close to restore","最小化到托盘  ·  关闭即还原");
            ModeText();RefreshStatus();
            tray.Icon=paused?pausedIcon:any?activeIcon:idleIcon;
            tray.Text=Title+" · "+Get<TextBlock>("State").Text+"  "+n+"/4"+(registered==0?"":"  (F"+registered+")");
            menu.Items[3].Text=paused?L("Resume","恢复原组合"):L("Pause","暂停全部");
            menu.Items[3].Enabled=any||paused;
        }
        void MenuText()
        {
            for(int i=menu.Items.Count-1;i>=0;i--)menu.Items[i].Dispose();
            menu.Items.Add(L("Show controls","打开主界面"),null,delegate{Show();ShowOptions(false);});
            menu.Items.Add(new Forms.ToolStripSeparator());
            menu.Items.Add(L("Enable all","一键全开"),null,delegate{Change(Feature.All);});
            menu.Items.Add(L("Pause","暂停全部"),null,delegate{Pause();});
            menu.Items.Add(L("Disable all","全部关闭"),null,delegate{Change(Feature.Off);});
            menu.Items.Add(new Forms.ToolStripSeparator());
            menu.Items.Add(L("Exit and restore","退出并还原"),null,delegate{Window.Close();});
        }
        public void Show()
        {
            if(closed)return;
            Window.Show();Window.WindowState=WindowState.Normal; Window.Activate();TestBounds();
        }
        public void Dispose()
        {
            if(closed)return;
            closed=true;
            ui.Stop();TrackForeground(false);
            if(registered!=0) NativeMethods.UnregisterHotKey(hwnd,HotId);
            state.Dispose();
            tray.Visible=false;tray.Dispose();menu.Dispose();
            idleIcon.Dispose();activeIcon.Dispose();pausedIcon.Dispose();
        }
    }
}
