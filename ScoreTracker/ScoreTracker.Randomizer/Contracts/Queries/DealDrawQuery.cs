namespace ScoreTracker.Randomizer.Contracts.Queries
{
    [ExcludeFromCodeCoverage]
    public sealed record DealDrawQuery(OpenDraw Draw) : IQuery<OpenDraw>;
}
