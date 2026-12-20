namespace ScoreTracker.OfficialMirror.Infrastructure.Entities;

internal sealed class OfficialLeaderboardPlacementEntity
{
    public int SnapshotId { get; set; }
    public int LeaderboardId { get; set; }
    public int PlayerId { get; set; }
    public int Place { get; set; }
    public decimal Score { get; set; }

    public bool IsSupplemented { get; set; }
}
