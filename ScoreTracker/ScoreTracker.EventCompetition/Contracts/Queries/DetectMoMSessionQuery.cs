using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Messaging;

namespace ScoreTracker.EventCompetition.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record DetectMoMSessionQuery(Guid UserId, MixEnum Mix, DateTimeOffset From, DateTimeOffset To)
    : IQuery<MoMOnRamp?>;
