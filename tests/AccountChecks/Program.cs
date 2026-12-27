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
