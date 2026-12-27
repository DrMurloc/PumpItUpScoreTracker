using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Rivals.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetPeerStandingsQuery(MixEnum Mix, IReadOnlyCollection<Guid> ChartIds,
    Guid? SubjectUserId = null) : IQuery<IReadOnlyDictionary<Guid, PeerStanding>>;

[ExcludeFromCodeCoverage]
public sealed record GetPeerStandingsForScoresQuery(MixEnum Mix, IReadOnlyCollection<ScoreOnChart> Scores,
    Guid? SubjectUserId = null) : IQuery<IReadOnlyDictionary<ScoreOnChart, PeerStanding>>;

[ExcludeFromCodeCoverage]
public sealed record GetMyPeerRosterQuery(MixEnum Mix, ChartType? Dimension, int Take) : IQuery<PeerList>;

[ExcludeFromCodeCoverage]
public sealed record GetPeerSourceCatalogQuery(MixEnum Mix) : IQuery<PeerSourceCatalog>;

[ExcludeFromCodeCoverage]
public sealed record GetMyPeersInCountsQuery(MixEnum Mix, IReadOnlyList<ScoreOnChart> Scores,
    PeerSourceSelection Ticked) : IQuery<PeersInCounts>;
