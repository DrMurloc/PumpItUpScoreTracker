using ScoreTracker.Recaps.Contracts;

namespace ScoreTracker.Recaps.Domain;

internal static class AheadOfTheMost
{
    private const int PeopleWorthASlide = 10;

    public static AheadSlide? WorthASlide(PlayerOnMix player, Guid person, BestPasses everybody, bool isAlready)
    {
        return Of(player, person, everybody) is { People: >= PeopleWorthASlide } ahead
            ? new AheadSlide(ahead.People, new ScoreOnAMix(player.Mix, ahead.ChartId, ahead.Score), isAlready)
            : null;
    }

    public static AheadOf? Of(PlayerOnMix player, Guid person, BestPasses everybody)
    {
        return player.PassedCharts.Values.Where(p => p.BestScore != null)
            .Select(p => (p.Chart, Score: p.BestScore!.Value,
                People: everybody.PeopleBelow(p.Chart.Id, p.BestScore.Value, person)))
            .Where(p => p.People > 0)
            .OrderByDescending(p => p.People).ThenBy(p => p.Chart.FullName(), StringComparer.Ordinal)
            .Select(p => new AheadOf(p.Chart.Id, p.Score, p.People))
            .FirstOrDefault();
    }
}
