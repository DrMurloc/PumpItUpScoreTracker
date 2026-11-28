using MediatR;

namespace ScoreTracker.OfficialMirror.Contracts.Commands;

[ExcludeFromCodeCoverage]
public sealed record AcceptRenameProposalCommand(int ProposalId, bool Unattended = false) : IRequest;
