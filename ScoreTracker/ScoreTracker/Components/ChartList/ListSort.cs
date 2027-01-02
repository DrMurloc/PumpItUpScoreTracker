using Microsoft.Extensions.Localization;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Web.Services;

namespace ScoreTracker.Web.Components.ChartList;

public abstract record ListSort(string Words, string First, string Turned)
{
    protected abstract bool StartsUp { get; }

    public string WayOf(bool isTurnedRound) => isTurnedRound ? Turned : First;

    public bool IsDown(bool isTurnedRound) => StartsUp == isTurnedRound;

    public abstract bool IsIn(ChartListAddress asked);

    public abstract ChartListAddress Sorting(ChartListAddress asked);

    public static ListSort In(IReadOnlyList<ListSort> offered, ChartListAddress asked) =>
        offered.FirstOrDefault(sort => sort.IsIn(asked)) ?? offered.First(sort => sort.IsIn(ChartListAddress.Empty with { Of = asked.Of }));

    public static IReadOnlyList<ListSort> OfferedOn(Listed list, bool isSignedIn, bool overSeveralMixes, IStringLocalizer<App> L) =>
        list switch
        {
            Listed.Charts => ChartSort.OfferedTo(isSignedIn, overSeveralMixes, L),
            Listed.Songs => SongSort.All(L),
            _ => PeopleSort.All(list, L)
        };
}

public sealed record PeopleSort(PeopleListSort By, string Words, string First, string Turned) : ListSort(Words, First, Turned)
{
    protected override bool StartsUp => By == PeopleListSort.Name;

    public override bool IsIn(ChartListAddress asked) => asked.PeopleSortInUse == By;

    public override ChartListAddress Sorting(ChartListAddress asked) => asked.SortedBy(By);

    public static IReadOnlyList<PeopleSort> All(Listed list, IStringLocalizer<App> L) =>
    [
        new(PeopleListSort.Made, list == Listed.SongArtists ? L["Songs"] : L["Charts: Charts"], L["most first"], L["fewest first"]),
        new(PeopleListSort.Name, L["Name"], L["A to Z"], L["Z to A"]),
        new(PeopleListSort.First, list == Listed.SongArtists ? L["First song"] : L["First chart"], L["newest first"], L["oldest first"])
    ];
}

public sealed record SongSort(SongListSort By, string Words, string First, string Turned) : ListSort(Words, First, Turned)
{
    protected override bool StartsUp => By == SongListSort.Name;

    public override bool IsIn(ChartListAddress asked) => asked.SongSortInUse == By;

    public override ChartListAddress Sorting(ChartListAddress asked) => asked.SortedBy(By);

    public static IReadOnlyList<SongSort> All(IStringLocalizer<App> L) =>
    [
        new(SongListSort.Name, L["Name"], L["A to Z"], L["Z to A"]),
        new(SongListSort.FirstMix, L["First mix"], L["newest first"], L["oldest first"]),
        new(SongListSort.MixesItWasOn, L["Mixes it was on"], L["most first"], L["fewest first"]),
        new(SongListSort.ChartsFound, L["Charts found"], L["most first"], L["fewest first"]),
        new(SongListSort.Bpm, L["BPM"], L["fastest first"], L["slowest first"]),
        new(SongListSort.Length, L["Length"], L["longest first"], L["shortest first"])
    ];
}

public sealed record ChartSort(ChartSearchSort By, string Words, string First, string Turned) : ListSort(Words, First, Turned)
{
    protected override bool StartsUp => By == ChartSearchSort.Name;

    public override bool IsIn(ChartListAddress asked) => asked.SortInUse == By;

    public override ChartListAddress Sorting(ChartListAddress asked) => asked.SortedBy(By);

    public static IReadOnlyList<ChartSort> OfferedTo(bool isSignedIn, bool overSeveralMixes, IStringLocalizer<App> L)
    {
        ChartSort[] everybodys =
        [
            new(ChartSearchSort.Level, L["Level"], L["highest first"], L["lowest first"]),
            new(ChartSearchSort.ScoringLevel, L["Scoring level"], L["highest first"], L["lowest first"]),
            new(ChartSearchSort.PassDifficulty, L["Pass Difficulty"], L["Charts: hardest first"], L["Charts: easiest first"]),
            new(ChartSearchSort.Popularity, L["Popularity"], L["most first"], L["fewest first"]),
            new(ChartSearchSort.DebutEra, L["Newest content"], L["newest first"], L["oldest first"]),
            new(ChartSearchSort.Name, L["Name"], L["A to Z"], L["Z to A"]),
            new(ChartSearchSort.Bpm, L["BPM"], L["fastest first"], L["slowest first"]),
            new(ChartSearchSort.Nps, L["NPS"], L["highest first"], L["lowest first"]),
            new(ChartSearchSort.Duration, L["Duration"], L["longest first"], L["shortest first"])
        ];
        ChartSort[] throughTheMixes = overSeveralMixes
            ? [new(ChartSearchSort.MixesItStoodOn, L["Mixes it stood on"], L["most first"], L["fewest first"]), new(ChartSearchSort.LevelChanges, L["Level changes"], L["most first"], L["fewest first"])]
            : [];
        return isSignedIn
            ?
            [
                new(ChartSearchSort.YoursFirst, L["Yours first"], L["most mixes"], L["fewest mixes"]),
                .. everybodys,
                new(ChartSearchSort.MyGrade, L["Charts: My grade"], L["highest first"], L["lowest first"]),
                new(ChartSearchSort.MyRecent, L["My recent"], L["newest first"], L["oldest first"]),
                .. throughTheMixes
            ]
            : [.. everybodys, .. throughTheMixes];
    }
}
