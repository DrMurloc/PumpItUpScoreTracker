using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Recaps.Domain.Year2026;

internal sealed class FinishedTogether
{
    private static readonly long AtMostApart = TimeSpan.FromSeconds(1).Ticks;

    private readonly IReadOnlyDictionary<Name, (long At, Guid Person)[]> _finishes;

    public FinishedTogether(IEnumerable<(Guid Person, RecapPlay Play)> datedPlays)
    {
        _finishes = datedPlays
            .GroupBy(finish => finish.Play.Chart.Song.Name, finish => (At: finish.Play.At.UtcTicks, finish.Person))
            .ToDictionary(song => song.Key, song => song.OrderBy(finish => finish.At).ToArray());
    }

    public IReadOnlyDictionary<Guid, int> SongsWithEachOther(Guid person, IEnumerable<RecapPlay> datedPlays)
    {
        var songs = new Dictionary<Guid, int>();
        foreach (var other in datedPlays.SelectMany(play => OthersAtTheSameMoment(person, play)))
            songs[other] = songs.GetValueOrDefault(other) + 1;
        return songs;
    }

    private IEnumerable<Guid> OthersAtTheSameMoment(Guid person, RecapPlay play)
    {
        if (!_finishes.TryGetValue(play.Chart.Song.Name, out var finishes)) return Array.Empty<Guid>();

        var from = play.At.UtcTicks - AtMostApart;
        var until = play.At.UtcTicks + AtMostApart;
        return finishes.Skip(FirstFrom(finishes, from)).TakeWhile(finish => finish.At <= until)
            .Select(finish => finish.Person).Where(other => other != person).Distinct();
    }

    private static int FirstFrom((long At, Guid Person)[] finishes, long moment)
    {
        int low = 0, high = finishes.Length;
        while (low < high)
        {
            var middle = (low + high) / 2;
            if (finishes[middle].At < moment) low = middle + 1;
            else high = middle;
        }

        return low;
    }
}
