namespace ScoreTracker.Operations.Contracts;

public static class TroubleRules
{
    public const int ManyTimeouts = 5;
    public const int TooManyTimeouts = 10;
    public const double ManyFail = .1;

    public static readonly TimeSpan TooSlowToWaitFor = TimeSpan.FromSeconds(10);
    public static readonly TimeSpan SlowForAPage = TimeSpan.FromSeconds(5);

    private const int ADay = 24;
    private const int SomeCalls = 4;
    private const int EnoughDeliveries = 20;
    private const double ManyLost = .25;
    private const double ATenth = .1;

    private static readonly TimeSpan MemoryIsFreshFor = TimeSpan.FromHours(3);
    private static readonly TimeSpan ACrashIsTheDatabasesFor = TimeSpan.FromHours(ADay);

    public static HealthRecord Weigh(DateTimeOffset now, TelemetryRecord? telemetry, IReadOnlyCollection<LastRunRecord> broken, IReadOnlyCollection<ToolLossRecord> tools,
        IReadOnlyCollection<PutAwayRecord> putAway)
    {
        var today = DateOnly.FromDateTime(now.UtcDateTime);
        var onTheDatabase = broken.Where(each => each.Run.CrashedOnTheDatabase && now - each.Run.EndedAt < ACrashIsTheDatabasesFor).OrderByDescending(each => each.Run.EndedAt).ToArray();
        var above = new Trouble?[] { Memory(now, telemetry), Database(now, telemetry, onTheDatabase), PiuGame(now, telemetry) }.OfType<Trouble>()
            .Concat(broken.Except(onTheDatabase).OrderByDescending(each => each.Run.EndedAt).Select(each => new CrashedWork(each))).ToArray();
        var slow = above.Length == 0 ? Pages(now, telemetry) : null;
        var over = putAway.Where(each => tools.FirstOrDefault(tool => tool.Key == each.Key) is { } tool && !StaysAway(tool, each, today)).Select(each => each.Key).ToHashSet();
        var losing = tools.Select(tool => Loss(tool, today)).OfType<LosingTool>().OrderByDescending(each => each.Share)
            .ToLookup(each => !over.Contains(each.Tool.Key) && putAway.Any(away => away.Key == each.Tool.Key));
        return new HealthRecord([.. above, .. slow == null ? Array.Empty<Trouble>() : [slow], .. losing[false]], losing[true].ToArray(), over.ToArray());
    }

    public static (DateTimeOffset Since, ServerHourRecord Last)? OutageOf(TelemetryRecord telemetry, RemoteServer server, DateTimeOffset now)
    {
        (DateTimeOffset Since, ServerHourRecord Last)? outage = null;
        var seenUntil = telemetry.LastHours(now, ADay).LastOrDefault(hour => hour.Slowest != null)?.Hour;
        foreach (var hour in telemetry.LastHours(server, now, ADay))
        {
            var (isBad, isWhole) = (hour.FailedShare >= ManyFail && hour.Slowest >= TooSlowToWaitFor, hour.Hour < seenUntil);
            if (isBad && hour.Failed >= SomeCalls) outage = (outage?.Since ?? hour.Hour, hour);
            else if (!isBad && isWhole && hour.Calls >= SomeCalls) outage = null;
        }

        return outage;
    }

    private static OutOfMemory? Memory(DateTimeOffset now, TelemetryRecord? telemetry)
    {
        DateTimeOffset? since = null;
        foreach (var at in (telemetry?.OutOfMemory ?? []).Where(at => at <= now).OrderDescending().TakeWhile(at => (since ?? now) - at < MemoryIsFreshFor)) since = at;
        if (since == null) return null;
        var lastHour = telemetry!.LastHours(now, 2);
        return new OutOfMemory(since.Value, lastHour.Max(hour => hour.Slowest), lastHour.Max(hour => hour.FailedShare));
    }

    private static SlowDatabase? Database(DateTimeOffset now, TelemetryRecord? telemetry, IReadOnlyList<LastRunRecord> crashes)
    {
        var most = telemetry?.LastHours(now, 3).Max(hour => hour.Timeouts) ?? 0;
        if (most < ManyTimeouts && crashes.Count == 0) return null;
        var day = telemetry?.LastHours(now, ADay) ?? [];
        return new SlowDatabase(most >= TooManyTimeouts || crashes.Count > 0, day.Where(hour => hour.Timeouts > 0).MaxBy(hour => hour.Timeouts), day.Sum(hour => hour.Timeouts), crashes);
    }

    private static SilentPiuGame? PiuGame(DateTimeOffset now, TelemetryRecord? telemetry)
    {
        return telemetry != null && OutageOf(telemetry, RemoteServer.PiuGame, now) is { } outage ? new SilentPiuGame(outage.Since, outage.Last.FailedShare, outage.Last.Slowest) : null;
    }

    private static SlowPages? Pages(DateTimeOffset now, TelemetryRecord? telemetry)
    {
        return telemetry?.LastHours(now, 2).Max(hour => hour.Slowest) is { } slowest && slowest >= SlowForAPage ? new SlowPages(slowest) : null;
    }

    private static LosingTool? Loss(ToolLossRecord tool, DateOnly day)
    {
        var (sent, lost) = tool.WeekUntil(day);
        return sent >= EnoughDeliveries && (double)lost / sent is var share and >= ManyLost ? new LosingTool(tool, share) : null;
    }

    private static bool StaysAway(ToolLossRecord tool, PutAwayRecord away, DateOnly today)
    {
        var then = DateOnly.FromDateTime(away.At.UtcDateTime);
        var wasFineForADay = tool.Days.Select(each => each.Day).Order().Skip(ToolLossRecord.AWeek).Where(day => day > then && day < today)
            .Any(day => Loss(tool, day) == null && Loss(tool, day.AddDays(-1)) == null);
        return !wasFineForADay && !(Loss(tool, today)?.Share >= away.Amount + ATenth);
    }
}
