using ScoreTracker.Recaps.Domain.Year2026;

namespace ScoreTracker.Recaps.Domain;

internal sealed class BestPassesOfOthers
{
    private readonly IReadOnlyDictionary<Guid, List<int>> _scores;

    public BestPassesOfOthers(PlayerOnMix player, IEnumerable<BestPass> others)
    {
        _scores = player.PassedCharts.Keys.ToDictionary(chart => chart, _ => new List<int>());
        foreach (var pass in others)
            if (_scores.TryGetValue(pass.ChartId, out var scores)) scores.Add(pass.Score);
    }

    public int People(Guid chartId)
    {
        return _scores[chartId].Count;
    }

    public int PeopleBelow(Guid chartId, int score)
    {
        return _scores[chartId].Count(other => other < score);
    }

    public bool HasNothingAbove(Guid chartId, int score)
    {
        return _scores[chartId].All(other => other <= score);
    }
}
