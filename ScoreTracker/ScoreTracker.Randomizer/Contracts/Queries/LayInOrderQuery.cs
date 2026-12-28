namespace ScoreTracker.Randomizer.Contracts.Queries
{
    [ExcludeFromCodeCoverage]
    public sealed record LayInOrderQuery(OpenDraw Draw) : IQuery<OpenDraw>;
}
