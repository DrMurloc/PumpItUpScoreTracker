namespace ScoreTracker.Randomizer.Contracts.Queries
{
    [ExcludeFromCodeCoverage]
    public sealed record DealCardQuery(OpenDraw Draw, int Bucket, int? Place = null, Guid? InPlaceOf = null)
        : IQuery<DealtCard?>;
}
