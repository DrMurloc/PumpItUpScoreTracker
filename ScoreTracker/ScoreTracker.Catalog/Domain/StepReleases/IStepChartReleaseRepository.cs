namespace ScoreTracker.Catalog.Domain.StepReleases;

internal interface IStepChartReleaseRepository
{
    Task<IReadOnlyList<MetRelease>> GetAll(CancellationToken cancellationToken);

    Task<IReadOnlyList<string>?> GetChartsOfTheLastLoaded(CancellationToken cancellationToken);

    Task<bool> TryBegin(DateTimeOffset publishedAt, int number, DateTimeOffset now, CancellationToken cancellationToken);

    Task Finish(DateTimeOffset publishedAt, int number, DateTimeOffset loadedAt, IReadOnlyCollection<string>? charts, CancellationToken cancellationToken);

    Task Refuse(DateTimeOffset publishedAt, string why, CancellationToken cancellationToken);

    Task LetGo(DateTimeOffset publishedAt, CancellationToken cancellationToken);
}
