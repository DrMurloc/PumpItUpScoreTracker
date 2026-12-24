using MediatR;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.ScoreLedger.Contracts;
using ScoreTracker.ScoreLedger.Contracts.Queries;
using ScoreTracker.ScoreLedger.Domain;

namespace ScoreTracker.ScoreLedger.Application;

internal sealed class GetLedgerActivityStatsHandler
    : IRequestHandler<GetLedgerActivityStatsQuery, LedgerActivityStats?>
{
    public const int PulseDays = 30;

    private readonly IDateTimeOffsetAccessor _clock;
    private readonly ILedgerStatsRepository _stats;

    public GetLedgerActivityStatsHandler(ILedgerStatsRepository stats, IDateTimeOffsetAccessor clock)
    {
        _stats = stats;
        _clock = clock;
    }

    public async Task<LedgerActivityStats?> Handle(GetLedgerActivityStatsQuery request,
        CancellationToken cancellationToken)
    {
        if (await _stats.GetLastCount(cancellationToken) is not { } last) return null;

        var today = DateOnly.FromDateTime(_clock.Now.UtcDateTime);
        var windowStart = WindowStart(_clock.Now);
        var sparse = last.Days.ToDictionary(v => v.Day, v => v.Count);

        var firstDay = sparse.Count > 0 && sparse.Keys.Min() > windowStart
            ? sparse.Keys.Min()
            : windowStart;
        var dayCount = today.DayNumber - firstDay.DayNumber + 1;

        var days = Enumerable.Range(0, dayCount)
            .Select(offset => firstDay.AddDays(offset))
            .Select(day => new LedgerDayVolume(day, sparse.GetValueOrDefault(day)))
            .ToArray();

        return new LedgerActivityStats(last.PhoenixRecords, last.LegacyAttempts, days);
    }

    public static DateOnly WindowStart(DateTimeOffset now)
    {
        return DateOnly.FromDateTime(now.UtcDateTime).AddDays(-(PulseDays - 1));
    }
}
