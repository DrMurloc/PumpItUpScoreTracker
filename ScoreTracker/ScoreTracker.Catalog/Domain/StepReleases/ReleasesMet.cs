using ScoreTracker.Catalog.Contracts;

namespace ScoreTracker.Catalog.Domain.StepReleases;

internal sealed class ReleasesMet(IReadOnlyList<MetRelease> met)
{
    private readonly DateTimeOffset? _lastLoaded = met.Where(release => release.LoadedAt != null).Max(release => (DateTimeOffset?)release.PublishedAt);

    public RefusedRelease? Refused => met.Where(release => !release.IsUnfinished).MaxBy(release => release.PublishedAt) is { LoadedAt: null, WhyNot: { } why } newest ? new RefusedRelease(newest.Number, why) : null;

    public StepChartRelease? NextOf(IEnumerable<StepChartRelease> published) =>
        published.Where(release => (_lastLoaded == null || release.PublishedAt > _lastLoaded) && met.All(other => other.PublishedAt != release.PublishedAt || other.WhyNot == null)).MaxBy(release => release.PublishedAt);

    public bool IsHereBy(StepChartRelease release, int? numberOfTheStepCharts) => release.Number == numberOfTheStepCharts && met.Where(other => other.Number == release.Number).MaxBy(other => other.PublishedAt) is not { IsUnfinished: true };
}

[ExcludeFromCodeCoverage]
internal sealed record MetRelease(DateTimeOffset PublishedAt, int Number, DateTimeOffset? LoadedAt, string? WhyNot)
{
    public bool IsUnfinished => LoadedAt == null && WhyNot == null;
}
