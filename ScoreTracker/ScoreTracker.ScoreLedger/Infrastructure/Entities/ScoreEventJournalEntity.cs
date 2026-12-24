using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace ScoreTracker.ScoreLedger.Infrastructure.Entities;

[Index(nameof(UserId), nameof(ChartId), nameof(OccurredAt))]
[Index(nameof(UserId), nameof(MixId), nameof(OccurredAt))]
[Index(nameof(UserId), nameof(MixId), nameof(ChartId), nameof(OccurredAt), IsUnique = true)]
internal sealed class ScoreEventJournalEntity : IJudgedRow
{
    [Key] public Guid Id { get; set; }

    [Required] public Guid EventId { get; set; }

    [Required] public DateTimeOffset OccurredAt { get; set; }

    [Required]
    [MaxLength(32)]
    public string Source { get; set; } = string.Empty;

    [Required] public Guid MixId { get; set; }

    [Required] public Guid UserId { get; set; }

    [Required] public Guid ChartId { get; set; }

    public int? Score { get; set; }

    public string? Plate { get; set; }

    public string? LetterGrade { get; set; }

    [Required] public bool IsBroken { get; set; }

    [Required]
    public bool IsStageBroken { get; set; }

    [Required]
    public bool IsNonLifebarBreak { get; set; }

    [Required]
    public bool IsWalkOff { get; set; }

    [MaxLength(16)]
    public string? PassPlate { get; set; }

    [MaxLength(8)]
    public string? PassGrade { get; set; }

    [Required]
    public bool IsBest { get; set; } = true;

    public Guid? SessionId { get; set; }

    public int? Perfects { get; set; }

    public int? Greats { get; set; }
    public int? Goods { get; set; }
    public int? Bads { get; set; }
    public int? Misses { get; set; }

    public int? MaxCombo { get; set; }
}
