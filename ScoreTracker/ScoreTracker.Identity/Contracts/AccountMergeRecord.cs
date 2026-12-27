namespace ScoreTracker.Identity.Contracts;

[ExcludeFromCodeCoverage]
public sealed record AccountMergeRecord(
    Guid Id,
    Guid SurvivorUserId,
    Guid RetiredUserId,
    DateTimeOffset CreatedAt,
    DateTimeOffset PurgeAfter)
{
    public static readonly TimeSpan GracePeriod = TimeSpan.FromDays(30);

    public IReadOnlyList<string> MovedProviders { get; init; } = Array.Empty<string>();
}
