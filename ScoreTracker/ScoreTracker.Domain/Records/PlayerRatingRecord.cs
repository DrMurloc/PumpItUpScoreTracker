namespace ScoreTracker.Domain.Records
{
    [ExcludeFromCodeCoverage]
    public sealed record PlayerRatingRecord(Guid UserId, DateTimeOffset Date, double CompetitiveLevel,
        double SinglesLevel,
        double DoublesLevel, double CoOpRating, int PassCount, double? SkillRating = null)
    {
    }
}
