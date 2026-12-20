using System.ComponentModel.DataAnnotations;

namespace ScoreTracker.OfficialMirror.Infrastructure.Entities;

internal sealed class OfficialWeeklyHighlightEntity
{
    [Key] public int Id { get; set; }
    public int SnapshotId { get; set; }
    public Guid MixId { get; set; }
    [MaxLength(30)] public string Kind { get; set; } = string.Empty;
    public int SortOrder { get; set; }
    public int? PlayerId { get; set; }
    public int? DethronedPlayerId { get; set; }
    public int? LeaderboardId { get; set; }
    public Guid? ChartId { get; set; }
    [MaxLength(20)] public string? ChartType { get; set; }
    public int? Level { get; set; }
    [MaxLength(10)] public string? GradeBand { get; set; }
    public decimal? Score { get; set; }
    public decimal? PrevValue { get; set; }
    public decimal? NewValue { get; set; }

    public bool IsSupplemented { get; set; }
}
