namespace ScoreTracker.Recaps.Domain;

internal sealed record RatedOnPhoenix(Rated? LastBeforeTheTime, Rated? LastInIt)
{
    public static readonly RatedOnPhoenix Never = new(null, null);

    public int PassesGained => LastBeforeTheTime is { } before && LastInIt is { } now
        ? Math.Max(0, now.PassedCharts - before.PassedCharts)
        : 0;
}

internal sealed record Rated(DateOnly Day, double CompetitiveLevel, int PassedCharts);
