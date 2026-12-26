namespace ScoreTracker.Recaps.Contracts;

[ExcludeFromCodeCoverage]
public abstract record InPlaceOfARecap
{
    public sealed record NothingOnRecord(UsualImport? Usual) : InPlaceOfARecap;

    public sealed record OnItsWay : InPlaceOfARecap;

    public sealed record NothingThisYear(int PassedOnPhoenix, int PerfectGames, ScoreOnAMix? Hardest) : InPlaceOfARecap;

    public sealed record TooLate(int Plays) : InPlaceOfARecap;

    public sealed record SatThisOneOut : InPlaceOfARecap;
}
