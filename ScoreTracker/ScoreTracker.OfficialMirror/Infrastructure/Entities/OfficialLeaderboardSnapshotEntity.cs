using System.ComponentModel.DataAnnotations;

namespace ScoreTracker.OfficialMirror.Infrastructure.Entities;

internal sealed class OfficialLeaderboardSnapshotEntity
{
    [Key] public int Id { get; set; }
    public Guid MixId { get; set; }
    public DateTimeOffset StartedAt { get; set; }

    public DateTimeOffset LastProgressAt { get; set; }

    public DateTimeOffset? CompletedAt { get; set; }
    public bool IsBaseline { get; set; }
    [MaxLength(40)] public string Stage { get; set; } = string.Empty;
    public int BoardsExpected { get; set; }
    public int BoardsWritten { get; set; }
    public int BoardsSkipped { get; set; }
    [MaxLength(2000)] public string? Error { get; set; }
}
