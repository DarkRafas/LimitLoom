using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using static LimitLoom.Palette;

namespace LimitLoom;

internal sealed partial class Dashboard
{
    readonly StackPanel google = new() { Spacing=8, Margin=new Thickness(0,10,0,12) };
    readonly TextBlock googleStatus = Text("",11,Muted);
    readonly List<QuotaLine> quotas = new();
    static readonly IBrush Hot=Ink("#FF8998"), Warm=Ink("#FFC176");
    CancellationTokenSource? googleRequest;
    DateTimeOffset googleDue;
    QuotaReport? googleReport;
    bool GoogleEnabled => prefs.Gemini || prefs.AntigravityModels;

    sealed class QuotaLine : StackPanel
    {
        internal readonly string Id, Title;
        internal readonly bool Gemini;
        readonly TextBlock amount = Text("",13,White,true);
        readonly TextBlock detail = Text("",11,Muted);
        readonly Meter bar = new() { Height=8 };
        internal QuotaLine(bool gemini, bool weekly)
        {
            Gemini=gemini;
            Id=(gemini?"gemini":"3p")+(weekly?"-weekly":"-5h");
            Title=(gemini?"Gemini":"Claude + GPT")+(weekly?" · Weekly":" · 5h");
            Spacing=4;
            Children.Add(Pair(Text(Title,13,gemini?Ink("#90CAFF"):Ink("#FFB58F"),true),amount));
            Children.Add(bar);
            Children.Add(detail);
        }

        internal void Update(ModelQuota? q, DateTimeOffset now, bool compact)
        {
            if (q?.Reset <= now.ToUnixTimeSeconds()) q=null;
            double? used=q?.Used;
            var color=used>=90 ? Hot : used>=75 ? Warm : Mint;
            amount.Text=q?.Disabled==true ? "Unavailable" : used.HasValue ? $"{used:0.##}% used" :
                q?.Remaining is long n ? $"{n:N0} left" : "—";
            amount.Foreground=used.HasValue ? color : Muted;
            bar.IsVisible=used.HasValue;
            bar.Set(used,color);
            detail.IsVisible=!compact && q!=null && !q.Disabled;
            string left=used.HasValue ? $"{100-used:0.##}% left   ·   " : "";
            if(q?.Reset is long reset)
            {
                var t=DateTimeOffset.FromUnixTimeSeconds(reset)-now;
                detail.Text=left+$"Resets in {t.Days}d {t.Hours:00}:{t.Minutes:00}:{t.Seconds:00}";
            }
            else detail.Text=left+"Reset time unavailable";
        }
    }

    void AddGoogle()
    {
        var heading=Text("ANTIGRAVITY",10,Violet,true);
        heading.LetterSpacing=1.4;
        google.Children.Add(Pair(heading,googleStatus));
        foreach(bool gemini in new[]{true,false})
        foreach(bool weekly in new[]{true,false})
        {
            var line=new QuotaLine(gemini,weekly);
            quotas.Add(line);
            google.Children.Add(line);
        }
        rows.Children.Add(google);
    }

    bool Enabled(QuotaLine line) => line.Gemini ? prefs.Gemini : prefs.AntigravityModels;

    void ShowGoogle(DateTimeOffset now)
    {
        google.IsVisible=GoogleEnabled;
        if(!GoogleEnabled) return;
        foreach(var line in quotas)
        {
            var value=googleReport?.Values.GetValueOrDefault(line.Id);
            line.IsVisible=Enabled(line) && value!=null;
            if(line.IsVisible) line.Update(value,now,prefs.Compact);
        }
        if(googleReport!=null)
            googleStatus.Text=quotas.Any(l=>l.IsVisible) ? $"Checked {googleReport.Stamp.LocalDateTime:HH:mm:ss}" : "No matching quota";
    }

    void GoogleChanged()
    {
        googleRequest?.Cancel();
        googleRequest=null;
        googleReport=null;
        googleDue=default;
        googleStatus.Text="";
        if(!prefs.Codex && !demo && !LocalFiles.TestMode)
            status.Text=GoogleEnabled ? "Antigravity · every 2 min" : "Local reports";
        if(GoogleEnabled) _=ReadGoogle();
        else if(!demo && !LocalFiles.TestMode) Observe();
    }

    async Task ReadGoogle()
    {
        if(!GoogleEnabled || googleRequest!=null || stopped) return;
        using var request=new CancellationTokenSource();
        googleRequest=request;
        var now=DateTimeOffset.UtcNow;
        googleDue=now+PollSchedule.AccountInterval;
        googleStatus.Text="Checking…";
        try
        {
            var client=Antigravity.Client();
            QuotaReport? report;
            if(demo || LocalFiles.TestMode)
            {
                var values=new Dictionary<string,ModelQuota>(StringComparer.Ordinal);
                foreach(var line in quotas)
                    values[line.Id]=new(line.Gemini?36:72,null,now.AddHours(line.Id.EndsWith("-5h",StringComparison.Ordinal)?2:59).ToUnixTimeSeconds(),false);
                report=new(values,now);
            }
            else report=client==null ? null : await Task.Run(()=>Antigravity.ReadAsync(client,request.Token));
            if(request.IsCancellationRequested || stopped) return;
            googleReport=report;
            googleStatus.Text=report!=null ? "" : client==null ? "Install Antigravity CLI" : "Check agy sign-in or version";
            ShowGoogle(DateTimeOffset.Now);
            if(!demo && !LocalFiles.TestMode) Observe();
        }
        finally { if(googleRequest==request) googleRequest=null; }
    }
}
