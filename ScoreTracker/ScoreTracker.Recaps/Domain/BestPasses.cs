namespace ScoreTracker.Recaps.Domain;

internal sealed class BestPasses
{
    private readonly IReadOnlyDictionary<Guid, int[]> _scores;

    public BestPasses(IEnumerable<PlayerOnMix> players)
    {
        var scores = new Dictionary<Guid, List<int>>();
        foreach (var passed in players.SelectMany(p => p.PassedCharts.Values))
        {
            if (passed.BestScore is not { } score) continue;
            if (!scores.TryGetValue(passed.Chart.Id, out var onChart))
                scores[passed.Chart.Id] = onChart = new List<int>();
            onChart.Add(score);
        }

        _scores = scores.ToDictionary(chart => chart.Key, chart => chart.Value.Order().ToArray());
    }

    public int PeopleBelow(Guid chartId, int score)
    {
        if (!_scores.TryGetValue(chartId, out var scores)) return 0;

        int low = 0, high = scores.Length;
        while (low < high)
        {
            var middle = (low + high) / 2;
            if (scores[middle] < score) low = middle + 1;
            else high = middle;
        }

        return low;
    }
}
