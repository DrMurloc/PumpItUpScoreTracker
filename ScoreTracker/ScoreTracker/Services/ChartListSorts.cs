using ScoreTracker.Catalog.Contracts;

namespace ScoreTracker.Web.Services;

public static class ChartListSorts
{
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
        [ChartSearchSort.MyRecent] = "My recent",
        [ChartSearchSort.MixesItStoodOn] = "Mixes it stood on",
        [ChartSearchSort.LevelChanges] = "Level changes"
    };

    public static string NameOf(ChartSearchSort sort)
    {
        return Names[sort];
    }

    public static string Write(ChartSearchSort sort, bool isTurnedRound)
    {
        return WrittenSort.Of(NameOf(sort), isTurnedRound);
    }

    internal static (ChartSearchSort? Sort, bool IsTurnedRound) Read(string written)
    {
        return WrittenSort.Read(written, Names);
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
