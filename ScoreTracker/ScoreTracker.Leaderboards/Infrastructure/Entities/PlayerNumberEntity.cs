using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace ScoreTracker.Leaderboards.Infrastructure.Entities;

[PrimaryKey(nameof(MixId), nameof(Number), nameof(UserId))]
[Index(nameof(UserId), nameof(MixId))]
internal sealed class PlayerNumberEntity
{
    public Guid MixId { get; set; }

    [MaxLength(32)] public string Number { get; set; } = string.Empty;

    public Guid UserId { get; set; }

    public double Value { get; set; }

    public int? Count { get; set; }

    public Guid? ChartId { get; set; }
}
