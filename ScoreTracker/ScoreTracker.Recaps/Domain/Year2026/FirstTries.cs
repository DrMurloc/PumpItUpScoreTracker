namespace ScoreTracker.Recaps.Domain.Year2026;

internal static class FirstTries
{
    public static IEnumerable<RecapPlay> Of(PlayerOnMix player)
    {
        return player.Plays.DistinctBy(play => play.Chart.Id)
            .Where(first => first.HasJudgments && first.Chart.IsASingleOrDouble());
    }
}
