using ScoreTracker.Recaps.Contracts;

namespace ScoreTracker.Recaps.Domain;

internal interface IRecapRepository
{
    Task<IReadOnlyDictionary<Guid, KnownPlayer>> GetPlayers(string edition, CancellationToken cancellationToken);

    Task Save(string edition, DateTimeOffset workedOutAt, IReadOnlyCollection<WorkedOut> players,
        CancellationToken cancellationToken);

    Task SaveShared(string edition, DateTimeOffset workedOutAt, RecapShared shared,
        CancellationToken cancellationToken);

    Task<RecapShared?> GetShared(string edition, CancellationToken cancellationToken);

    Task MarkAsBehind(Guid userId, CancellationToken cancellationToken);

    Task Delete(string edition, Guid userId, CancellationToken cancellationToken);

    Task DeleteParts(string edition, CancellationToken cancellationToken);

    Task<KeptRecap?> Get(string edition, Guid userId, CancellationToken cancellationToken);

    Task<IReadOnlyDictionary<Guid, RecapSummary>> GetSummaries(string edition, IReadOnlyCollection<Guid>? players,
        CancellationToken cancellationToken);
}
