using System.ComponentModel.DataAnnotations;

namespace ScoreTracker.Catalog.Infrastructure.Entities;

internal sealed class StepChartReleaseEntity
{
    public DateTimeOffset PublishedAt { get; set; }

    public int Number { get; set; }

    public DateTimeOffset? BegunAt { get; set; }

    public DateTimeOffset? LoadedAt { get; set; }

    [MaxLength(1000)] public string? WhyNot { get; set; }

    public string? Charts { get; set; }
}
