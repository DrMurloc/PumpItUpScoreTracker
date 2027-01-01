using ScoreTracker.Operations.Contracts;

namespace ScoreTracker.Operations.Domain;

internal interface IRunRepository
{
    Task Start(DateTimeOffset at, string commit, CancellationToken cancellationToken);

    Task Save(RunRecord run, CancellationToken cancellationToken);

    Task AddToItsDay(RunRecord run, CancellationToken cancellationToken);

    Task DeleteBefore(DateTimeOffset moment, CancellationToken cancellationToken);

    Task<IReadOnlyList<LastRunRecord>> GetLast(CancellationToken cancellationToken);

    Task<IReadOnlyList<RunRecord>> GetRuns(string name, int count, CancellationToken cancellationToken);

    Task<IReadOnlyList<RunRecord>> GetCrashes(DateTimeOffset since, string? name, CancellationToken cancellationToken);

    Task<IReadOnlyList<PastRunRecord>> GetHistory(IReadOnlyCollection<string> names, int count, CancellationToken cancellationToken);

    Task<RunDaysRecord> GetDays(DateOnly since, string? name, CancellationToken cancellationToken);

    Task Hide(Guid run, DateTimeOffset at, CancellationToken cancellationToken);

    Task<IReadOnlyList<SiteStartRecord>> GetStarts(DateTimeOffset since, CancellationToken cancellationToken);
}
