using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace ScoreTracker.Recaps.Infrastructure.Entities;

[PrimaryKey(nameof(Edition), nameof(UserId))]
[Index(nameof(UserId))]
internal sealed class RecapEntity
{
    [MaxLength(32)] public string Edition { get; set; } = string.Empty;

    public Guid UserId { get; set; }

    [MaxLength(4000)] public string Summary { get; set; } = string.Empty;

    public string Deck { get; set; } = string.Empty;

    public DateTimeOffset WorkedOutAt { get; set; }
}
