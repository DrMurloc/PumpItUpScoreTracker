using ScoreTracker.Domain.Records;

namespace ScoreTracker.Domain.SecondaryPorts;

public interface ISeasonReader
{
    Task<IReadOnlyList<SeasonRecord>> GetSeasons(CancellationToken cancellationToken);

    Task<SeasonRecord?> GetSeasonAt(DateTimeOffset at, CancellationToken cancellationToken);
}
