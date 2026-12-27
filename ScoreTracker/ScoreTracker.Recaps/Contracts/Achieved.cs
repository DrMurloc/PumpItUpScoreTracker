namespace ScoreTracker.Recaps.Contracts;

[ExcludeFromCodeCoverage]
public sealed record Achieved(Guid? ChartId, int? Number, int? Of, int? Score)
{
    public IReadOnlyList<Guid>? InCommunities { get; init; }
}
