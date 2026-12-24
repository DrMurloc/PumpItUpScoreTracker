using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ScoreTracker.ScoreLedger.Infrastructure.Entities;

internal sealed class LedgerCountEntity
{
    public const int OnlyId = 1;

    [Key] [DatabaseGenerated(DatabaseGeneratedOption.None)] public int Id { get; set; } = OnlyId;
    public long PhoenixRecords { get; set; }
    public long LegacyAttempts { get; set; }
    public string Days { get; set; } = string.Empty;
    public DateTimeOffset CountedAt { get; set; }
}
