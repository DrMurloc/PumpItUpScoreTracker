using MediatR;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Primitives;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Web.Services;

public sealed record ChartListAddress(string? Text, string? Filter, ChartSearchSort? Sort, bool IsTurnedRound, int Page,
    bool IsOlder)
{
    public const string Root = "/Charts";

    public static readonly ChartListAddress Empty = new(null, null, null, false, 1, false);

    public IReadOnlyDictionary<string, string?> Keys => new Dictionary<string, string?>
    {
        ["Text"] = Text, ["Filter"] = Filter, ["Sort"] = ChartListSorts.Write(Sort, IsTurnedRound),
        ["Page"] = Page > 1 ? $"{Page}" : null
    };

    public string Written => QueryHelpers.AddQueryString(Root, Keys.Where(key => !string.IsNullOrWhiteSpace(key.Value)));

    public ChartListAddress For(bool isSignedIn)
    {
        return isSignedIn || Sort is not (ChartSearchSort.YoursFirst or ChartSearchSort.MyGrade or ChartSearchSort.MyRecent)
            ? this
            : this with { Sort = null, IsTurnedRound = false };
    }

    public ChartListAddress With(string? text = null, string? filter = null)
    {
        return this with { Text = text ?? Text, Filter = filter ?? Filter, Page = 1, IsOlder = false };
    }

    public ChartListAddress SortedBy(ChartSearchSort sort)
    {
        return this with
        {
            Sort = sort, IsTurnedRound = sort == (Sort ?? ChartSearchSort.Level) && !IsTurnedRound, Page = 1, IsOlder = false
        };
    }
}

public sealed class ChartListAddressReader(IMediator mediator, IDateTimeOffsetAccessor clock)
{
    public Task<ChartListAddress> Read(string address, MixEnum mix, CancellationToken cancellationToken = default)
    {
        var question = address.IndexOf('?');
        return Read(QueryHelpers.ParseQuery(question < 0 ? "" : address[question..].Split('#')[0]), mix, cancellationToken);
    }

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
