using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Domain.SecondaryPorts;

public interface IPeerStandingReader
{
    Task<IReadOnlyDictionary<Guid, PeerStanding>> GetStandings(Guid userId, MixEnum mix,
        IReadOnlyCollection<Guid> chartIds, PeerSourceSelection? selection = null,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyDictionary<ScoreOnChart, PeerStanding>> GetStandingsForScores(Guid userId, MixEnum mix,
        IReadOnlyCollection<ScoreOnChart> scores, PeerSourceSelection? selection = null,
        CancellationToken cancellationToken = default);
}

public readonly record struct ScoreOnChart(Guid ChartId, int Score);
