using System.ComponentModel.DataAnnotations;

namespace ScoreTracker.PlayerProgress.Infrastructure.Entities;

internal sealed class PlayerFolderLevelEntity
{
    public Guid UserId { get; set; }
    public Guid MixId { get; set; }

    public short SeasonId { get; set; }

    [MaxLength(32)] public string ChartType { get; set; } = string.Empty;

    public int Level { get; set; }

    public int Size { get; set; }

    public int Played { get; set; }

    public int AverageScore { get; set; }

    public int TierScore { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }
}
