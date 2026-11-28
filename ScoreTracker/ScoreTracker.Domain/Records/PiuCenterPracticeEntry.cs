namespace ScoreTracker.Domain.Records
{
    [ExcludeFromCodeCoverage]
    public sealed record PiuCenterPracticeEntry(
        string Skill,
        string SordLevel,
        int Rank,
        string ExternalKey);
}
