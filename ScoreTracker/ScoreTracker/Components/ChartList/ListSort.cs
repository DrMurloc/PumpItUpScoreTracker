using Microsoft.Extensions.Localization;
using ScoreTracker.Catalog.Contracts;

namespace ScoreTracker.Web.Components.ChartList;

public sealed record ListSort(ChartSearchSort By, string Words, string First, string Turned)
{
    private bool StartsUp => By == ChartSearchSort.Name;

    public string WayOf(bool isTurnedRound) => isTurnedRound ? Turned : First;

    public bool IsDown(bool isTurnedRound) => StartsUp == isTurnedRound;

    public static ListSort In(IReadOnlyList<ListSort> offered, ChartSearchSort inUse) =>
        offered.FirstOrDefault(sort => sort.By == inUse) ?? offered.First(sort => sort.By == ChartSearchSort.Level);

    public static IReadOnlyList<ListSort> OfferedTo(bool isSignedIn, bool overSeveralMixes, IStringLocalizer<App> L)
    {
        ListSort[] everybodys =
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
        ListSort[] throughTheMixes = overSeveralMixes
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
