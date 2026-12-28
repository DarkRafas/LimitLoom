using System.Diagnostics;
using System.Text.Json;

namespace LimitLoom;

internal sealed record ModelQuota(double? Used, long? Remaining, long? Reset, bool Disabled);
internal sealed record QuotaReport(Dictionary<string, ModelQuota> Values, DateTimeOffset Stamp);

internal static class Antigravity
{
    internal static string? Client()
    {
        string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        string[] paths = OperatingSystem.IsWindows()
            ? [Path.Combine(local,"agy","bin","agy.exe"),Path.Combine(home,".gemini","bin","agy.exe")]
            : [Path.Combine(home,".local","bin","agy"),"/opt/homebrew/bin/agy","/usr/local/bin/agy","/usr/bin/agy"];
        return paths.FirstOrDefault(p => Path.IsPathFullyQualified(p) && File.Exists(p));
    }

    static JsonElement Field(JsonElement obj, string name) =>
        obj.ValueKind == JsonValueKind.Object && obj.TryGetProperty(name, out var value) ? value : default;

    internal static QuotaReport? Parse(JsonElement root, DateTimeOffset now)
    {
        var command = Field(root,"command");
        var status = Field(root,"status");
        if (status.ValueKind != JsonValueKind.Undefined &&
            (status.ValueKind != JsonValueKind.String || status.GetString() != "SUCCESS")) return null;
        var groups = Field(Field(command,"data"),"groups");
        if (groups.ValueKind != JsonValueKind.Array) return null;
        var values = new Dictionary<string, ModelQuota>(StringComparer.Ordinal);
        foreach (var group in groups.EnumerateArray())
        {
            var buckets = Field(group,"buckets");
            if (buckets.ValueKind != JsonValueKind.Array) continue;
            foreach (var bucket in buckets.EnumerateArray())
            {
                var key = Field(bucket,"id");
                if (key.ValueKind != JsonValueKind.String ||
                    key.GetString() is not string id ||
                    id is not ("gemini-weekly" or "gemini-5h" or "3p-weekly" or "3p-5h")) continue;
                bool disabled = Field(bucket,"disabled").ValueKind == JsonValueKind.True;
                long? reset = null;
                var time = Field(bucket,"reset_time");
                if (time.ValueKind is not (JsonValueKind.Null or JsonValueKind.Undefined))
                {
                    if (time.ValueKind != JsonValueKind.String || !time.TryGetDateTimeOffset(out var end) ||
                        end <= now) continue;
                    reset = end.ToUnixTimeSeconds();
                }
                var fraction = Field(bucket,"remaining_fraction");
                var amount = Field(bucket,"remaining_amount");
                double? used = null;
                long? remaining = null;
                if (!disabled)
                {
                    if (fraction.ValueKind == JsonValueKind.Number && fraction.TryGetDouble(out var f) && f >= 0 && f <= 1)
                        used = Math.Round(100 - f * 100, 8);
                    else if (amount.ValueKind == JsonValueKind.Number && amount.TryGetInt64(out var n) && n >= 0)
                        remaining = n;
                    else continue;
                }
                if (!values.TryAdd(id,new(used,remaining,reset,disabled))) return null;
            }
        }
        return values.Count == 0 ? null : new(values,now);
    }

    internal static async Task<QuotaReport?> ReadAsync(string path, CancellationToken stop)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(stop);
        timeout.CancelAfter(TimeSpan.FromSeconds(15));
        var token = timeout.Token;
        try
        {
            token.ThrowIfCancellationRequested();
            var info = new ProcessStartInfo(path) {
                UseShellExecute=false, CreateNoWindow=true, RedirectStandardInput=true,
                RedirectStandardOutput=true, RedirectStandardError=true, WorkingDirectory=AppContext.BaseDirectory
            };
            info.ArgumentList.Add("usage");
            info.ArgumentList.Add("--json");
            using var process = Process.Start(info) ?? throw new IOException();
            using var cancel = token.Register(() => {
                try { if (!process.HasExited) process.Kill(entireProcessTree:true); }
                catch (Exception) { /* Already exited or no longer accessible. */ }
            });
            process.StandardInput.Close();
            var drain = process.StandardError.BaseStream.CopyToAsync(Stream.Null,token);
            try
            {
                // Never retain CLI diagnostics, identity data or the raw response.
                var bytes = new byte[256 * 1024];
                int length = 0;
                while (length < bytes.Length)
                {
                    int n = await process.StandardOutput.BaseStream.ReadAsync(bytes.AsMemory(length),token).ConfigureAwait(false);
                    if (n == 0) break;
                    length += n;
                }
                if (length == bytes.Length) return null;
                await process.WaitForExitAsync(token).ConfigureAwait(false);
                if (process.ExitCode != 0) return null;
                using var document = JsonDocument.Parse(bytes.AsMemory(0,length));
                return Parse(document.RootElement, DateTimeOffset.UtcNow);
            }
            finally
            {
                timeout.Cancel();
                try { await drain.ConfigureAwait(false); } catch (OperationCanceledException) { }
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException or
            OperationCanceledException or System.ComponentModel.Win32Exception or InvalidOperationException)
        { return null; }
    }
}
