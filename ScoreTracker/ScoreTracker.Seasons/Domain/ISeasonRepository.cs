using ScoreTracker.Domain.Records;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Seasons.Domain;

internal interface ISeasonRepository
{
    Task<IReadOnlyList<SeasonRecord>> GetAll(CancellationToken cancellationToken);

    Task Add(SeasonRecord season, CancellationToken cancellationToken);

    Task Seal(SeasonId season, DateTimeOffset sealedAt, CancellationToken cancellationToken);
}
