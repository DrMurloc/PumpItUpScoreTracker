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
    public const string RootOfSongs = "/Songs";

    public static readonly ChartListAddress Empty = new(null, null, null, false, 1, false);

    public IReadOnlyList<MixEnum>? Mixes { get; init; }

    public IReadOnlyList<MixEnum>? FilterIsFrom { get; init; }

    public bool You { get; init; }

    public Listed Of { get; init; }

    public SongListSort? SongSort { get; init; }

    public SongListSort SongSortInUse => SongSort ?? SongListSort.Name;

    public bool FollowsYou => Of == Listed.Charts && Sort == null;

    public ChartSearchSort UsualSort => You ? ChartSearchSort.YoursFirst
        : ChartListMixes.AreAll(Mixes) ? ChartSearchSort.MixesItStoodOn : ChartSearchSort.Level;

    public ChartSearchSort SortInUse => Sort ?? UsualSort;

    public IReadOnlyDictionary<string, string?> Keys => new Dictionary<string, string?>
    {
        ["Mixes"] = ChartListMixes.Write(Mixes), ["Text"] = Text, ["Filter"] = Filter,
        ["FilterFrom"] = string.IsNullOrWhiteSpace(Filter) ? null : ChartListMixes.Write(FilterIsFrom), ["You"] = You ? "1" : null,
        ["Sort"] = IsSortedAsUsual ? null : Of == Listed.Songs ? SongListSorts.Write(SongSortInUse, IsTurnedRound) : ChartListSorts.Write(SortInUse, IsTurnedRound),
        ["Page"] = Page > 1 ? $"{Page}" : null
    };

    public string Written => QueryHelpers.AddQueryString(Of == Listed.Songs ? RootOfSongs : Root, Keys.Where(key => !string.IsNullOrWhiteSpace(key.Value)));

    private bool IsSortedAsUsual => !IsTurnedRound && (Of == Listed.Songs ? SongSortInUse == SongListSort.Name : SortInUse == UsualSort);

    public IReadOnlyList<MixEnum> LookingAt(MixEnum mixInView)
    {
        return Mixes ?? [mixInView];
    }

    public ChartListAddress For(bool isSignedIn)
    {
        var isOffered = Sort switch
        {
            ChartSearchSort.YoursFirst or ChartSearchSort.MyGrade or ChartSearchSort.MyRecent => isSignedIn,
            ChartSearchSort.MixesItStoodOn or ChartSearchSort.LevelChanges => Mixes is { Count: > 1 },
            _ => true
        };
        return (this with
        {
            You = You && isSignedIn && Mixes != null, Sort = isOffered ? Sort : null, IsTurnedRound = isOffered && IsTurnedRound
        }).WithoutTheUsualSort();
    }

    public ChartListAddress Over(IReadOnlyCollection<MixEnum>? mixes)
    {
        return (this with { Mixes = mixes == null ? null : ChartListMixes.InOrder(mixes), Page = 1, IsOlder = false })
            .For(isSignedIn: true);
    }

    public ChartListAddress With(string? text = null, string? filter = null)
    {
        return this with { Text = text ?? Text, Filter = filter ?? Filter, Page = 1, IsOlder = false };
    }

    public ChartListAddress With(bool you)
    {
        return (this with { You = you, Page = FollowsYou ? 1 : Page, IsOlder = false }).WithoutTheUsualSort();
    }

    public ChartListAddress SortedBy(ChartSearchSort sort)
    {
        return (this with { Sort = sort, IsTurnedRound = sort == SortInUse && !IsTurnedRound, Page = 1, IsOlder = false })
            .WithoutTheUsualSort();
    }

    public ChartListAddress SortedBy(SongListSort sort)
    {
        return (this with { SongSort = sort, IsTurnedRound = sort == SongSortInUse && !IsTurnedRound, Page = 1, IsOlder = false })
            .WithoutTheUsualSort();
    }

    public ChartListAddress On(Listed list)
    {
        return list == Of ? this with { Page = 1, IsOlder = false } : Empty with { Of = list, Text = Text, Filter = Filter, FilterIsFrom = FilterIsFrom, Mixes = Mixes, You = You };
    }

    private ChartListAddress WithoutTheUsualSort()
    {
        return IsSortedAsUsual ? this with { Sort = null, SongSort = null } : this;
    }
}

public sealed class ChartListAddressReader(IMediator mediator, IDateTimeOffsetAccessor clock)
{
    public Task<ChartListAddress> Read(string address, MixEnum mix, CancellationToken cancellationToken = default, Listed of = Listed.Charts)
    {
        var question = address.IndexOf('?');
        return Read(QueryHelpers.ParseQuery(question < 0 ? "" : address[question..].Split('#')[0]), mix, cancellationToken, of);
    }

    public async Task<ChartListAddress> Read(IEnumerable<KeyValuePair<string, StringValues>> query, MixEnum mix,
        CancellationToken cancellationToken = default, Listed of = Listed.Charts)
    {
        var keys = new ChartListKeys(query);
        if (of == Listed.Songs) return SongsIn(keys);
        var older = new OlderChartListKeys(keys);
        var mixes = ChartListMixes.Read(keys.Text("Mixes"));
        if (mixes != null) mix = ChartListMixes.NewestOf(mixes);
        var (sort, isTurnedRound) = ChartListSorts.Read(keys.Text("Sort") ?? "");
        if (!isTurnedRound && (older.Any || sort == null))
            (sort, isTurnedRound) = ChartListSorts.ReadOlder(keys.Pick<ChartSearchSort>("Sort") ?? sort, keys.Text("Dir"));
        var filterIsFrom = WrittenFor(keys);
        return new ChartListAddress(keys.Text("Text", "Song", "SongName"),
            keys.Text("Filter") ?? await older.ToFilter(mediator, mix, DateOnly.FromDateTime(clock.Now.UtcDateTime), cancellationToken),
            sort, isTurnedRound, Math.Max(1, keys.Number("Page") ?? 1), older.Any || filterIsFrom != null)
        {
            Mixes = mixes, You = mixes != null && keys.Text("You") == "1", FilterIsFrom = filterIsFrom
        };
    }

    private static ChartListAddress SongsIn(ChartListKeys keys)
    {
        var (mixes, (sort, isTurnedRound)) = (ChartListMixes.Read(keys.Text("Mixes")), SongListSorts.Read(keys.Text("Sort") ?? ""));
        return new ChartListAddress(keys.Text("Text"), keys.Text("Filter"), null, isTurnedRound, Math.Max(1, keys.Number("Page") ?? 1), WrittenFor(keys) != null)
        {
            Of = Listed.Songs, SongSort = sort, Mixes = mixes, You = mixes != null && keys.Text("You") == "1", FilterIsFrom = WrittenFor(keys)
        };
    }

    private static IReadOnlyList<MixEnum>? WrittenFor(ChartListKeys keys)
    {
        return keys.Text("Filter") == null ? null : ChartListMixes.Read(keys.Text("FilterFrom"));
    }
}
