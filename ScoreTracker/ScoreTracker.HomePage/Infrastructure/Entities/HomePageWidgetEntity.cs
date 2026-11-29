using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace ScoreTracker.HomePage.Infrastructure.Entities;

[Index(nameof(PageId))]
internal sealed class HomePageWidgetEntity
{
    public Guid Id { get; set; }

    public Guid PageId { get; set; }

    [MaxLength(64)] public string WidgetType { get; set; } = string.Empty;

    [MaxLength(64)] public string? Title { get; set; }

    public byte Ordinal { get; set; }

    [MaxLength(8)] public string SizePreset { get; set; } = string.Empty;

    [MaxLength(2000)] public string ConfigJson { get; set; } = string.Empty;

    public int ConfigVersion { get; set; }
}
