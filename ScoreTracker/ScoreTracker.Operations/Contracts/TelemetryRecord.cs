namespace ScoreTracker.Operations.Contracts;

public sealed record TelemetryRecord(IReadOnlyList<SiteHourRecord> Hours, IReadOnlyList<ServerHourRecord> Servers, IReadOnlyList<DateTimeOffset> OutOfMemory,
    IReadOnlyList<PageSpeedRecord> SlowestPages, IReadOnlyList<ApiCallRecord> Api, IReadOnlyList<ToolCallsRecord> Tools)
{
    public IReadOnlyDictionary<DateTimeOffset, int> Asked { get; init; } = new Dictionary<DateTimeOffset, int>();

    public IReadOnlyList<LoggedErrorRecord> Errors { get; init; } = [];

    public IReadOnlyList<RefusedRequestsRecord> Refused { get; init; } = [];

    public bool HoldsTheLastHour(DateTimeOffset now) => LastHours(now, 2).Any(hour => hour.Slowest != null);

    public IReadOnlyList<SiteHourRecord> LastHours(DateTimeOffset now, int count)
    {
        var known = Hours.ToDictionary(each => each.Hour);
        return TheHours(now, count).Select(hour => known.GetValueOrDefault(hour) ?? new SiteHourRecord(hour, 0, null, 0, null, null)).ToArray();
    }

    public IReadOnlyList<ServerHourRecord> LastHours(RemoteServer server, DateTimeOffset now, int count)
    {
        var known = Servers.Where(each => each.Server == server).ToDictionary(each => each.Hour);
        return TheHours(now, count).Select(hour => known.GetValueOrDefault(hour) ?? new ServerHourRecord(server, hour, 0, 0, TimeSpan.Zero)).ToArray();
    }

    private static IEnumerable<DateTimeOffset> TheHours(DateTimeOffset now, int count)
    {
        var at = now.UtcDateTime;
        var running = new DateTimeOffset(at.Year, at.Month, at.Day, at.Hour, 0, 0, TimeSpan.Zero);
        return Enumerable.Range(1 - count, count).Select(hours => running.AddHours(hours));
    }
}

[ExcludeFromCodeCoverage]
public sealed record SiteHourRecord(DateTimeOffset Hour, int Timeouts, TimeSpan? Slowest, double FailedShare, double? ProcessorPercent, double? MemoryGigabytes);

public sealed record ServerHourRecord(RemoteServer Server, DateTimeOffset Hour, int Calls, int Failed, TimeSpan Slowest)
{
    public double FailedShare => Calls == 0 ? 0 : (double)Failed / Calls;
}

[ExcludeFromCodeCoverage]
public sealed record PageSpeedRecord(string Page, TimeSpan Usual, TimeSpan Slowest);

[ExcludeFromCodeCoverage]
public sealed record ApiCallRecord(string Call, double Share, double FailedShare, TimeSpan Usual, TimeSpan Slowest);

[ExcludeFromCodeCoverage]
public sealed record ToolCallsRecord(Guid Tool, double FailedShare, TimeSpan Slowest);
