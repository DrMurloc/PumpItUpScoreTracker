using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace ScoreTracker.Catalog.Infrastructure.Entities;

[PrimaryKey(nameof(Day), nameof(Ended), nameof(IsQuestion), nameof(IsPhone))]
internal sealed class SearchTallyEntity
{
    public DateOnly Day { get; set; }

    [MaxLength(16)] public string Ended { get; set; } = string.Empty;

    public bool IsQuestion { get; set; }

    public bool IsPhone { get; set; }

    public int Count { get; set; }
}
