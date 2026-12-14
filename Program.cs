using System;
using System.Threading;
using System.Windows;

namespace PlayInput
{
    static class Program
    {
        [STAThread] static void Main()
        {
            bool first;
            using(var mutex=new Mutex(true,@"Local\GameInputHub_Main_417",out first))
            using(var signal=new EventWaitHandle(false,EventResetMode.AutoReset,@"Local\GameInputHub_Show_417"))
            {
                if(!first){ signal.Set();return; }
                var prefs=Preferences.Load();
                try
                {
                    var app=new Application();
                    using (var panel=new Panel(prefs))
                    {
                        app.SessionEnding+=delegate {panel.Dispose();};
                        app.Exit+=delegate {panel.Dispose();};
                        var waiter=ThreadPool.RegisterWaitForSingleObject(signal,delegate
                        {
                            app.Dispatcher.BeginInvoke(new Action(panel.Show));
                        },null,Timeout.Infinite,false);
                        try { app.Run(panel.Window); }
                        finally {waiter.Unregister(null);}
                    }
                }
                catch(Exception ex)
                {
                    MessageBox.Show((prefs.Chinese?"运行出错，已尝试还原设置。":"The app stopped and attempted to restore your settings.")+
                        Environment.NewLine+ex.GetBaseException().Message,prefs.Chinese?"游戏输入助手":"Game Input Hub",MessageBoxButton.OK,MessageBoxImage.Error);
                }
            }
        }
    }
}
