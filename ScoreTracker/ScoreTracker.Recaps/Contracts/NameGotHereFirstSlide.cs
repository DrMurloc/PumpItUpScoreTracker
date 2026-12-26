namespace ScoreTracker.Recaps.Contracts;

[ExcludeFromCodeCoverage]
public sealed record NameGotHereFirstSlide(IReadOnlyList<WeekOnTheBoards> Weeks)
{
    public int? BestPlace { get; init; }

    public Guid? ChartOfTheBestPlace { get; init; }
}

[ExcludeFromCodeCoverage]
public sealed record WeekOnTheBoards(DateOnly Day, int Boards);
