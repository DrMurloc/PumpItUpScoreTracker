namespace ScoreTracker.Recaps.Domain;

internal sealed record RatedOnPhoenix(Rated? LastBeforeTheTime, Rated? LastInIt)
{
    public static readonly RatedOnPhoenix Never = new(null, null);
}

internal sealed record Rated(DateOnly Day, double CompetitiveLevel);
