using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace ScoreTracker.PlayerProgress.Infrastructure.Entities;

[Index(nameof(UserId), nameof(MixId), nameof(OccurredAt))]
internal sealed class ScoreHighlightEntity
{
    [Key] public Guid Id { get; set; }

    [Required] public Guid UserId { get; set; }

    [Required] public Guid MixId { get; set; }

    [Required] public Guid ChartId { get; set; }

    public Guid? SessionId { get; set; }

    [Required] public DateTimeOffset OccurredAt { get; set; }

    [Required]
    public int Flags { get; set; }

    [Required]
    public int Level { get; set; }

    public double? ScoringLevel { get; set; }

    public int? PumbilityRank { get; set; }

    public int? FolderDebutOrdinal { get; set; }

    public int? PeerCount { get; set; }

    public int? PeerBetterCount { get; set; }

    public int? PeerPgCount { get; set; }

    public string? SkillTitleName { get; set; }

    public int? SkillTitleScore { get; set; }

    public int? SkillTitleThreshold { get; set; }

    public double? PeerPercentile { get; set; }

    public int? AttemptsBeforeClear { get; set; }

    public int? OfficialPlace { get; set; }

    public int? OfficialBoardDepth { get; set; }

    public DateTimeOffset? OfficialAsOf { get; set; }

    public double? CompetitiveBaseline { get; set; }

    public double? PumbilityGain { get; set; }

    public double? HardmodeGain { get; set; }

    public int? HardmodeRank { get; set; }
}
