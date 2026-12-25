using ScoreTracker.Recaps.Contracts;

namespace ScoreTracker.Recaps.Domain;

internal interface IRecapRepository
{
    Task Save(string edition, DateTimeOffset workedOutAt, IReadOnlyCollection<Recap> recaps,
        CancellationToken cancellationToken);

    Task DeleteAllBut(string edition, DateTimeOffset workedOutAt, IReadOnlySet<Guid> players,
        CancellationToken cancellationToken);

    Task SaveShared(string edition, DateTimeOffset workedOutAt, RecapShared shared,
        CancellationToken cancellationToken);

    Task Delete(string edition, Guid userId, CancellationToken cancellationToken);

    Task<KeptRecap?> Get(string edition, Guid userId, CancellationToken cancellationToken);

    Task<IReadOnlyDictionary<Guid, RecapSummary>> GetSummaries(string edition, IReadOnlyCollection<Guid>? players,
        CancellationToken cancellationToken);
}
