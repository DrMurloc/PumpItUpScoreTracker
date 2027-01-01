namespace ScoreTracker.Catalog.Contracts;

[ExcludeFromCodeCoverage]
public sealed record StepChartRelease(int Number, DateTimeOffset PublishedAt, Uri? File, long Size)
{
    public string? Sha256 { get; init; }

    public Uri? Summary { get; init; }
}
