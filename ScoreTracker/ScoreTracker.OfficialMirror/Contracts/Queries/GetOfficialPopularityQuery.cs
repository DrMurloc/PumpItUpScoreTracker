using ScoreTracker.OfficialMirror.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Messaging;

namespace ScoreTracker.OfficialMirror.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetOfficialPopularityQuery(MixEnum Mix, int TrendSnapshots = 8)
    : IQuery<IReadOnlyList<OfficialPopularityRecord>>;
