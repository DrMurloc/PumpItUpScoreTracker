namespace ScoreTracker.Randomizer.Contracts.Queries
{
    [ExcludeFromCodeCoverage]
    public sealed record GetPlanOfAMatchQuery(DrawDto Match) : IQuery<DrawDto>;
}
