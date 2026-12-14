using System;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using Path=System.Windows.Shapes.Path;
using System.Globalization;

namespace PlayInput
{
    partial class Panel
    {
        T Get<T>(string name) where T:class
        {
            var element=Window.FindName(name) as T;
            if(element==null) throw new InvalidOperationException("Missing control "+name);
            return element;
        }
        string L(string en,string zh) {return prefs.Chinese?zh:en;}
        void Text(string key,string en,string zh) { Get<TextBlock>(key).Text=L(en,zh); }
        void Label(string key,string en,string zh) { Get<ContentControl>(key).Content=L(en,zh); }
        static void Name(DependencyObject button,string text) {AutomationProperties.SetName(button,text);}
        void Tip(string key,string en,string zh)
        {
            var e=Get<FrameworkElement>(key);
            e.ToolTip=L(en,zh);Name(e,L(en,zh));
        }
        string Title {get {return L("Game Input Hub","游戏输入助手");}}
        void Translate()
        {
            Window.Title=Title;
            Window.FontFamily=new FontFamily(L("Segoe UI, Microsoft YaHei UI","Microsoft YaHei UI, Segoe UI"));
            Get<TextBlock>("AppTitle").Text=Title;
            Label("Language","中文","EN");
            Tip("Language","切换到中文","Switch to English");
            Tip("Quit","Exit and restore","退出并还原");
            Tip("Min","Minimize to tray","最小化到托盘");
            Text("GameMode","Game mode","游戏模式");
            Text("AllLabel","Enable all","一键全开");
            Name(Get<Button>("All"),Get<TextBlock>("AllLabel").Text);
            Label("None","Disable all","全部关闭");
            Text("Controls","Individual controls","独立开关");
            Text("EnglishLabel","Lock English input","锁定英文输入");
            Text("ClickLabel","Side button clicker","鼠标侧键连点");
            Text("ShiftLabel","Block Sticky Keys prompt","禁用粘滞键提示");
            Text("WinLabel","Block Windows keys","屏蔽 Windows 键");
            Text("ShiftInfo","Press Shift five times without a pop-up.","连按 5 次 Shift 不弹窗，保留正常按键");
            Text("WinInfo","Block both Win keys and common Win shortcuts.","拦截左右 Win 键及其常用组合键");
            foreach (var item in Individual)
            {
                var e=Get<ToggleButton>(item.ToString());
                string title=Get<TextBlock>(item+"Label").Text;
                Name(e,title);e.ToolTip=title;
            }
            Text("OptionsLabel","Clicker & shortcuts","连点与快捷键");
            Label("Defaults","Reset settings","恢复默认设置");
            Text("TriggerLabel","Side button","触发侧键");
            Text("ModeLabel","Click mode","连点方式");
            Text("SpeedLabel","Clicks per second","每秒点击次数");
            Text("ShortcutLabel","Pause / resume","暂停 / 恢复");
            Text("SoundLabel","Sound cues","切换提示音");
            Text("PinLabel","Always on top","窗口置顶");
            Text("TestLabel","Input test","输入测试");
            Text("PadLabel","Click test","连点测试区");
            Text("RateLabel"," clicks/s"," 次 / 秒");
            Text("Placeholder","Type here to test your keyboard","在这里打字测试输入法");
            Text("OptionsHint","Settings save automatically. Switching windows stops clicking.","设置自动保存。切换窗口会停止当前连点。");
            Label("Side0","Either","任一侧键");
            Label("Side1","1 · Back","侧键 1 · 后退");
            Label("Side2","2 · Forward","侧键 2 · 前进");
            Label("Way0","Hold","按住连点");
            Label("Way1","Toggle","按一下开 / 关");
            Label("Key5","Off","关闭");
            Tip("Slower","Slower","降低连点速度");Tip("Faster","Faster","提高连点速度");
            Name(Get<Slider>("Speed"),L("Clicks per second","每秒点击次数"));
            Name(Get<ToggleButton>("Sound"),L("Sound cues","切换提示音"));
            Name(Get<ToggleButton>("Pin"),L("Always on top","窗口置顶"));
            Name(Get<TextBox>("Typing"),L("Keyboard test","输入法测试框"));
            Name(Get<Button>("Pause"),L("Pause or resume","暂停或恢复"));
            MenuText();
        }
        void ModeText()
        {
            var caption=Get<TextBlock>("SettingsTitle");
            caption.Text=options?L("Back to controls","返回主页"):L("Settings & test","设置与测试");
            Name(Get<Button>("Settings"),caption.Text);
            Get<Path>("Gear").Data=Geometry.Parse(options?"M15 8H1 M7 2L1 8L7 14":"M1 4H4 M8 4H16 M1 12H9 M13 12H16 M4 4A2 2 0 1 0 8 4A2 2 0 1 0 4 4 M9 12A2 2 0 1 0 13 12A2 2 0 1 0 9 12");
            Text("SpeedNum",prefs.Cps.ToString(),prefs.Cps+" 次");
            string side=prefs.Side==0?L("either side button","任一侧键"):L("side button ","侧键 ")+prefs.Side;
            var what=prefs.Toggle?L("Tap ","轻按"):L("Hold ","按住");
            var how=L(" for "+prefs.Cps+" left clicks/s.","，左键每秒点击 "+prefs.Cps+" 次");
            Get<TextBlock>("ClickInfo").Text=what+side+how;
            if((state.Live&Feature.Click)!=0)
            {
                Text("TestHelp",(prefs.Toggle?"Tap ":"Hold ")+side+" here.", "在这里"+what+side+(prefs.Toggle?"打开或停止":""));
                Label("TestSwitch","Disable clicker","关闭连点");
            }
            else
            {
                Text("TestHelp","Enable the clicker, then try it here.","开启连点后，在这里测试侧键");
                Label("TestSwitch","Enable clicker","开启连点");
            }
            Text("EnglishInfo",state.Ime.IsLocked?"US English · Monitoring input changes":"Keep the US English keyboard active.",
                state.Ime.IsLocked?"已锁定美式英语，正在监测输入法切换":"锁定美式英语，防止输入法弹出");
        }
        string LayoutName(IntPtr hkl)
        {
            if(prefs.Chinese)return NativeMethods.DescribeHkl(hkl);
            ushort id=NativeMethods.GetLangId(hkl);
            if(id==0x0409)return "English (US)";
            if(id==0x0804)return "Chinese (Simplified)";
            if(id==0x0404)return "Chinese (Traditional)";
            try {return CultureInfo.GetCultureInfo(id).EnglishName;}catch{return "Unknown";}
        }
    }
}
