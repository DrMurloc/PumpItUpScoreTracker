using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Recaps.Domain.Year2026;

internal sealed class FinishedTogether
{
    private static readonly long AtMostApart = TimeSpan.FromSeconds(1).Ticks;

    private readonly IReadOnlyDictionary<Name, (Finish Finish, int LastInARow)[]> _finishes;

    public FinishedTogether(IEnumerable<(Guid Person, RecapPlay Play)> datedPlays)
    {
        _finishes = datedPlays.GroupBy(finish => finish.Play.Chart.Song.Name, finish => new Finish(finish.Person, finish.Play))
            .ToDictionary(song => song.Key, song => InOrder(song));
    }

    public IReadOnlyDictionary<Guid, int> SongsWithEachOther(Guid person, IEnumerable<RecapPlay> datedPlays)
    {
        var songs = new Dictionary<Guid, int>();
        foreach (var other in datedPlays.SelectMany(play =>
                     OthersAtTheSameMoment(person, play).Select(other => other.Person).Distinct()))
            songs[other] = songs.GetValueOrDefault(other) + 1;
        return songs;
    }

    public IEnumerable<Finish> OthersAtTheSameMoment(Guid person, RecapPlay play)
    {
        if (!_finishes.TryGetValue(play.Chart.Song.Name, out var finishes)) yield break;

        var until = play.At.UtcTicks + AtMostApart;
        for (var i = FirstFrom(finishes, play.At.UtcTicks - AtMostApart);
             i < finishes.Length && finishes[i].Finish.At <= until;
             i++)
        {
            if (finishes[i].Finish.Person == person) i = finishes[i].LastInARow;
            else yield return finishes[i].Finish;
        }
    }

    private static (Finish Finish, int LastInARow)[] InOrder(IEnumerable<Finish> song)
    {
        var finishes = song.OrderBy(finish => finish.At).Select((finish, i) => (Finish: finish, LastInARow: i)).ToArray();
        for (var i = finishes.Length - 2; i >= 0; i--)
            if (finishes[i].Finish.Person == finishes[i + 1].Finish.Person)
                finishes[i].LastInARow = finishes[i + 1].LastInARow;
        return finishes;
    }

    private static int FirstFrom((Finish Finish, int LastInARow)[] finishes, long moment)
    {
        int low = 0, high = finishes.Length;
        while (low < high)
        {
            var middle = (low + high) / 2;
            if (finishes[middle].Finish.At < moment) low = middle + 1;
            else high = middle;
        }

        return low;
    }
}

internal readonly record struct Finish(Guid Person, long At, Guid ChartId, int? Score, bool IsAJudgedPerfectGame)
{
    public Finish(Guid person, RecapPlay play)
        : this(person, play.At.UtcTicks, play.Chart.Id, play.Score, play is { IsAPerfectGame: true, HasJudgments: true })
    {
    }
}
