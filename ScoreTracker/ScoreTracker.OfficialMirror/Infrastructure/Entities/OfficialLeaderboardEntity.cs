using System.ComponentModel.DataAnnotations;

namespace ScoreTracker.OfficialMirror.Infrastructure.Entities;

internal sealed class OfficialLeaderboardEntity
{
    [Key] public int Id { get; set; }
    public Guid MixId { get; set; }
    [MaxLength(20)] public string LeaderboardType { get; set; } = string.Empty;
    [MaxLength(200)] public string Name { get; set; } = string.Empty;
    public Guid? ChartId { get; set; }
    [MaxLength(20)] public string? ChartType { get; set; }
    public int? Level { get; set; }
}
