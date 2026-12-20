using System.ComponentModel.DataAnnotations;

namespace ScoreTracker.OfficialMirror.Infrastructure.Entities;

internal sealed class OfficialFolderRecordEntity
{
    public Guid MixId { get; set; }
    [MaxLength(20)] public string ChartType { get; set; } = string.Empty;
    public int Level { get; set; }
    public int HighScore { get; set; }
    public int AchievedSnapshotId { get; set; }
}
