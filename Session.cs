using System;
using System.IO;
using System.Text;

namespace PlayInput
{
    [Flags]
    enum Feature { Off=0, English=1, Click=2, Shift=4, Win=8, All=15 }

    sealed class Preferences
    {
        static readonly string FilePath=Path.Combine(Environment.GetFolderPath(
            Environment.SpecialFolder.LocalApplicationData),"GameInputHub","options.ini");
        public bool Chinese, Toggle, Pin;
        public bool Sound=true;
        public int Side=0, Cps=15, Key=8;
        public Clicker.Mode Mode { get {return new Clicker.Mode(Side,Cps,Toggle);} }
        public static Preferences Load()
        {
            var p=new Preferences();
            try
            {
                if(File.Exists(FilePath))
                foreach (string line in File.ReadAllLines(FilePath))
                {
                    string[] f=line.Split('=');
                    if (f.Length!=2) continue;
                    int v; if(!int.TryParse(f[1],out v)) continue;
                    switch(f[0])
                    {
                        case "Chinese": p.Chinese=v==1; break;
                        case "Side": if(v>=0&&v<=2)p.Side=v; break;
                        case "Toggle": p.Toggle=v==1; break;
                        case "Cps": if(v>=5&&v<=30)p.Cps=v; break;
                        case "Key": if(v==0 || (v>=6&&v<=10))p.Key=v; break;
                        case "Sound": p.Sound=v==1; break;
                        case "Pin": p.Pin=v==1; break;
                    }
                }
            }
            catch { return new Preferences(); }
            return p;
        }
        public bool Save()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
                string[] lines={"Chinese="+(Chinese?1:0),"Side="+Side,"Toggle="+(Toggle?1:0),
                    "Cps="+Cps,"Key="+Key,"Sound="+(Sound?1:0),"Pin="+(Pin?1:0)};
                File.WriteAllLines(FilePath,lines,Encoding.ASCII);
                return true;
            }
            catch {return false;}
        }
    }

    sealed class Session : IDisposable
    {
        public readonly ImeLockController Ime=new ImeLockController();
        public readonly Clicker Mouse;
        readonly StickyShortcut sticky=new StickyShortcut();
        readonly WindowsKey win=new WindowsKey();
        public Feature Paused {get;private set;}
        public Feature Live
        {
            get
            {
                return (Ime.IsLocked?Feature.English:0)|(Mouse.Active?Feature.Click:0)|
                    (sticky.Active?Feature.Shift:0)|(win.Active?Feature.Win:0);
            }
        }
        public Session(MousePort port,Action mouseError) { Mouse=new Clicker(port,mouseError); }
        public event Action<Feature,Exception> Fault;
        public void Apply(Feature desired,Preferences settings)
        {
            Paused=Feature.Off;
            foreach (Feature part in new[]{Feature.Click,Feature.Win,Feature.Shift,Feature.English})
            {
                bool enable=(desired&part)!=0;
                if(enable==((Live&part)!=0))continue;
                try
                {
                    switch (part)
                    {
                        case Feature.Click: Mouse.Configure(enable?settings.Mode:null);break;
                        case Feature.Win: win.SetActive(enable);break;
                        case Feature.Shift: sticky.SetActive(enable);break;
                        case Feature.English: if(enable)Ime.Lock();else Ime.Unlock();break;
                    }
                }
                catch(Exception ex)
                {
                    if (Fault!=null) Fault(part,ex);
                }
            }
        }
        public void PauseOrResume(Preferences settings)
        {
            Feature snapshot=Live;
            if(snapshot!=Feature.Off)
            {
                Apply(Feature.Off,settings);
                if(Live==Feature.Off) Paused=snapshot;
            }
            else if(Paused!=Feature.Off) Apply(Paused,settings);
        }
        bool closed;
        public void Dispose()
        {
            if(closed)return;closed=true;
            try { Mouse.Dispose(); } catch { }
            try { win.Dispose(); } catch { }
            try { sticky.Dispose(); } catch { try { sticky.Dispose(); } catch { } }
            try { Ime.Dispose(); } catch { }
        }
    }
}
