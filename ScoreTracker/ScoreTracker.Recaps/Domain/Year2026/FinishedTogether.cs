using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Recaps.Domain.Year2026;

internal sealed class FinishedTogether
{
    private static readonly long AtMostApart = TimeSpan.FromSeconds(1).Ticks;

    private readonly (long At, int Person, int Finish)[] _inOrder;
    private readonly IReadOnlyList<YearForOthers> _people;
    private readonly IReadOnlyDictionary<Guid, int> _songs;

    public FinishedTogether(IEnumerable<YearForOthers> people, IReadOnlyDictionary<Guid, Chart> charts)
    {
        _people = people.OrderBy(person => person.Person).ToArray();
        _songs = charts.Values.GroupBy(chart => chart.Song.Name).SelectMany((song, i) => song.Select(chart => (chart.Id, Song: i)))
            .ToDictionary(chart => chart.Id, chart => chart.Song);
        _inOrder = _people.SelectMany((person, i) => person.Finishes.Select((finish, j) => (Finish: finish, Number: j))
            .Where(one => _songs.ContainsKey(one.Finish.ChartId))
            .DistinctBy(one => (_songs[one.Finish.ChartId], one.Finish.At / TimeSpan.TicksPerSecond))
            .Select(one => (one.Finish.At, i, one.Number))).Order().ToArray();
    }

    public ILookup<Guid, RecapPlay> SongsWithEachOther(Guid person, IEnumerable<RecapPlay> datedPlays)
    {
        return datedPlays.SelectMany(play => OthersAtTheSameMoment(person, play)
            .Select(other => other.Person).Distinct().Select(other => (Other: other, Play: play))).ToLookup(song => song.Other, song => song.Play);
    }

    public IReadOnlyList<int> SongsWithEachOther(Guid person, IEnumerable<Finish> finishes)
    {
        return finishes.SelectMany(finish => OthersAtTheSameMoment(person, finish)
            .Select(other => other.Person).Distinct()).CountBy(other => other).Select(other => other.Value).ToArray();
    }

    public IReadOnlyList<(Guid Person, Finish Finish)> OthersAtTheSameMoment(Guid person, RecapPlay play)
    {
        return play.IsFromAnImport ? OthersAtTheSameMoment(person, Finish.Of(play)) : [];
    }

    public IEnumerable<((Guid Person, Finish Finish) One, (Guid Person, Finish Finish) Other)> AtTheVerySameMoment()
    {
        for (var i = 0; i < _inOrder.Length; i++)
            for (var j = i + 1; j < _inOrder.Length && _inOrder[j].At == _inOrder[i].At; j++)
                yield return (Of(i), Of(j));
    }

    private IReadOnlyList<(Guid Person, Finish Finish)> OthersAtTheSameMoment(Guid person, Finish finish)
    {
        if (!_songs.TryGetValue(finish.ChartId, out var song)) return Array.Empty<(Guid, Finish)>();

        List<(Guid, Finish)>? others = null;
        for (var i = FirstFrom(finish.At - AtMostApart); i < _inOrder.Length && _inOrder[i].At <= finish.At + AtMostApart; i++)
        {
            var other = Of(i);
            if (other.Person != person && _songs[other.Finish.ChartId] == song) (others ??= []).Add(other);
        }

        return others != null ? others : Array.Empty<(Guid, Finish)>();
    }

    private (Guid Person, Finish Finish) Of(int place)
    {
        var (_, person, finish) = _inOrder[place];
        return (_people[person].Person, _people[person].Finishes[finish]);
    }

    private int FirstFrom(long moment)
    {
        int low = 0, high = _inOrder.Length;
        while (low < high)
        {
            var middle = (low + high) / 2;
            if (_inOrder[middle].At < moment) low = middle + 1;
            else high = middle;
        }

        return low;
    }
}
