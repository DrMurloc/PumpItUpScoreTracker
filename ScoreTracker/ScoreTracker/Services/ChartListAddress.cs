using MediatR;
using Microsoft.Extensions.Primitives;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Web.Services;

public sealed record ChartListAddress(string? Text, string? Filter, ChartSearchSort? Sort, bool IsTurnedRound, int Page,
    bool IsOlder);

public sealed class ChartListAddressReader(IMediator mediator, IDateTimeOffsetAccessor clock)
{
    public async Task<ChartListAddress> Read(IEnumerable<KeyValuePair<string, StringValues>> query, MixEnum mix,
        CancellationToken cancellationToken = default)
    {
        var keys = new ChartListKeys(query);
        var older = new OlderChartListKeys(keys);
        var (sort, isTurnedRound) = ChartListSorts.Read(keys.Text("Sort") ?? "");
        if (!isTurnedRound && (older.Any || sort == null))
            (sort, isTurnedRound) = ChartListSorts.ReadOlder(keys.Pick<ChartSearchSort>("Sort") ?? sort, keys.Text("Dir"));
        return new ChartListAddress(keys.Text("Text", "Song", "SongName"),
            keys.Text("Filter") ?? await older.ToFilter(mediator, mix, DateOnly.FromDateTime(clock.Now.UtcDateTime), cancellationToken),
            sort, isTurnedRound, Math.Max(1, keys.Number("Page") ?? 1), older.Any);
    }
}
