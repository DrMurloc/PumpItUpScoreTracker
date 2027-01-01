using ScoreTracker.Catalog.Contracts;

namespace ScoreTracker.Web.Services;

public static class ChartListSorts
{
    private const string TurnedRound = "~back";

    private static readonly IReadOnlyDictionary<ChartSearchSort, string> Names = new Dictionary<ChartSearchSort, string>
    {
        [ChartSearchSort.YoursFirst] = "Yours first",
        [ChartSearchSort.Level] = "Level",
        [ChartSearchSort.ScoringLevel] = "Scoring level",
        [ChartSearchSort.PassDifficulty] = "Pass Difficulty",
        [ChartSearchSort.Popularity] = "Popularity",
        [ChartSearchSort.DebutEra] = "Newest content",
        [ChartSearchSort.Name] = "Name",
        [ChartSearchSort.Bpm] = "BPM",
        [ChartSearchSort.Nps] = "NPS",
        [ChartSearchSort.Duration] = "Duration",
        [ChartSearchSort.MyGrade] = "My grade",
        [ChartSearchSort.MyRecent] = "My recent"
    };

    public static string NameOf(ChartSearchSort sort)
    {
        return Names[sort];
    }

    public static string? Write(ChartSearchSort? sort, bool isTurnedRound)
    {
        return (sort ?? ChartSearchSort.Level, isTurnedRound) is (ChartSearchSort.Level, false)
            ? null
            : $"{NameOf(sort ?? ChartSearchSort.Level)}{(isTurnedRound ? TurnedRound : "")}";
    }

    internal static (ChartSearchSort? Sort, bool IsTurnedRound) Read(string written)
    {
        var isTurnedRound = written.EndsWith(TurnedRound, StringComparison.OrdinalIgnoreCase);
        var name = isTurnedRound ? written[..^TurnedRound.Length] : written;
        ChartSearchSort? sort = Names.Any(Fits) ? Names.First(Fits).Key : null;
        return (sort, sort != null && isTurnedRound);

        bool Fits(KeyValuePair<ChartSearchSort, string> each)
        {
            return each.Value.Equals(name, StringComparison.OrdinalIgnoreCase);
        }
    }

    internal static (ChartSearchSort? Sort, bool IsTurnedRound) ReadOlder(ChartSearchSort? sort, string? direction)
    {
        var ran = sort ?? ChartSearchSort.Level;
        var wentDown = direction?.ToLowerInvariant() switch
        {
            "asc" => false,
            "desc" => true,
            _ => ran is not (ChartSearchSort.Name or ChartSearchSort.Duration or ChartSearchSort.DebutEra)
        };
        var isTurnedRound = wentDown == (ran == ChartSearchSort.Name);
        return (isTurnedRound ? ran : sort, isTurnedRound);
    }
}
