using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ScoreTracker.OfficialMirror.Infrastructure.Entities;

internal sealed class OfficialBoardRecordEntity
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.None)]
    public int LeaderboardId { get; set; }

    public int HighScore { get; set; }
    public int AchievedSnapshotId { get; set; }
}
