using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform;
using Avalonia.Threading;
using UsageTracking;
using static LimitLoom.Palette;

namespace LimitLoom;

internal sealed partial class Dashboard
{
    TrayIcon? tray;
    Window? toast;
    readonly StackPanel general = new(){Spacing=3}, help = new(){Spacing=8};
    readonly TextBlock updateStatus=Text("Local packages only",11,Muted);
    readonly Button install = new(){IsVisible=false,Content="Install and restart",HorizontalAlignment=HorizontalAlignment.Stretch};
    Package? pending;
    bool installing, started, quitting, handoff;

    void ApplyTrayMode()
    {
        if (OperatingSystem.IsMacOS())
            MacDesktop.TrayOnly(!forceDock && prefs.CloseToTray && tray?.IsVisible == true);
        if (OperatingSystem.IsWindows())
            ShowInTaskbar = !(prefs.CloseToTray && tray?.IsVisible == true);
    }

    void Restore()
    {
        if(!IsVisible) Show();
        RenderState();
        RecoverPosition();
        if(!busy && schedule.Due(DateTimeOffset.UtcNow,Online && !signingIn,LocalDueNeeded)) _=Read();
        WindowState=WindowState.Normal;
        Activate();
        if (OperatingSystem.IsMacOS()) ApplyTrayMode();
    }

    void SetupTray()
    {
        static WindowIcon LoadIcon(string name)
        {
            using var stream=AssetLoader.Open(new Uri($"avares://LimitLoom/Assets/{name}.png"));
            return new WindowIcon(stream);
        }
        Icon=LoadIcon("LimitLoom");
        var statusIcon=OperatingSystem.IsMacOS() ? LoadIcon("MenuTemplate") : Icon;
        var menu=new NativeMenu();
        void Item(string title,Action click)
        {
            var item=new NativeMenuItem(title);
            item.Click+=(_,_)=>click();
            menu.Items.Add(item);
        }
        Item("Show LimitLoom",Restore);
        Item("Hide widget",Hide);
        Item("Refresh usage",()=>_ = Read(true));
        Item("Preferences",()=>{ Restore(); Toggle(true); });
        if(LocalUpdates.Enabled) Item("Check for local updates",()=>{ Restore(); CheckUpdates(true); });
        menu.Items.Add(new NativeMenuItemSeparator());
        Item("Quit LimitLoom",()=>{quitting=true;Close();});
        tray=new TrayIcon{Icon=statusIcon,Menu=menu,ToolTipText="LimitLoom"};
        if (OperatingSystem.IsMacOS()) MacOSProperties.SetIsTemplateIcon(tray,true);
        tray.IsVisible=true;
        tray.Clicked+=(_,_)=>Restore();
        TrayIcon.SetIcons(Application.Current!,new TrayIcons{tray});
    }

    void Notify(string message)
    {
        toast?.Close();
        var content=new StackPanel{Spacing=5,Margin=new(16,12)};
        content.Children.Add(Text("LimitLoom  /  Usage alert",12,Violet,true));
        var body=Text(message,14,White,true);
        body.TextWrapping=TextWrapping.Wrap;
        content.Children.Add(body);
        var popup=new Window{Width=312,SizeToContent=SizeToContent.Height,ShowActivated=false,
            CanResize=false,Topmost=true,ShowInTaskbar=false,SystemDecorations=SystemDecorations.None,
            Background=Brushes.Transparent,TransparencyLevelHint=[WindowTransparencyLevel.Transparent],
            Content=new Border{Child=content,Background=Ink("#21212D"),CornerRadius=new(14),
                BorderThickness=new(1),BorderBrush=Ink("#57516B")}};
        var screen=Screens.ScreenFromWindow(this)??Screens.Primary;
        if(screen!=null) popup.Position=new PixelPoint(screen.WorkingArea.Right-(int)(332*screen.Scaling),
            screen.WorkingArea.Bottom-(int)((128+message.Count(c=>c=='\n')*40)*screen.Scaling));
        popup.PointerPressed+=(_,_)=>{popup.Close();Restore();};
        popup.Closed+=(_,_)=>{if(toast==popup)toast=null;};
        toast=popup;
        popup.Show();
        DispatcherTimer.RunOnce(()=>{if(popup.IsVisible)popup.Close();},TimeSpan.FromSeconds(8));
    }

    void Observe()
    {
        var now=DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        var notices=new List<string>();
        bool changed=false;
        void Update(ProviderRow row,string name,bool enabled,AlertHistory history)
        {
            var a=row.Reading;
            if(!enabled || row.Failed || a==null)return;
            var previous=history.Reset;
            var crossed=history.Observe(a,now);
            changed |= crossed || previous!=history.Reset;
            if(enabled && crossed && prefs.Alerts) notices.Add($"{name}  ·  {a.used_percent:0.##}% used");
        }
        Update(codex,"Codex",prefs.Codex,prefs.CodexUsage);
        Update(claude,"Claude",prefs.Claude,prefs.ClaudeUsage);
        var summaries=new List<string>();
        foreach(var line in quotas)
        {
            if(!Enabled(line) || googleReport?.Values.GetValueOrDefault(line.Id) is not { Used: double used } q) continue;
            if(q.Reset<=now) continue;
            if(line.Id.EndsWith("-weekly",StringComparison.Ordinal))
                summaries.Add($"{(line.Gemini?"Gemini":"AG Claude/GPT")} {used:0.#}%");
            if(q.Reset is not long reset) continue;
            if(!prefs.GoogleAlerts.TryGetValue(line.Id,out var history) || history==null)
                prefs.GoogleAlerts[line.Id]=history=new();
            var previous=history.Reset;
            bool crossed=history.Observe(new Sample{used_percent=used,resets_at=reset},now);
            changed |= crossed || previous!=history.Reset;
            if(crossed && prefs.Alerts) notices.Add($"Antigravity · {line.Title} · {used:0.##}%");
        }
        if(changed) Save();
        if(notices.Count>0) Notify(string.Join("\n",notices));
        if(tray!=null)
        {
            string Summary(string name,Sample? s)=> s!=null && s.resets_at>now ? $"{name} {s.used_percent:0.##}%" : name+" —";
            tray.ToolTipText="LimitLoom · "+string.Join(" · ",new[]{prefs.Codex?Summary("Codex",codex.Reading):null,
                prefs.Claude?Summary("Claude",claude.Reading):null}.Where(x=>x!=null).Concat(summaries));
        }
    }

    void AddPreferences()
    {
        CheckBox Option(string text,bool value,Action<bool> action)
        {
            var box=new CheckBox{Content=text,IsChecked=value,MinHeight=29,FontSize=13};
            box.Click+=(_,_)=>{action(box.IsChecked==true);Save();};
            return box;
        }
        var online=Option("Use Codex account online",prefs.CodexOnline,enabled=>{
            prefs.CodexOnline=enabled;
            ResetAccount();
        });
        online.IsEnabled=!demo && !LocalFiles.TestMode;
        general.Children.Add(online);
        general.Children.Add(Paragraph("Online mode asks the Codex client for account limits every two minutes. Local mode reads reports on this device."));
        var signIn=Palette.Action("Sign in",null,()=>_ = SignIn());
        accountInfo.TextWrapping=TextWrapping.Wrap;
        accountInfo.MaxWidth=205;
        accountInfo.HorizontalAlignment=HorizontalAlignment.Left;
        accountPanel=Pair(accountInfo,signIn);
        accountPanel.IsVisible=prefs.CodexOnline && prefs.Codex;
        general.Children.Add(accountPanel);
        general.Children.Add(new Border{Height=1,Background=Line,Margin=new(0,4)});
        var alerts=Option("Alerts at 75%, 90% and 95%",prefs.Alerts,b=>prefs.Alerts=b);
        general.Children.Add(Pair(alerts,Palette.Action("Test",null,()=>Notify("Sample alert  ·  75% used"))));
        var login=new CheckBox{Content="Launch at login",IsEnabled=!demo && !LocalFiles.TestMode,MinHeight=29,FontSize=13};
        try {login.IsChecked=!demo && Login.Enabled();} catch {login.IsEnabled=false;}
        login.Click+=(_,_)=>{
            try { Login.Set(login.IsChecked==true);login.IsChecked=Login.Enabled(); }
            catch { login.IsChecked=login.IsChecked!=true; status.Text="Cannot change login setting"; }
        };
        general.Children.Add(login);
        general.Children.Add(Option("Close to tray",prefs.CloseToTray,b=>{prefs.CloseToTray=b;ApplyTrayMode();}));
        general.Children.Add(Palette.Action("Claude Code setup",null,()=>Toggle(true,true)));
        general.Children.Add(new Border{Height=1,Background=Line,Margin=new(0,4)});
        if(LocalUpdates.Enabled)
        {
            general.Children.Add(Pair(Text($"Local updates  ·  {LocalUpdates.Current}",13,White,true),
                Palette.Action("Check",null,()=>CheckUpdates(true))));
            general.Children.Add(Option("Check local folder on launch",prefs.CheckUpdates,b=>prefs.CheckUpdates=b));
            updateStatus.TextWrapping=TextWrapping.Wrap;
            updateStatus.Margin=new(0,3);
            general.Children.Add(updateStatus);
            install.Click+=async (_,_)=>{
                if(pending==null || installing || demo)return;
                installing=true;install.IsEnabled=false;
                updateStatus.Text="Verifying package and starting update…";
                Save();
                try
                {
                    await LocalUpdates.Install(pending);
                    installing=false;handoff=true;quitting=true;Close();
                }
                catch
                {
                    installing=false;
                    install.IsEnabled=true;
                    updateStatus.Text="Update failed. Check the package and try again. Current version retained.";
                }
            };
            general.Children.Add(install);
        }
        general.Children.Add(Pair(Palette.Action("Quit",null,()=>{quitting=true;Close();}),
            Palette.Action("Done",null,()=>Toggle(false))));
    }

    void CheckUpdates(bool manual)
    {
        if(installing)return;
        if(manual)Toggle(true);
        if(demo){updateStatus.Text="Update checks are disabled in preview mode.";return;}
        pending=null;
        install.IsVisible=false;
        try
        {
            pending=LocalUpdates.Check(LocalUpdates.Inbox);
            if(pending==null){updateStatus.Text="No newer build in ~/.limitloom/updates";return;}
            Toggle(true);
            install.IsVisible=true;
            updateStatus.Text=$"Version {pending.Version} · {pending.Platform}\nOnly install packages you trust. SHA-256 checks integrity, not publisher identity.";
        }
        catch {updateStatus.Text="Could not read the local update manifest.";}
    }
}
