#if CHECKS
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using System.Runtime.InteropServices;
using PlayInput;

static class Checks
{
    internal class FakeMouse : MousePort
    {
        public volatile int held,focus=1,down,up;
        public readonly List<double> times=new List<double>();
        public readonly Stopwatch watch=Stopwatch.StartNew();
        internal override bool Side(int button) {return held!=0 && (button==0 || held==button);}
        internal override IntPtr Target() {return (IntPtr)focus;}
        internal override bool InFront(IntPtr target) {return target==(IntPtr)focus;}
        internal override bool LeftHeld() {return false;}
        internal override bool Send(bool pressed)
        {
            if(pressed) {times.Add(watch.Elapsed.TotalMilliseconds); down++;}
            else up++;
            return true;
        }
    }
    static void Test(bool ok,string name)
    {
        if(!ok) throw new Exception("FAIL "+name);
        Console.WriteLine("OK "+name);
    }
    static void Settle() { Thread.Sleep(100); }
    [STAThread] static void Main()
    {
        int blocked=0; bool l=false,r=false;
        for(int vk=0;vk<256;vk++)
            foreach(bool up in new bool[]{true,false})
            {
                bool block=WindowsKey.ShouldBlock(vk,up,ref l,ref r);
                if(block!=(vk==91||vk==92))throw new Exception("bad key");
                if(block)blocked++;
            }
        Test(blocked==4,"only LWin/RWin down and up are blocked");
        l=true;
        Test(!WindowsKey.ShouldBlock(91,true,ref l,ref r)&&!l,"already pressed Win can be released");
        Test(Marshal.SizeOf(typeof(NativeMethods.INPUT))==40,"INPUT x64 layout");
        var port=new FakeMouse();
        using(var c=new Clicker(port,null))
        {
            c.Configure(new Clicker.Mode(0,15,false)); Settle();
            port.held=1; Thread.Sleep(3110); port.held=0; Settle();
            int n=port.down;
            double rate=(n-1)*1000/(port.times[n-1]-port.times[0]);
            Test(rate>14.5 && rate<15.5 && n==port.up, "hold on side 1, balanced releases, "+rate.ToString("F3")+" CPS, "+n+" clicks");
            Settle();Test(port.down==n,"stop on release");
            port.held=2; Thread.Sleep(190);port.focus=2;Settle();
            int next=port.down; Test(next>n,"side 2 also works");Settle();
            Test(port.down==next && port.up==next,"focus change disarms hold");
            port.held=0;Settle();
            c.Configure(new Clicker.Mode(2,15,true));Settle();
            port.held=1;Settle();port.held=0;Settle();
            Test(port.down==next,"side selection");
            port.held=2;Settle();port.held=0;Settle();n=port.down;Settle();
            Test(n>next && port.down>n,"toggle stays on after release");
            port.held=2;Settle();next=port.down;Settle();
            Test(port.down==next && port.up==next,"second tap stops");
            c.Configure(null);Settle(); c.Configure(new Clicker.Mode(0,15,false)); Settle();
            Test(port.down==next,"resume while button held is safe");
            port.held=0;Settle();port.held=2;Settle();c.Configure(null);Settle();
            Test(port.down>next && port.down==port.up,"disable releases injected left button");
        }
        Test(port.down==port.up,"clean shutdown");
    }
}
#endif
