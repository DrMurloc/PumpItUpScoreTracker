using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace ScoreTracker.Leaderboards.Infrastructure.Entities;

[PrimaryKey(nameof(MixId), nameof(Board), nameof(UserId))]
[Index(nameof(UserId))]
internal sealed class LeaderboardMondayEntity
{
    public Guid MixId { get; set; }

    [MaxLength(32)] public string Board { get; set; } = string.Empty;

    public Guid UserId { get; set; }

    public double Value { get; set; }

    public DateOnly Monday { get; set; }
}
