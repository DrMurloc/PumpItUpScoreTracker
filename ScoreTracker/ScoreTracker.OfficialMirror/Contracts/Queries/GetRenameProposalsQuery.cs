using ScoreTracker.OfficialMirror.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Messaging;

namespace ScoreTracker.OfficialMirror.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetRenameProposalsQuery(MixEnum Mix, bool UnresolvedOnly = false)
    : IQuery<IReadOnlyList<RenameProposalRecord>>;
