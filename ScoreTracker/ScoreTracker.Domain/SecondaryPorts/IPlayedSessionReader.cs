using ScoreTracker.Domain.Records;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Domain.SecondaryPorts;

public interface IPlayedSessionReader
{
    Task<IReadOnlyList<PlayedSession>> GetSessionsSince(MixEnum mix, DateTimeOffset since,
        CancellationToken cancellationToken = default);
}
