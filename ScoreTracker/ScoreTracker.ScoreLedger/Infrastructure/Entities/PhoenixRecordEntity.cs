using System.ComponentModel.DataAnnotations;

namespace ScoreTracker.ScoreLedger.Infrastructure.Entities;

internal sealed class PhoenixRecordEntity : IJudgedRow
{
    [Key] public Guid Id { get; set; }
    [Required] public Guid UserId { get; set; }

    [Required] public Guid ChartId { get; set; }

    [Required] public Guid MixId { get; set; }

    public short SeasonId { get; set; }

    [Required] public DateTimeOffset RecordedDate { get; set; }
    public int? Score { get; set; }
    public string? LetterGrade { get; set; } = string.Empty;
    public string? Plate { get; set; } = string.Empty;
    [Required] public bool IsBroken { get; set; }

    [MaxLength(32)]
    public string? Source { get; set; }

    public int? Perfects { get; set; }

    public int? Greats { get; set; }
    public int? Goods { get; set; }
    public int? Bads { get; set; }
    public int? Misses { get; set; }

    public int? MaxCombo { get; set; }
}