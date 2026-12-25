using ScoreTracker.Recaps.Contracts;

namespace ScoreTracker.Recaps.Domain;

internal static class AheadOfTheMost
{
    public static AheadOf? Of(PlayerOnMix player, BestPasses everybody)
    {
        return player.PassedCharts.Values.Where(p => p.BestScore != null)
            .Select(p => (p.Chart, Score: p.BestScore!.Value,
                People: everybody.PeopleBelow(p.Chart.Id, p.BestScore.Value)))
            .Where(p => p.People > 0)
            .OrderByDescending(p => p.People).ThenBy(p => p.Chart.FullName(), StringComparer.Ordinal)
            .Select(p => new AheadOf(p.Chart.Id, p.Score, p.People))
            .FirstOrDefault();
    }
}
