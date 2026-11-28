using MediatR;

namespace ScoreTracker.Identity.Contracts.Commands;

[ExcludeFromCodeCoverage]
public sealed record UndoAccountMergeCommand(Guid MergeRequestId) : IRequest
{
}
