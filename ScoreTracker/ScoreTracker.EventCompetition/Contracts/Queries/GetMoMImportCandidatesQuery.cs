using ScoreTracker.SharedKernel.Messaging;

namespace ScoreTracker.EventCompetition.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetMoMImportCandidatesQuery(Guid SessionId, int? StartIndex = null, int? EndIndex = null)
    : IQuery<MoMImportCandidates?>;
