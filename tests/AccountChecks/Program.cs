using LimitLoom;
using System.Text.Json;
var now=DateTimeOffset.UtcNow;
var reset=now.AddDays(3).ToUnixTimeSeconds();
object Window(double used=36.5,int minutes=10080,long? epoch=null) =>
    new {usedPercent=used,windowDurationMins=minutes,resetsAt=epoch??reset};
object Bucket(object window,string id="codex")=>new {limitId=id,primary=Window(8,300),secondary=window};
object Result(object window)=>new {rateLimits=Bucket(window)};
double? Parse(object data)=>CodexAccount.Parse(JsonSerializer.SerializeToElement(data),now)?.used_percent;
void Check(bool ok,string label)
{
    if(!ok) throw new InvalidOperationException(label);
    Console.WriteLine(label+" passed");
}
if(args.FirstOrDefault()=="usage")
{
    if(args.Length!=2 || args[1]!="--json") Environment.Exit(2);
    Console.Error.Write(new string('e',131072));
    Console.Write("""{"status":"SUCCESS","command":{"data":{"groups":[{"buckets":[{"id":"gemini-5h","remaining_fraction":0.25}]}]}}}""");
    return;
}
if(args.FirstOrDefault()=="login")
{
    Console.Error.Write(new string('x',131072));
    Console.Out.Write(new string('y',131072));
    return;
}
if(args.FirstOrDefault()=="app-server")
{
    if(Console.ReadLine()?.Contains("initialize")!=true) return;
    Console.WriteLine("{\"id\":1,\"result\":{}}");
    if(Console.ReadLine()?.Contains("initialized")!=true || Console.ReadLine()?.Contains("account/rateLimits/read")!=true) return;
    Console.WriteLine("{\"method\":\"notification\"}");
    Console.WriteLine(JsonSerializer.Serialize(new {id=2,result=Result(Window())}));
    return;
}
Check(Parse(Result(Window()))==36.5,"Secondary weekly bucket");
Check(Parse(new {rateLimitsByLimitId=new {codex=new {primary=Window(42)}},rateLimits=Bucket(Window())})==42,"Keyed primary preferred");
Check(Parse(new {rateLimits=Bucket(Window(),"other")})==null,"Unrelated limit");
Check(Parse(Result(Window(0)))==0 && Parse(Result(Window(100)))==100,"Boundaries");
Check(Parse(Result(Window(101)))==null && Parse(Result(Window(-1)))==null,"Out of range");
Check(Parse(Result(Window(20,300)))==null,"Short window");
Check(Parse(Result(Window(10,10080,now.ToUnixTimeSeconds())))==null,"Expired");
Check(Parse(new {rateLimits="bad"})==null && Parse(Result(new {usedPercent="42"}))==null,"Malformed");
Check((await CodexAccount.ReadAsync(Environment.ProcessPath!,CancellationToken.None))?.used_percent==36.5,"Stdio handshake");
Check(await CodexAccount.ReadAsync(Environment.ProcessPath!,new CancellationToken(true))==null,"Cancelled");
Check(!await CodexAccount.LoginAsync(Environment.ProcessPath!,new CancellationToken(true)),"Cancelled before login");
Check(await CodexAccount.LoginAsync(Environment.ProcessPath!,CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(10)),"Both login streams drained");
var schedule=new PollSchedule();
Check(schedule.Due(now,true,false) && !schedule.Due(now,false,false),"Initial and disabled scheduling");
schedule.StartLocal(now);
schedule.AccountResult(now,true);
Check(!schedule.Due(now.AddSeconds(14),false,true) && schedule.Due(now.AddSeconds(15),false,true),"Local deadline");
Check(!schedule.Due(now.AddSeconds(119),true,false) && schedule.AccountDue(now.AddMinutes(2)),"Account deadline");
Check(schedule.Delay(now.AddSeconds(116),false,true,false)==TimeSpan.FromSeconds(4),"Hidden deadline alignment");
Check(schedule.AccountDue(now.AddHours(7)) && schedule.AccountDue(now.AddMinutes(-10)),"Wake and clock rollback");
var resumed=now.AddHours(7);
schedule.AccountResult(resumed,true);
Check(!schedule.AccountDue(resumed.AddSeconds(2)),"No catch-up burst");
foreach(int seconds in new[]{30,60,120,120})
{
    schedule.AccountResult(resumed,false);
    Check(!schedule.AccountDue(resumed.AddSeconds(seconds-1)) && schedule.AccountDue(resumed.AddSeconds(seconds)),"Retry in "+seconds);
    resumed=resumed.AddSeconds(seconds);
}
schedule.AccountResult(resumed,true);
schedule.AccountResult(resumed.AddMinutes(2),false);
Check(schedule.AccountDue(resumed.AddSeconds(150)),"Recovery resets backoff");
if(args.Contains("--live"))
{
    var client=CodexAccount.Client() ?? throw new InvalidOperationException("Missing Codex");
    var live=await CodexAccount.ReadAsync(client,CancellationToken.None);
    Check(live!=null && live.window_minutes==10080 && live.resets_at>now.ToUnixTimeSeconds(),"Live account weekly reading");
}

QuotaReport? Google(params object[] buckets) => Antigravity.Parse(JsonSerializer.SerializeToElement(
    new {status="SUCCESS",command=new {data=new {groups=new[]{new {buckets}}}}}),now);
var weekly=new {id="gemini-weekly",remaining_fraction=0.1,reset_time=now.AddDays(3)};
var report=Google(weekly,new {id="gemini-5h",disabled=true,remaining_fraction=1},
    new {id="3p-weekly",remaining_fraction=0.05},new {id="3p-5h",remaining_amount=3});
Check(report?.Values.Count==4 && report.Values["gemini-weekly"].Used==90 &&
    report.Values["gemini-weekly"].Reset==reset,"Gemini weekly usage and reset");
Check(report!.Values["gemini-5h"] is {Disabled:true,Used:null},"Antigravity disabled short window");
Check(report.Values["3p-weekly"] is {Used:95,Reset:null},"No invented third-party reset");
Check(report.Values["3p-5h"] is {Used:null,Remaining:3},"Count is not a percentage");
Check(Google(weekly,weekly)==null && Google(new {id="unknown",remaining_fraction=0})==null,"Ambiguous and unknown buckets");
Check(Google(new {id="gemini-weekly",remaining_fraction=1.1},new {id="3p-5h",remaining_fraction=-1},
    new {id="3p-weekly",remaining_fraction=0.1,reset_time=now.AddSeconds(-1)})==null,"Invalid and expired limits");
Check(Google(new {id="gemini-5h",remaining_fraction=0})?.Values["gemini-5h"].Used==100,"Gemini exhaustion");
Check(Antigravity.Parse(JsonSerializer.SerializeToElement(new {status="ERROR"}),now)==null,"Missing Google quota");
Check((await Antigravity.ReadAsync(Environment.ProcessPath!,CancellationToken.None))?.Values["gemini-5h"].Used==75,"Antigravity usage command with noisy stderr");
Check(await Antigravity.ReadAsync(Environment.ProcessPath!,new CancellationToken(true))==null,"Cancelled Antigravity process");
