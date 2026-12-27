using UsageTracking;
using System.Text.Json;

if(Providers.ParseClaude("""{"timestamp":"2026-01-01T00:00:00Z","used_percentage":36.5,"resets_at":2000000000}""")?.used_percent!=36.5)
    throw new InvalidOperationException("Claude parsing failed");
if(Providers.Parse("""{"timestamp":"2026-01-01T00:00:00Z","payload":{"type":"token_count","rate_limits":{"limit_id":"codex","primary":{"window_minutes":10080,"used_percent":12,"resets_at":2000000000}}}}""")?.used_percent!=12)
    throw new InvalidOperationException("Primary weekly parsing failed");

// Legacy WPF uses these exact JSON names. Use a synthetic record only.
var legacy=JsonSerializer.Deserialize<Sample>("""{"used_percent":22.5,"resets_at":2000000000,"window_minutes":10080}""");
if(legacy?.used_percent!=22.5 || legacy.resets_at!=2000000000 || legacy.window_minutes!=10080)
    throw new InvalidOperationException("Saved reading compatibility");
using(var saved=JsonDocument.Parse(JsonSerializer.Serialize(legacy)))
    if(saved.RootElement.GetProperty("used_percent").GetDouble()!=22.5)
        throw new InvalidOperationException("Reading property names");

var root = Directory.CreateTempSubdirectory("limitloom-reader-");
Environment.SetEnvironmentVariable("CODEX_HOME",root.FullName);
string Session(int day) => Path.Combine(root.CreateSubdirectory($"sessions/2026/01/{day:00}").FullName,"rollout-test.jsonl");
void Report(int day,int percent)
{
    var weekly = new { window_minutes=10080, used_percent=percent, resets_at=2000000000 };
    var record = new { timestamp=$"2026-01-15T10:{percent:00}:00Z",
        payload=new { type="token_count", rate_limits=new { limit_id="codex", secondary=weekly } } };
    File.AppendAllText(Session(day),JsonSerializer.Serialize(record)+"\n");
}
DateTime since=DateTime.MinValue;
void Check(int? expected,string name)
{
    var sample=Providers.ReadLatest(since);
    if (sample?.used_percent!=expected) throw new InvalidOperationException(name);
    if (sample!=null) since=sample.stamp;
    Console.WriteLine(name+" passed");
}
try
{
    Check(null,"Empty profile");
    Report(1,10);
    Check(10,"Initial reading");
    Report(1,11);
    Check(11,"Same session refresh");
    for(int day=2;day<=28;day++) File.WriteAllText(Session(day),"{}\n");
    Check(null,"No newer report");
    Report(1,12);
    File.SetLastWriteTimeUtc(Session(1),new DateTime(2025,1,1,0,0,0,DateTimeKind.Utc));
    Check(12,"Resumed old conversation");
    var stamp=File.GetLastWriteTimeUtc(Session(1));
    Report(1,13);
    File.SetLastWriteTimeUtc(Session(1),stamp);
    Check(13,"Append with unchanged file time");
    Report(27,15);
    Report(28,14);
    using(File.Open(Session(27),FileMode.Open,FileAccess.ReadWrite,FileShare.None))
        Check(14,"Locked sibling");
    Check(15,"Retry unlocked session");
    Check(null,"No duplicate");
    Report(28,16);
    File.AppendAllText(Session(28),"{\"text\":\""+new string('x',3*1024*1024)+"\"}\n");
    long allocated=GC.GetAllocatedBytesForCurrentThread();
    Check(16,"Three MiB trailing line");
    if(GC.GetAllocatedBytesForCurrentThread()-allocated>16*1024*1024)
        throw new InvalidOperationException("Long-line allocation regression");
    Report(28,17);
    var text=File.ReadAllLines(Session(28)).Last();
    File.WriteAllText(Session(28),"  "+text.Replace("{\"timestamp\":","{\"extra\":\""+new string('é',40000)+"\",\"timestamp\":"));
    Check(17,"Multi-block UTF-8 record without final newline");
    Report(26,18);
    File.AppendAllText(Session(26),new string('x',4194304));
    Check(null,"Tail size bound");
}
finally { root.Delete(true); }
