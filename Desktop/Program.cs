using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Themes.Fluent;
using Avalonia.Styling;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using Avalonia.Input;
using Avalonia.Layout;
using System.Text.Json;
using UsageTracking;

namespace LimitLoom;

internal sealed class App : Application
{
    internal static EventWaitHandle? ShowSignal { get; private set; }

    [STAThread]
    static int Main(string[] args)
    {
        if(LocalUpdates.Redirect(args))return 0;
        // Separate versions can overlap briefly during an approved local update.
        bool guard = OperatingSystem.IsMacOS() && !args.Contains("--demo") && !args.Contains("--capture");
        using var instance = guard ? MacDesktop.ClaimInstance() : null;
        if (guard && instance == null) return 0;
        // A second Windows launch restores a hidden widget for this user.
        // A local update needs a separate instance until it acknowledges startup.
        bool first=true;
        using var signal=OperatingSystem.IsWindows() && !args.Contains("--demo") &&
            !args.Contains("--capture") && !LocalFiles.TestMode
            ? new EventWaitHandle(false,EventResetMode.AutoReset,"LimitLoom.Show."+LocalUpdates.Current,
                new NamedWaitHandleOptions { CurrentUserOnly=true,CurrentSessionOnly=true },out first)
            : null;
        if(!first) { signal!.Set(); return 0; }
        ShowSignal=signal;
        var builder = AppBuilder.Configure<App>().UsePlatformDetect().WithInterFont();
        if (OperatingSystem.IsMacOS() && guard && !args.Contains("--dock"))
            builder.With(new MacOSPlatformOptions { ShowInDock = false });
        return builder.StartWithClassicDesktopLifetime(args);
    }

    public override void Initialize()
    {
        Styles.Add(new FluentTheme());
        RequestedThemeVariant = ThemeVariant.Dark;
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            desktop.MainWindow = new Dashboard(desktop.Args ?? []);
        base.OnFrameworkInitializationCompleted();
    }
}

internal sealed class Preferences
{
    public bool CheckUpdates { get; set; } = true;
    public bool CloseToTray { get; set; }
    public bool Alerts { get; set; }
    public AlertHistory CodexUsage { get; set; } = new();
    public AlertHistory ClaudeUsage { get; set; } = new();
    public bool Compact { get; set; }
    public bool Pinned { get; set; }
    public bool Codex { get; set; } = true;
    public bool CodexOnline { get; set; }
    public bool Gemini { get; set; }
    public bool AntigravityModels { get; set; }
    public Dictionary<string,AlertHistory> GoogleAlerts { get; set; } = new();
    public bool Claude { get; set; } = true;
    public int? X { get; set; }
    public int? Y { get; set; }
}

internal static class Palette
{
    public static IBrush Ink(string color) => Brush.Parse(color);
    public static readonly IBrush White = Ink("#F4F4FA"), Muted = Ink("#A5A6BA"),
        Violet = Ink("#B6A4FF"), Line = Ink("#30303F"), Mint = Ink("#64E1BE");
    public static TextBlock Text(string value, double size, IBrush color, bool bold = false) =>
        new() { Text = value, FontSize = size, Foreground = color,
            VerticalAlignment = VerticalAlignment.Center,
            FontWeight = bold ? FontWeight.SemiBold : FontWeight.Normal };
    public static Grid Pair(Control left, Control right)
    {
        var grid = new Grid { ColumnDefinitions = new("*,Auto") };
        grid.Children.Add(left);
        Grid.SetColumn(right, 1);
        grid.Children.Add(right);
        return grid;
    }
    public static Button Action(string title, string? path, Action click)
    {
        var button = new Button {
            Content = path == null ? Text(title, 12, Violet, true) :
                new PathIcon { Foreground = Muted, Data = Geometry.Parse(path), Width = 15, Height = 15 },
            Foreground = Muted, Background = Brushes.Transparent, BorderThickness = new(0),
            Height = 30, Padding = new(6, 2), CornerRadius = new(7),
            VerticalContentAlignment = VerticalAlignment.Center,
            HorizontalContentAlignment = HorizontalAlignment.Center,
            Cursor = new Cursor(StandardCursorType.Hand) };
        ToolTip.SetTip(button, title);
        Avalonia.Automation.AutomationProperties.SetName(button, title);
        button.Click += (_, _) => click();
        return button;
    }
}

internal sealed class Meter : Control
{
    double? value;
    IBrush tint = Palette.Mint;
    public Meter() => Height = 8;
    public void Set(double? percent, IBrush color)
    {
        if (value == percent && tint == color) return;
        value = percent;
        tint = color;
        InvalidateVisual();
    }
    public override void Render(DrawingContext context)
    {
        double step = (Bounds.Width + 2) / 32;
        for (int i = 0; i < 32; i++)
        {
            var segment = new Rect(i * step, 0, Math.Max(0, step - 2), 8);
            context.DrawRectangle(Palette.Line, null, segment, 2, 2);
            var fraction = Math.Clamp(value.GetValueOrDefault() * .32 - i, 0, 1);
            if (fraction > 0)
                context.DrawRectangle(tint, null, segment.WithWidth(segment.Width * fraction), 2, 2);
        }
    }
}

internal sealed class ProviderRow : StackPanel
{
    readonly TextBlock percent = Palette.Text("", 21, Palette.White, true);
    readonly TextBlock left = Palette.Text("", 12, Palette.Muted);
    readonly TextBlock countdown = Palette.Text("", 12, Palette.White);
    readonly Meter meter = new();
    readonly Grid details;
    readonly string provider;
    readonly Button? setup;
    public Sample? Reading;
    public bool Failed;

    public ProviderRow(string name, string symbol, IBrush color, Action? help)
    {
        provider = name;
        Spacing = 10;
        Margin = new(0, 15);
        var title = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 9 };
        title.Children.Add(new Border { Width = 28, Height = 28, CornerRadius = new(8),
            Background = color, Child = new PathIcon { Data = Geometry.Parse(symbol),
                Width = 17, Height = 17, Foreground = Palette.Ink("#181825") } });
        title.Children.Add(Palette.Text(name, 15, Palette.White, true));
        var end = new StackPanel { Orientation = Orientation.Horizontal };
        if (help != null) { setup = Palette.Action("Set up Claude", null, help); end.Children.Add(setup); }
        end.Children.Add(percent);
        Children.Add(Palette.Pair(title, end));
        Children.Add(meter);
        countdown.Width = 179;
        countdown.TextAlignment = TextAlignment.Right;
        details = Palette.Pair(left, countdown);
        Children.Add(details);
    }

    static readonly IBrush High=Palette.Ink("#FF8998"), Warning=Palette.Ink("#FFC176");

    public void Tick(DateTimeOffset now, bool compact)
    {
        if(Reading==null || percent.Text=="—") return;
        var leftUntilReset=DateTimeOffset.FromUnixTimeSeconds(Reading.resets_at)-now;
        if(leftUntilReset<=TimeSpan.Zero) { Refresh(now,compact); return; }
        if(!compact) UpdateCountdown(leftUntilReset);
    }

    void UpdateCountdown(TimeSpan t) =>
        countdown.Text = $"Resets in {t.Days}d {t.Hours:00}:{t.Minutes:00}:{t.Seconds:00}";

    public void Refresh(DateTimeOffset now, bool compact)
    {
        details.IsVisible = !compact;
        Margin = new(0, compact ? 9 : 15);
        var a = Reading;
        var valid = a != null && a.resets_at > now.ToUnixTimeSeconds();
        if (setup != null) setup.IsVisible = a == null;
        percent.IsVisible = setup == null || a != null;
        if (!valid)
        {
            percent.Text = "—";
            percent.Foreground = Palette.Muted;
            meter.Set(null, Palette.Line);
            left.Text = Failed ? "Could not read local report" : a != null ? "Waiting for a new weekly report" :
                provider == "Codex" ? "Waiting for Codex activity" : "Connect the Claude Code status line";
            countdown.Text = "";
            ToolTip.SetTip(this, left.Text);
            return;
        }
        var used = a!.used_percent;
        var tint = used >= 90 ? High : used >= 75 ? Warning : Palette.Mint;
        percent.Text = $"{used:0.##}%";
        percent.Foreground = tint;
        meter.Set(used, tint);
        var reset = DateTimeOffset.FromUnixTimeSeconds(a.resets_at);
        var t = reset - now;
        left.Text = Failed ? "Last known reading" : $"{100-used:0.##}% left";
        if(!compact) UpdateCountdown(t);
        ToolTip.SetTip(this, $"Reported {a.stamp.ToLocalTime():MMM d, h:mm tt}\nResets {reset.LocalDateTime:ddd, MMM d, h:mm tt}");
    }
}
