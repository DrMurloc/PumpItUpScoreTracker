using ScoreTracker.Catalog.Contracts;

namespace ScoreTracker.Web.Services;

public static class PeopleListSorts
{
    private static readonly IReadOnlyDictionary<PeopleListSort, string> OfSongArtists = new Dictionary<PeopleListSort, string>
    {
        [PeopleListSort.Made] = "Songs",
        [PeopleListSort.Name] = "Name",
        [PeopleListSort.First] = "First song"
    };

    private static readonly IReadOnlyDictionary<PeopleListSort, string> OfStepArtists = new Dictionary<PeopleListSort, string>
    {
        [PeopleListSort.Made] = "Charts",
        [PeopleListSort.Name] = "Name",
        [PeopleListSort.First] = "First chart"
    };

    public static string Write(Listed of, PeopleListSort sort, bool isTurnedRound)
    {
        return WrittenSort.Of(NamesOn(of)[sort], isTurnedRound);
    }

    internal static (PeopleListSort? Sort, bool IsTurnedRound) Read(Listed of, string written)
    {
        return WrittenSort.Read(written, NamesOn(of));
    }

    private static IReadOnlyDictionary<PeopleListSort, string> NamesOn(Listed of)
    {
        return of == Listed.StepArtists ? OfStepArtists : OfSongArtists;
    }
}
