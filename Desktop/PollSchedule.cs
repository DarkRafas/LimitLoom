namespace LimitLoom;

// Deadlines are measured from request start. A slow request or a sleeping
// computer should never queue a burst of catch-up requests.
internal sealed class PollSchedule
{
    internal static readonly TimeSpan AccountInterval=TimeSpan.FromMinutes(2);
    static readonly TimeSpan LocalInterval=TimeSpan.FromSeconds(15);
    DateTimeOffset nextLocal, nextAccount;
    int failures;

    internal bool AccountDue(DateTimeOffset now) =>
        now>=nextAccount || nextAccount-now>AccountInterval;

    internal bool Due(DateTimeOffset now,bool account,bool local) =>
        (account && AccountDue(now)) || (local && (now>=nextLocal || nextLocal-now>LocalInterval));

    internal void StartLocal(DateTimeOffset now) => nextLocal=now+LocalInterval;
    internal void AccountResult(DateTimeOffset started,bool ok)
    {
        failures=ok ? 0 : Math.Min(3,failures+1);
        nextAccount=started+(failures switch {
            1 => TimeSpan.FromSeconds(30),
            2 => TimeSpan.FromMinutes(1),
            _ => AccountInterval
        });
    }

    internal TimeSpan Delay(DateTimeOffset now,bool countdown,bool account,bool local)
    {
        var delay=countdown ? TimeSpan.FromSeconds(1) : LocalInterval;
        if(account && nextAccount>now && nextAccount-now<delay) delay=nextAccount-now;
        if(local && nextLocal>now && nextLocal-now<delay) delay=nextLocal-now;
        return delay<TimeSpan.FromMilliseconds(50) ? TimeSpan.FromMilliseconds(50) : delay;
    }
}
