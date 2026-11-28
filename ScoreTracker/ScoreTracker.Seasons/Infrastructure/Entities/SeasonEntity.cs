namespace ScoreTracker.Seasons.Infrastructure.Entities;

internal sealed class SeasonEntity
{
    public short Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public DateTimeOffset StartsAt { get; set; }

    public DateTimeOffset EndsAt { get; set; }

    public DateTimeOffset? SealedAt { get; set; }

    public bool IsBalanced { get; set; }
}
