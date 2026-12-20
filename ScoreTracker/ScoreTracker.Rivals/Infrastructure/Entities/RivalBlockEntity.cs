namespace ScoreTracker.Rivals.Infrastructure.Entities;

internal sealed class RivalBlockEntity
{
    public Guid UserId { get; set; }

    public Guid BlockedUserId { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
}
