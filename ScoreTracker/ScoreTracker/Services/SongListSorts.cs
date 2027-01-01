using ScoreTracker.Catalog.Contracts;

namespace ScoreTracker.Web.Services;

public static class SongListSorts
{
    private static readonly IReadOnlyDictionary<SongListSort, string> Names = new Dictionary<SongListSort, string>
    {
        [SongListSort.Name] = "Name",
        [SongListSort.FirstMix] = "First mix",
        [SongListSort.MixesItWasOn] = "Mixes it was on",
        [SongListSort.ChartsFound] = "Charts found",
        [SongListSort.Bpm] = "BPM",
        [SongListSort.Length] = "Length"
    };

    public static string Write(SongListSort sort, bool isTurnedRound)
    {
        return WrittenSort.Of(Names[sort], isTurnedRound);
    }

    internal static (SongListSort? Sort, bool IsTurnedRound) Read(string written)
    {
        return WrittenSort.Read(written, Names);
    }
}

internal static class WrittenSort
{
    private const string TurnedRound = "~back";

    public static string Of(string name, bool isTurnedRound)
    {
        return $"{name}{(isTurnedRound ? TurnedRound : "")}";
    }

    public static (T? Sort, bool IsTurnedRound) Read<T>(string written, IReadOnlyDictionary<T, string> names) where T : struct, Enum
    {
        var isTurnedRound = written.EndsWith(TurnedRound, StringComparison.OrdinalIgnoreCase);
        var name = isTurnedRound ? written[..^TurnedRound.Length] : written;
        T? sort = names.Any(Fits) ? names.First(Fits).Key : null;
        return (sort, sort != null && isTurnedRound);

        bool Fits(KeyValuePair<T, string> each)
        {
            return each.Value.Equals(name, StringComparison.OrdinalIgnoreCase);
        }
    }
}
