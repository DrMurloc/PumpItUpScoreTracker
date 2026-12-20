namespace ScoreTracker.OfficialMirror.Infrastructure.Entities;

internal sealed class OfficialChartPopularityEntity
{
    public int SnapshotId { get; set; }
    public Guid ChartId { get; set; }
    public int Place { get; set; }
}
