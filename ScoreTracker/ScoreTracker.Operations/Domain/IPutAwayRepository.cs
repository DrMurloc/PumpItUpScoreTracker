using ScoreTracker.Operations.Contracts;

namespace ScoreTracker.Operations.Domain;

internal interface IPutAwayRepository
{
    Task PutAway(PutAwayRecord issue, CancellationToken cancellationToken);

    Task ShowAgain(IReadOnlyCollection<string> keys, CancellationToken cancellationToken);

    Task<StartsAndPutAwayRecord> GetWithStarts(DateTimeOffset since, CancellationToken cancellationToken);
}
