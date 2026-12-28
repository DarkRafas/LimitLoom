using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using System.Text.Json;
using UsageTracking;
using static LimitLoom.Palette;

namespace LimitLoom;

internal sealed partial class Dashboard : Window, IDisposable
{
    const string Pin = "M5 1H19V3H17V10L21 14V16H13V23L11 21V16H3V14L7 10V3H5Z";
    const string Settings = "M1 5H5V2H8V5H23V7H8V10H5V7H1Z M1 16H16V13H19V16H23V18H19V21H16V18H1Z";
    const string Exit = "M2 4L4 2L12 10L20 2L22 4L14 12L22 20L20 22L12 14L4 22L2 20L10 12Z";
    const string Mini = "M2 11H22V14H2Z";
    const string CodexMark = "M2 5L4 3L13 12L4 21L2 19L9 12Z M12 18H23V21H12Z";
    const string ClaudeMark = "M11 0H13V9L19 3L21 5L15 11H24V13H15L21 19L19 21L13 15V24H11V15L5 21L3 19L9 13H0V11H9L3 5L5 3L11 9Z";
    const string Logo = "M1 4L5 1L23 19L19 23Z M1 14L5 11L13 19L9 23Z M11 4L15 1L23 9L19 13Z";
    readonly string path = Path.Combine(LocalFiles.Root, "desktop.json");
    readonly Preferences prefs;
    readonly ProviderRow codex = new("Codex", CodexMark, Ink("#90CAFF"), null);
    readonly ProviderRow claude;
    readonly TextBlock weeklyTitle=Text("WEEKLY USAGE",10,Muted,true);
    readonly Border separator = new() { Height = 1, Background = Line };
    readonly StackPanel rows = new(), settings = new() { Spacing = 6, Margin = new(0,12) };
    readonly TextBlock status = Text("Checking local reports", 11, Muted);
    readonly Button pin;
    readonly bool demo, capture, forceDock;
    readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromSeconds(1) };
    readonly DateTimeOffset sampleNow = DateTimeOffset.Now;
    bool busy;
    PollSchedule schedule=new();
    RegisteredWaitHandle? showRegistration;
    bool stopped;
    bool LocalDueNeeded => prefs.Claude || (prefs.Codex && (!Online || accountFailed));
    bool CountdownVisible => IsVisible && WindowState!=WindowState.Minimized && rows.IsVisible && !prefs.Compact;
    void ScheduleTick()
    {
        var now=DateTimeOffset.UtcNow;
        var delay=schedule.Delay(now,CountdownVisible,Online,LocalDueNeeded);
        if(GoogleEnabled && googleDue>now && googleDue-now<delay)
            delay=googleDue-now;
        timer.Interval=delay<TimeSpan.FromMilliseconds(50) ? TimeSpan.FromMilliseconds(50) : delay;
    }

    void Tick()
    {
        var now=DateTimeOffset.UtcNow;
        if(IsVisible && rows.IsVisible && WindowState!=WindowState.Minimized)
        {
            if(GoogleEnabled && !prefs.Compact) ShowGoogle(now);
            if(prefs.Codex) codex.Tick(now,prefs.Compact);
            if(prefs.Claude) claude.Tick(now,prefs.Compact);
        }
        if(GoogleEnabled && (now>=googleDue || googleDue-now>PollSchedule.AccountInterval)) _=ReadGoogle();
        if(!busy && schedule.Due(now,Online && !signingIn,LocalDueNeeded)) _=Read();
        ScheduleTick();
    }

    void RecoverPosition()
    {
        if(stopped || !IsVisible || WindowState==WindowState.Minimized) return;
        var pos=Position;
        if(Screens.All.Any(s=>s.WorkingArea.Contains(pos) &&
            s.WorkingArea.Contains(new PixelPoint(pos.X+(int)(Width*s.Scaling)-1,pos.Y+48)))) return;
        var primary=Screens.Primary;
        if(primary==null) return;
        var area=primary.WorkingArea;
        Position=new PixelPoint(area.X+Math.Max(0,area.Width-(int)(Width*primary.Scaling)-16),area.Y+16);
    }

    public Dashboard(string[] args)
    {
        forceDock = args.Contains("--dock");
        if (OperatingSystem.IsMacOS() && Application.Current?.TryGetFeature(typeof(IActivatableLifetime)) is IActivatableLifetime lifetime)
            lifetime.Activated += (_,e) => { if (started && !quitting && e.Kind == ActivationKind.Reopen) Restore(); };
        if (OperatingSystem.IsMacOS())
            Activated += (_,_) => Dispatcher.UIThread.Post(() => { if(started && tray!=null) ApplyTrayMode(); });
        capture = args.Contains("--capture");
        demo = capture || args.Contains("--demo");
        bool firstRun=!demo && !File.Exists(path);
        prefs = firstRun ? new Preferences { Claude=false, Alerts=true } : new();
        if (!demo && File.Exists(path))
            try { prefs = JsonSerializer.Deserialize<Preferences>(File.ReadAllText(path)) ?? new(); }
            catch (Exception e) when (e is IOException or JsonException or UnauthorizedAccessException)
            { status.Text = "Settings unavailable"; }
        prefs.CodexUsage ??= new();
        prefs.ClaudeUsage ??= new();
        prefs.GoogleAlerts ??= new();
        if (!prefs.Codex && !prefs.Claude && !GoogleEnabled) prefs.Codex = true;
        Title = "LimitLoom";
        Width = 350;
        SizeToContent = SizeToContent.Height;
        CanResize = false;
        SystemDecorations = SystemDecorations.None;
        TransparencyLevelHint = [WindowTransparencyLevel.Transparent];
        Background = Brushes.Transparent;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        if (prefs.X is int x && prefs.Y is int y && Screens.All.Any(s =>
            s.WorkingArea.Contains(new PixelPoint(x,y)) && s.WorkingArea.Contains(new PixelPoint(x+(int)(Width*s.Scaling),y+50))))
        {
            WindowStartupLocation = WindowStartupLocation.Manual;
            Position = new(x,y);
        }
        var body = new StackPanel { Margin = new(18,13,18,10) };
        var brand = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 9, Background = Brushes.Transparent };
        brand.Children.Add(new PathIcon { Data = Geometry.Parse(Logo), Width = 22, Height = 22, Foreground = Violet });
        brand.Children.Add(Text("LimitLoom", 17, White, true));
        brand.PointerPressed += (_,e) => { if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) BeginMoveDrag(e); };
        var actions = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 2 };
        pin = Palette.Action("Always on top", Pin, () => { prefs.Pinned = !prefs.Pinned; RenderState(); Save(); });
        actions.Children.Add(pin);
        actions.Children.Add(Palette.Action("Preferences", Settings, () => Toggle(!settings.IsVisible)));
        actions.Children.Add(Palette.Action("Minimize", Mini, () => {
            if (!ShowInTaskbar && tray != null) Hide();
            else WindowState = WindowState.Minimized;
        }));
        actions.Children.Add(Palette.Action("Close", Exit, Close));
        body.Children.Add(Pair(brand,actions));
        var label = weeklyTitle;
        label.LetterSpacing = 1.5;
        label.Margin = new(0,15,0,0);
        rows.Children.Add(label);
        claude = new("Claude", ClaudeMark, Ink("#FFB58F"), () => Toggle(true,true));
        rows.Children.Add(codex);
        rows.Children.Add(separator);
        rows.Children.Add(claude);
        AddGoogle();
        body.Children.Add(new ScrollViewer { Content=rows, MaxHeight=510 });
        settings.IsVisible = false;
        settings.Children.Add(Pair(Text("Preferences", 16, White, true),
            Palette.Action("About",null,()=>ShowInfo("About"))));
        welcome.IsVisible=firstRun;
        welcome.Children.Add(Text("Welcome to LimitLoom",15,Violet,true));
        welcome.Children.Add(Paragraph("Start with local weekly reports. For usage across devices, enable your Codex account below. You can change this anytime."));
        welcome.Children.Add(Pair(Palette.Action("Privacy",null,()=>ShowInfo("PRIVACY")),
            Palette.Action("View dashboard",null,()=>Toggle(false))));
        general.Children.Add(welcome);
        var compact = new CheckBox { Content = "Compact view", IsChecked = prefs.Compact };
        var showCodex = new CheckBox { Content = "Show Codex", IsChecked = prefs.Codex };
        var showClaude = new CheckBox { Content = "Show Claude Code", IsChecked = prefs.Claude };
        var gemini = new CheckBox { Content="Gemini via Antigravity", IsChecked=prefs.Gemini };
        var other = new CheckBox { Content="Antigravity · Claude + GPT", IsChecked=prefs.AntigravityModels };
        foreach (var check in new[] { compact, showCodex, showClaude, gemini, other })
        {
            general.Children.Add(check);
            check.Click += (_,_) => {
                if (showCodex.IsChecked != true && showClaude.IsChecked != true && gemini.IsChecked != true && other.IsChecked != true) check.IsChecked = true;
                prefs.Compact = compact.IsChecked == true;
                bool changed = prefs.Codex != (showCodex.IsChecked == true);
                prefs.Codex = showCodex.IsChecked == true;
                bool claudeChanged=prefs.Claude!=(showClaude.IsChecked==true);
                prefs.Claude = showClaude.IsChecked == true;
                if(check==gemini || check==other)
                {
                    prefs.Gemini=gemini.IsChecked==true;
                    prefs.AntigravityModels=other.IsChecked==true;
                    GoogleChanged();
                }
                if(changed) ResetAccount();
                else if(claudeChanged) _=Read();
                RenderState(); Save();
            };
        }
        general.Children.Add(Paragraph("Both Antigravity options check Google online every two minutes. Install the official agy CLI and sign in separately. Run agy usage --json to check compatibility."));
        AddPreferences();
        settings.Children.Add(general);
        settings.Children.Add(help);
        settings.Children.Add(info);
        help.Children.Add(Text("Claude Code setup", 14, White, true));
        var guide = Text("Requires Python 3.8+. Copy the statusLine entry into ~/.claude/settings.json. Preserve any existing status line. Restart Claude Code and send a request.", 12, Muted);
        guide.TextWrapping = TextWrapping.Wrap;
        guide.LineHeight = 18;
        help.Children.Add(guide);
        var copy = Palette.Action("Copy statusLine JSON", null, () => _ = CopySetup());
        help.Children.Add(Pair(copy,Palette.Action("Back", null, () => Toggle(true))));
        body.Children.Add(new ScrollViewer { Content=settings, MaxHeight=480 });
        body.Children.Add(new Border { Height=1, Background=Line });
        var foot = Pair(status, Palette.Action("Refresh", null, () => _ = Read(true)));
        foot.Margin = new(0,6,0,0);
        body.Children.Add(foot);
        Content = new Border { Child=body, CornerRadius=new(20), BorderThickness=new(1),
            BorderBrush=Ink("#434254"), Background=Ink("#171720") };
        KeyDown += (_,e) => { if (e.Key == Key.Escape) Toggle(false); };
        Opened += async (_,_) => {
            if(started)return;
            started=true;
            Screens.Changed+=OnScreensChanged;
            if(App.ShowSignal is { } signal)
                showRegistration=ThreadPool.RegisterWaitForSingleObject(signal,(_,_) =>
                    Dispatcher.UIThread.Post(()=>{ if(!stopped) Restore(); }),null,Timeout.Infinite,false);
            if(!capture)
            {
                try { SetupTray(); ApplyTrayMode(); }
                catch { tray?.Dispose();tray=null; ApplyTrayMode(); }
            }
            RenderState();
            if(firstRun) Toggle(true);
            await Read();
            if(stopped)return;
            if(!demo && prefs.CheckUpdates)CheckUpdates(false);
            if(!demo) LocalUpdates.Ready();
#if TEST_MILESTONE
            await RunChecks();
            return;
#else
            if (capture)
            {
                await Task.Delay(800);
                Capture("LimitLoom.png");
                prefs.Compact = true; RenderState();
                await Task.Delay(800);
                Capture("LimitLoom-compact.png");
                Toggle(true);
                await Task.Delay(800);
                Capture("LimitLoom-settings.png");
                Close();
            }
            else timer.Start();
#endif
        };
        timer.Tick += (_,_) => Tick();
        PropertyChanged += (_,e) => {
            if(started && !stopped && (e.Property==WindowStateProperty || e.Property==IsVisibleProperty))
            {
                ScheduleTick();
                if(CountdownVisible) RenderState();
            }
        };
        Closing += (_,e) => {
            if(installing){e.Cancel=true;return;}
            if(WindowState==WindowState.Normal){prefs.X=Position.X;prefs.Y=Position.Y;}
            if(!handoff) Save();
            if(!quitting && prefs.CloseToTray && tray?.IsVisible==true && e.CloseReason==WindowCloseReason.WindowClosing)
            {e.Cancel=true;Hide();return;}
            stopped=true;
            Screens.Changed-=OnScreensChanged;
            showRegistration?.Unregister(null);
            Dispose();timer.Stop();toast?.Close();tray?.Dispose();tray=null;
        };
    }

    void OnScreensChanged(object? sender,EventArgs args) => Dispatcher.UIThread.Post(RecoverPosition);

    void Capture(string filename)
    {
        var view = (Border)Content!;
        using var image = new RenderTargetBitmap(new PixelSize((int)view.Bounds.Width*2,(int)view.Bounds.Height*2),new Vector(192,192));
        image.Render(view);
        image.Save(filename);
    }

    void Toggle(bool open,bool setup=false)
    {
        info.IsVisible=false;
        if(!open && welcome.IsVisible) { welcome.IsVisible=false; Save(); }
        general.IsVisible=!setup; help.IsVisible=setup;
        settings.IsVisible = open;
        rows.IsVisible = !open;
        if(!open)RenderState();
        ScheduleTick();
    }

    static readonly JsonSerializerOptions SetupJson=new(){WriteIndented=true};
    async Task CopySetup()
    {
        var script = Path.Combine(AppContext.BaseDirectory, "claude_status.py").Replace('\\','/');
        if (script.IndexOfAny(['"', '$', '`', '\n','\r']) >= 0 || !File.Exists(script) || Clipboard == null)
        { status.Text = "Check the adapter path"; return; }
        var command = (OperatingSystem.IsWindows() ? "python" : "python3") + " \"" + script + "\"";
        try
        {
            await Clipboard.SetTextAsync(JsonSerializer.Serialize(new { statusLine = new { type = "command", command } },
                SetupJson));
            status.Text = "Copied setup JSON";
        }
        catch { status.Text = "Clipboard unavailable"; }
    }

    void Save()
    {
        if (demo) return;
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            LocalFiles.Write(path,JsonSerializer.Serialize(prefs));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { status.Text = "Could not save preferences"; }
    }

    void RenderState()
    {
        Topmost = prefs.Pinned;
        ((PathIcon)pin.Content!).Foreground = prefs.Pinned ? Violet : Muted;
        weeklyTitle.IsVisible=prefs.Codex || prefs.Claude;
        ShowGoogle(DateTimeOffset.Now);
        codex.IsVisible = prefs.Codex;
        claude.IsVisible = prefs.Claude;
        separator.IsVisible = prefs.Codex && prefs.Claude;
        var now = capture ? sampleNow : DateTimeOffset.Now;
        if(prefs.Codex) codex.Refresh(now,prefs.Compact);
        if(prefs.Claude) claude.Refresh(now,prefs.Compact);
        ScheduleTick();
    }

    readonly TextBlock accountInfo=Text("Codex checks online every 2 minutes.",11,Muted);
    Grid? accountPanel;
    CancellationTokenSource accountStop=new();

    Sample? accountReading,localReading;
    bool retry,signingIn,accountFailed;
    bool Online => prefs.Codex && prefs.CodexOnline && !demo && !LocalFiles.TestMode;

    bool disposed;
    public void Dispose()
    {
        if(disposed) return;
        disposed=true;
        googleRequest?.Cancel();
        DisposeAccount();
    }

    void DisposeAccount()
    {
        accountStop.Cancel();
        accountStop.Dispose();
    }

    void ResetAccount()
    {
        DisposeAccount();
        accountStop=new();
        schedule=new();
        accountReading=null;
        codex.Reading=null;
        accountInfo.Text="Checking weekly usage…";
        accountFailed=false;
        if(accountPanel!=null) accountPanel.IsVisible=Online;
        _=Read(true);
    }

    async Task SignIn()
    {
        if(stopped || !Online || signingIn) return;
        var client=CodexAccount.Client();
        if(client==null) { accountInfo.Text=ClientHelp; return; }
        DisposeAccount();
        accountStop=new();
        var token=accountStop.Token;
        signingIn=true;
        accountInfo.Text="Finish sign-in in your browser.";
        bool success=await CodexAccount.LoginAsync(client,token);
        signingIn=false;
        if(token.IsCancellationRequested) return;
        if(!success) { accountInfo.Text="Sign-in did not finish. Try again."; return; }
        ResetAccount();
    }

    async Task Read(bool manual=false)
    {
        if(stopped)return;
        if(GoogleEnabled && (manual || googleDue==default)) _=ReadGoogle();
        if (busy) { retry |= manual; return; }
        schedule.StartLocal(DateTimeOffset.UtcNow);
        busy = true;
        try
        {
            if (demo || LocalFiles.TestMode)
            {
                codex.Reading = new Sample { used_percent=42, resets_at=sampleNow.AddSeconds(273601).ToUnixTimeSeconds(),stamp=sampleNow.UtcDateTime };
                claude.Reading = new Sample { used_percent=81.5, resets_at=sampleNow.AddSeconds(112870).ToUnixTimeSeconds(),stamp=sampleNow.UtcDateTime };
                status.Text = "Preview  ·  Sample readings";
            }
            else
            {
                var token=accountStop.Token;
                await Task.WhenAll(ReadCodex(manual,token),
                    prefs.Claude ? Load(claude,Providers.ReadClaude) : Task.CompletedTask);
                if(token.IsCancellationRequested) return;
                Observe();
            }
            if(IsVisible) RenderState();
            else ScheduleTick();
        }
        finally
        {
            busy=false;
            if(retry && !accountStop.IsCancellationRequested) { retry=false; _=Read(true); }
        }
    }

    async Task ReadCodex(bool manual,CancellationToken token)
    {
        if(!prefs.Codex) { status.Text=GoogleEnabled ? "Antigravity · every 2 min" : "Local reports"; return; }
        var requested=DateTimeOffset.UtcNow;
        if(Online && !signingIn && (manual || schedule.AccountDue(requested)))
        {
            status.Text="Checking Codex account…";
            accountInfo.Text="Checking weekly usage…";
            var client=CodexAccount.Client();
            var fresh=client==null ? null : await CodexAccount.ReadAsync(client,token);
            if(token.IsCancellationRequested) return;
            schedule.AccountResult(requested,fresh!=null);
            accountFailed=fresh==null;
            if(fresh!=null) accountReading=fresh;
            accountInfo.Text=client==null ? ClientHelp :
                fresh==null ? "Check connection or sign in. Retrying automatically." :
                $"Connected · {fresh.stamp.ToLocalTime():HH:mm:ss} · every 2 min";
        }
        var now=DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        bool active=Online && accountReading!=null && accountReading.resets_at>now;
        bool localError=false;
        if(!active || accountFailed)
        {
            var since=localReading?.stamp ?? DateTime.MinValue;
            try { localReading=await Task.Run(()=>Providers.ReadLatest(since)) ?? localReading; }
            catch(Exception e) when(e is IOException or UnauthorizedAccessException) { localError=true; }
            if(token.IsCancellationRequested) return;
        }
        bool useAccount=active && (!accountFailed || localReading==null ||
            localReading.resets_at<=now || localReading.stamp<=accountReading!.stamp);
        codex.Reading=useAccount ? accountReading : localReading;
        codex.Failed=useAccount ? accountFailed : localError;
        string source=useAccount ? (accountFailed ? "Last account" : "Account") :
            Online ? "Local fallback" : "Local report";
        status.Text=signingIn ? "Waiting for sign-in…" :
            codex.Reading is { } r ? $"{source}  ·  {r.stamp.ToLocalTime():MMM d, HH:mm:ss}" :
            Online ? "Account unavailable · Preferences" :
            localError ? "Cannot read local Codex reports" : "No local Codex report yet";
    }

    static async Task Load(ProviderRow row, Func<Sample?> read)
    {
        try { row.Reading = await Task.Run(read) ?? row.Reading; row.Failed = false; }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { row.Failed = true; }
    }
}
