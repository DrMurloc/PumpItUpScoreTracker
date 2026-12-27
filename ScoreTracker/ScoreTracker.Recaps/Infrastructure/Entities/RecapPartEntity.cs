using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace ScoreTracker.Recaps.Infrastructure.Entities;

[PrimaryKey(nameof(Edition), nameof(UserId))]
[Index(nameof(UserId))]
internal sealed class RecapPartEntity
{
    [MaxLength(32)] public string Edition { get; set; } = string.Empty;

    public Guid UserId { get; set; }

    public byte[]? Part { get; set; }

    public int MadeBy { get; set; }

    public DateTimeOffset WorkedOutAt { get; set; }

    public bool IsCompared { get; set; }
}
