namespace ScoreTracker.Randomizer.Contracts.Queries
{
    [ExcludeFromCodeCoverage]
    public sealed record GetNextDealQuery(OpenDraw Draw) : IQuery<NextDeal>;
}
