using System.Diagnostics;
using System.Text.Json;
using UsageTracking;

namespace LimitLoom;

// The CLI owns authentication. Only the weekly bucket leaves this adapter.
internal static class CodexAccount
{
    internal static string? Client()
    {
        if (OperatingSystem.IsWindows())
        {
            var bundled = Path.Combine(AppContext.BaseDirectory,"codex.exe");
            return File.Exists(bundled) ? bundled : null;
        }
        string[] paths = OperatingSystem.IsMacOS() ?
            ["/Applications/ChatGPT.app/Contents/Resources/codex-cli/CodexCLI.app/Contents/MacOS/codex",
             "/Applications/Codex.app/Contents/Resources/codex","/opt/homebrew/bin/codex","/usr/local/bin/codex"] :
            ["/usr/bin/codex","/usr/local/bin/codex"];
        return paths.FirstOrDefault(File.Exists);
    }

    internal static Sample? Parse(JsonElement result, DateTimeOffset now)
    {
        static JsonElement Field(JsonElement obj,string name) =>
            obj.ValueKind==JsonValueKind.Object && obj.TryGetProperty(name,out var value) ? value : default;
        var buckets=Field(result,"rateLimitsByLimitId");
        bool keyed=buckets.ValueKind==JsonValueKind.Object && buckets.TryGetProperty("codex",out _);
        var limits=keyed ? Field(buckets,"codex") : Field(result,"rateLimits");
        var id=Field(limits,"limitId");
        if(id.ValueKind==JsonValueKind.String ? id.GetString()!="codex" :
           !keyed || id.ValueKind is not (JsonValueKind.Null or JsonValueKind.Undefined)) return null;
        foreach(string key in new[]{"primary","secondary"})
        {
            var window=Field(limits,key);
            var minutes=Field(window,"windowDurationMins");
            var percent=Field(window,"usedPercent");
            var reset=Field(window,"resetsAt");
            if(minutes.ValueKind!=JsonValueKind.Number || !minutes.TryGetInt32(out int m) || m!=10080 ||
               percent.ValueKind!=JsonValueKind.Number || !percent.TryGetDouble(out double used) || !(used>=0 && used<=100) ||
               reset.ValueKind!=JsonValueKind.Number || !reset.TryGetInt64(out long epoch) ||
               epoch<=now.ToUnixTimeSeconds() || epoch>DateTimeOffset.MaxValue.ToUnixTimeSeconds()) continue;
            return new Sample { used_percent=used,resets_at=epoch,window_minutes=m,stamp=now.UtcDateTime };
        }
        return null;
    }

    static Process Start(string path, bool login)
    {
        var info=new ProcessStartInfo(path)
        {
            UseShellExecute=false,CreateNoWindow=true,RedirectStandardInput=true,
            RedirectStandardOutput=true,RedirectStandardError=true,
            WorkingDirectory=AppContext.BaseDirectory
        };
        info.ArgumentList.Add(login ? "login" : "app-server");
        if(!login) { info.ArgumentList.Add("--listen"); info.ArgumentList.Add("stdio://"); }
        var process=Process.Start(info) ?? throw new IOException();
        // Never display or persist CLI diagnostics or authentication output.
        return process;
    }

    static async Task Drain(Stream stream,CancellationToken token)
    {
        try { await stream.CopyToAsync(Stream.Null,token).ConfigureAwait(false); }
        catch(OperationCanceledException) when(token.IsCancellationRequested) { }
        catch(IOException) { } // Closed pipe during shutdown.
    }

    static async Task Stop(Process p)
    {
        try
        {
            p.StandardInput.Close();
            using var grace=new CancellationTokenSource(1200);
            await p.WaitForExitAsync(grace.Token);
        }
        catch(Exception)
        {
            try { if(!p.HasExited) p.Kill(entireProcessTree:true); } catch(Exception) { }
        }
    }

    internal static async Task<bool> LoginAsync(string path,CancellationToken stop)
    {
        using var timeout=CancellationTokenSource.CreateLinkedTokenSource(stop);
        timeout.CancelAfter(TimeSpan.FromMinutes(3));
        try
        {
            timeout.Token.ThrowIfCancellationRequested();
            using var p=Start(path,true);
            var errors=Drain(p.StandardError.BaseStream,timeout.Token);
            var output=Drain(p.StandardOutput.BaseStream,timeout.Token);
            try
            {
                await p.WaitForExitAsync(timeout.Token);
                return p.ExitCode==0;
            }
            finally { await Stop(p); timeout.Cancel(); await Task.WhenAll(output,errors); }
        }
        catch(Exception) { return false; }
    }

    internal static async Task<Sample?> ReadAsync(string path,CancellationToken stop)
    {
        using var timeout=CancellationTokenSource.CreateLinkedTokenSource(stop);
        timeout.CancelAfter(TimeSpan.FromSeconds(15));
        try
        {
            timeout.Token.ThrowIfCancellationRequested();
            using var p=Start(path,false);
            var errors=Drain(p.StandardError.BaseStream,timeout.Token);
            try
            {
                async Task<JsonElement> Request(int id,string method,object? args)
                {
                    string request=JsonSerializer.Serialize(new { id, method, @params=args });
                    await p.StandardInput.WriteLineAsync(request);
                    for(int i=0;i<128;i++)
                    {
                        var line=await p.StandardOutput.ReadLineAsync(timeout.Token);
                        if(line==null || line.Length>1024*1024) break;
                        using var doc=JsonDocument.Parse(line);
                        var root=doc.RootElement;
                        if(!root.TryGetProperty("id",out var tag) || tag.ValueKind!=JsonValueKind.Number ||
                            !tag.TryGetInt32(out var n) || n!=id || root.TryGetProperty("method",out _)) continue;
                        if(root.TryGetProperty("result",out var result)) return result.Clone();
                        break;
                    }
                    throw new IOException("No Codex response");
                }
                await Request(1,"initialize",new {clientInfo=new {name="limitloom",title="LimitLoom",version=typeof(CodexAccount).Assembly.GetName().Version!.ToString(3)}});
                await p.StandardInput.WriteLineAsync("{\"method\":\"initialized\"}");
                var result=await Request(2,"account/rateLimits/read",null);
                return Parse(result,DateTimeOffset.UtcNow);
            }
            finally { await Stop(p); timeout.Cancel(); await errors; }
        }
        catch(Exception) { return null; }
    }
}
