#if TEST_MILESTONE
using Avalonia.Controls;
using Avalonia.VisualTree;
using Avalonia.Automation;
using UsageTracking;
using System.Security.Cryptography;
using System.IO.Compression;
namespace LimitLoom;
internal sealed partial class Dashboard
{
    async Task RunChecks()
    {
        string root=LocalFiles.Root;
        string report=Path.Combine(root,LocalUpdates.Current+".txt");
        void Assert(bool ok,string name)
        {
            if(!ok)throw new Exception(name);
            File.AppendAllText(report,name+" passed\n");
        }
        try
        {
            if(welcome.IsVisible)
            {
                Assert(settings.IsVisible && !prefs.CodexOnline && prefs.Codex && !prefs.Claude,"First launch offline");
                ShowInfo("About");
                Assert(info.IsVisible && info.Children.Count>=6,"About navigation");
                ShowInfo("PRIVACY");
                Assert(info.Children.OfType<TextBlock>().Any(t=>t.Text?.Contains("LimitLoom")==true),"Bundled privacy");
                Toggle(false);
                Assert(!welcome.IsVisible && File.Exists(path),"First launch completed");
            }
            if(!prefs.Gemini && !prefs.AntigravityModels && prefs.Codex)
            {
                void ClickOption(string name)
                {
                    var option=general.Children.OfType<CheckBox>().Single(o=>o.Content?.ToString()==name);
                    option.IsChecked=option.IsChecked!=true;
                    option.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
                }
                ClickOption("Gemini via Antigravity");
                ClickOption("Show Codex");
                Assert(google.IsVisible && !weeklyTitle.IsVisible && quotas.Count(q=>q.IsVisible)==2,"Gemini alone");
                ClickOption("Gemini via Antigravity");
                Assert(prefs.Gemini,"At least one quota group");
                ClickOption("Antigravity · Claude + GPT");
                await Task.Delay(150);
                Assert(quotas.All(q=>q.IsVisible) && google.Bounds.Width>0,"All Antigravity windows");
                var original=googleReport!;
                var reset=DateTimeOffset.UtcNow.AddHours(1).ToUnixTimeSeconds();
                googleReport=new(new() {
                    ["gemini-weekly"]=new(95,null,reset,false),
                    ["gemini-5h"]=new(75,null,reset,false),
                    ["3p-weekly"]=new(99,null,null,false),
                    ["3p-5h"]=new(null,null,reset,true)
                },DateTimeOffset.UtcNow);
                bool alerts=prefs.Alerts;
                prefs.Alerts=false;
                Observe();
                Assert(prefs.GoogleAlerts.Count==2 && prefs.GoogleAlerts["gemini-weekly"].Highest==95 &&
                    prefs.GoogleAlerts["gemini-5h"].Highest==75,"Independent Google thresholds with valid resets");
                prefs.Alerts=alerts;
                prefs.GoogleAlerts.Clear();
                googleReport=original;
                var saved=System.Text.Json.JsonSerializer.Deserialize<Preferences>(File.ReadAllText(path));
                Assert(saved is {Gemini:true,AntigravityModels:true,Codex:false},"Antigravity preferences persisted");
                ClickOption("Show Codex");
                ClickOption("Gemini via Antigravity");
                ClickOption("Antigravity · Claude + GPT");
                Assert(!google.IsVisible && prefs.Codex && !prefs.Claude,"Original providers restored");
            }
            Assert(tray!=null && tray.IsVisible && tray.Menu!.Items.Count>=(LocalUpdates.Enabled ? 6 : 5),"Tray");
            if(!LocalUpdates.Enabled)
            {
                Assert(!tray!.Menu!.Items.OfType<NativeMenuItem>().Any(i=>i.Header=="Check for local updates"),"No private update action");
                Directory.CreateDirectory(LocalUpdates.Inbox);
                var sample=new Package("99.0.0",LocalUpdates.Rid,new string('a',64));
                File.WriteAllText(Path.Combine(LocalUpdates.Inbox,LocalUpdates.Rid+".json"),System.Text.Json.JsonSerializer.Serialize(sample));
                Assert(LocalUpdates.Check(LocalUpdates.Inbox)==null,"Standard build ignores local manifest");
                try { LocalUpdates.Stage(sample,LocalUpdates.Inbox,root); Assert(false,"Unsigned package"); }
                catch(InvalidDataException){ Assert(true,"Standard build blocks private staging"); }
            }
            Assert(Icon!=null && tray!.Icon!=null,"Application and tray icons");
            if (OperatingSystem.IsMacOS())
                Assert(MacOSProperties.GetIsTemplateIcon(tray!) && tray!.Icon!=Icon,"Separate Mac template");
            prefs.CloseToTray=true;
            ApplyTrayMode();
            Assert(!OperatingSystem.IsWindows() || !ShowInTaskbar,"Tray-only mode");
            Assert(!OperatingSystem.IsMacOS() || MacDesktop.Accessory,"Accessory mode");
            var closeButton=this.GetVisualDescendants().OfType<Button>().Single(b=>AutomationProperties.GetName(b)=="Close");
            closeButton.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
            Assert(!IsVisible,"Close to tray");
            codex.Reading=null;
            schedule=new();
            timer.Interval=TimeSpan.FromMilliseconds(100);
            timer.Start();
            await Task.Delay(2200);
            timer.Stop();
            Assert(!IsVisible && codex.Reading?.used_percent==42,"Hidden polling");
            Assert(timer.Interval>TimeSpan.FromSeconds(10),"Reduced hidden wakeups");
            void Menu(string label)
            {
                var item=tray!.Menu!.Items.OfType<NativeMenuItem>().Single(i=>i.Header==label);
                var bridge=typeof(NativeMenuItem).GetInterface("INativeMenuItemExporterEventsImplBridge")!;
                bridge.GetMethod("RaiseClicked")!.Invoke(item,null);
            }
            Menu("Show LimitLoom");
            await Task.Delay(250);
            Assert(IsVisible,"Restore");
            if(settings.IsVisible)
            {
                Assert(timer.Interval>TimeSpan.FromSeconds(1),"Countdown paused in update settings");
                Toggle(false);
            }
            Assert(timer.Interval<=TimeSpan.FromSeconds(1),"Countdown resumed");
            Assert(!OperatingSystem.IsMacOS() || MacDesktop.Accessory,"Accessory after restore");
            prefs.CloseToTray=false;
            ApplyTrayMode();
            Assert(!OperatingSystem.IsMacOS() || !MacDesktop.Accessory,"Dock restored");
            Assert(ShowInTaskbar,"Taskbar restored");
            var h=new AlertHistory();
            var a=new Sample{used_percent=74,resets_at=100};
            Assert(!h.Observe(a,1),"Below threshold");
            foreach(var t in new[]{75,90,95})
            {
                a.used_percent=t;
                Assert(h.Observe(a,1) && !h.Observe(a,1),"Once at "+t);
            }
            a.resets_at=200;
            Assert(h.Observe(a,101) && !h.Observe(a,201),"Reset and expiry");
            Assert(Login.Entry("/a & b/app",true).Contains("&amp;") && Login.Entry("/a b/100%",false).Contains("100%%"),"Login escaping");
            Notify("Sample alert  ·  75% used");
            await Task.Delay(400);
            Assert(toast?.IsVisible==true,"Popup");
            toast?.Close();
            if(Environment.GetEnvironmentVariable("LIMITLOOM_UI_ONLY")=="1")
            {
                prefs.CloseToTray=true;
                ApplyTrayMode();
                Close();
                Menu("Quit LimitLoom");
                Assert(quitting && tray==null,"Quit while hidden");
                return;
            }
            if(Environment.GetEnvironmentVariable("LIMITLOOM_READY_TEST_SOURCE")==LocalUpdates.Current.ToString() || LocalUpdates.Current.ToString()=="1.3.0")
            {
                var p=LocalUpdates.Check(LocalUpdates.Inbox)!;
                Assert(p!=null,"New version");
                try { LocalUpdates.Stage(p! with {Sha256=new string('0',64)}, LocalUpdates.Inbox,root); Assert(false,"Bad digest"); }
                catch(InvalidDataException){Assert(true,"Bad digest rejected");}
                var invalid=Path.Combine(root,"invalid");
                Directory.CreateDirectory(invalid);
                var archive=Path.Combine(invalid,$"LimitLoom-{p!.Version}-{p.Platform}.zip");
                using(var z=ZipFile.Open(archive,ZipArchiveMode.Create)) z.CreateEntry("../escape");
                try {LocalUpdates.Stage(p with {Sha256=Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(archive)))},invalid,root); Assert(false,"Unsafe path");}
                catch(InvalidDataException){Assert(true,"Unsafe path rejected");}
                await LocalUpdates.Install(p);
                Assert(true,"Upgrade handoff");
            }
            else Assert(LocalUpdates.Check(LocalUpdates.Inbox)==null,"No duplicate upgrade");
        }
        catch(Exception ex){File.AppendAllText(report,ex.ToString());}
        finally{if(!quitting){quitting=true;Close();}}
    }
}
#endif
