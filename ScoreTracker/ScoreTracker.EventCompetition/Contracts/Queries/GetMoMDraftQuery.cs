using ScoreTracker.SharedKernel.Messaging;

namespace ScoreTracker.EventCompetition.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetMoMDraftQuery(Guid SessionId) : IQuery<MoMDraftView?>;
