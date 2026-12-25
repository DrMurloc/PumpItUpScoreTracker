namespace ScoreTracker.Recaps.Domain;

internal sealed class BestPasses
{
    private readonly IReadOnlyDictionary<Guid, OnAChart> _charts;
    private readonly IReadOnlyDictionary<Guid, int> _numbers;

    public BestPasses(IEnumerable<(Guid Person, PlayerOnMix Player)> players)
    {
        var numbers = new Dictionary<Guid, int>();
        var passes = new Dictionary<Guid, List<(int Score, int Person)>>();
        foreach (var (person, player) in players)
        {
            var number = numbers[person] = numbers.Count;
            foreach (var passed in player.PassedCharts.Values)
            {
                if (passed.BestScore is not { } score) continue;
                if (!passes.TryGetValue(passed.Chart.Id, out var onChart))
                    passes[passed.Chart.Id] = onChart = new List<(int, int)>();
                onChart.Add((score, number));
            }
        }

        _numbers = numbers;
        _charts = passes.ToDictionary(chart => chart.Key, chart => OnAChart.Of(chart.Value));
    }

    public int People(Guid chartId, Guid leavingOut)
    {
        return _charts.TryGetValue(chartId, out var chart)
            ? chart.Scores.Length - (ScoreOf(leavingOut, chart) == null ? 0 : 1)
            : 0;
    }

    public bool HasNothingAbove(Guid chartId, int score, Guid leavingOut)
    {
        return !_charts.TryGetValue(chartId, out var chart)
               || chart.Below(score + 1) + (ScoreOf(leavingOut, chart) > score ? 1 : 0) == chart.Scores.Length;
    }

    public int PeopleBelow(Guid chartId, int score, Guid leavingOut)
    {
        return _charts.TryGetValue(chartId, out var chart)
            ? chart.Below(score) - (ScoreOf(leavingOut, chart) < score ? 1 : 0)
            : 0;
    }

    private int? ScoreOf(Guid person, OnAChart chart)
    {
        return _numbers.TryGetValue(person, out var number) && Array.IndexOf(chart.People, number) is >= 0 and var place
            ? chart.Scores[place]
            : null;
    }

    private sealed record OnAChart(int[] Scores, int[] People)
    {
        public static OnAChart Of(IEnumerable<(int Score, int Person)> passes)
        {
            var inOrder = passes.OrderBy(pass => pass.Score).ToArray();
            return new OnAChart(inOrder.Select(pass => pass.Score).ToArray(), inOrder.Select(pass => pass.Person).ToArray());
        }

        public int Below(int score)
        {
            int low = 0, high = Scores.Length;
            while (low < high)
            {
                var middle = (low + high) / 2;
                if (Scores[middle] < score) low = middle + 1;
                else high = middle;
            }

            return low;
        }
    }
}
