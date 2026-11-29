using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace ScoreTracker.Translations.Infrastructure.Entities;

[Index(nameof(SourceKey), IsUnique = true)]
[Index(nameof(State), nameof(CreatedAt))]
[Index(nameof(BatchId))]
internal sealed class TranslationRequestEntity
{
    [Key] public Guid Id { get; set; }

    [Required] [MaxLength(200)] public string SourceKey { get; set; } = string.Empty;

    [Required] [MaxLength(1000)] public string Text { get; set; } = string.Empty;

    [Required] [MaxLength(20)] public string State { get; set; } = string.Empty;

    [MaxLength(20)] public string? SourceLanguage { get; set; }

    public string? PivotJson { get; set; }

    public Guid? BatchId { get; set; }

    public DateTimeOffset? LastSubmittedAt { get; set; }

    [MaxLength(400)] public string? FailureReason { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }
}
