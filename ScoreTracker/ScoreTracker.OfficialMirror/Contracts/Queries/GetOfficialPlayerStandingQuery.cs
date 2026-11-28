using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Messaging;

namespace ScoreTracker.OfficialMirror.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetOfficialPlayerStandingQuery(MixEnum Mix, Guid UserId)
    : IQuery<OfficialPlayerStandingRecord?>;
