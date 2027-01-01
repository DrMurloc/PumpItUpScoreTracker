using ScoreTracker.Catalog.Contracts;

namespace ScoreTracker.Catalog.Domain.StepReleases;

internal interface IGitHubClient
{
    bool HasToken { get; }

    Task<PublicCollection> GetCollection(CancellationToken cancellationToken);

    Task<IReadOnlySet<string>> GetRepositoryFiles(CancellationToken cancellationToken);

    Task<IReadOnlyList<StepChartRelease>> GetReleases(CancellationToken cancellationToken);

    Task<ReleaseInNumbers?> GetNumbers(StepChartRelease release, CancellationToken cancellationToken);

    Task<Stream> Download(StepChartRelease release, CancellationToken cancellationToken);

    Task<GitHubRun?> GetOpenRun(CancellationToken cancellationToken);

    Task<GitHubRun> StartRun(CancellationToken cancellationToken);

    Task<GitHubRun> GetRun(long id, CancellationToken cancellationToken);
}

[ExcludeFromCodeCoverage]
internal sealed record PublicCollection(DateOnly Day, IReadOnlyList<string> Files);

[ExcludeFromCodeCoverage]
internal sealed record GitHubRun(long Id, Uri Page)
{
    public DateTimeOffset CreatedAt { get; init; }

    public bool IsOver { get; init; }

    public string? Conclusion { get; init; }

    public IReadOnlyList<GitHubStep> Steps { get; init; } = [];

    public bool Worked => Conclusion == GitHubStep.Success;
}

[ExcludeFromCodeCoverage]
internal sealed record GitHubStep(string Name, string? Conclusion)
{
    public const string Success = "success";
    private const string Skipped = "skipped";

    public bool IsDone => Conclusion == Success;

    public bool IsBroken => Conclusion is not (null or Success or Skipped);
}
