using MediatR;

namespace ScoreTracker.Identity.Contracts.Commands;

[ExcludeFromCodeCoverage]
public sealed record ExecuteAccountMergeCommand(Guid SurvivorUserId, Guid RetiredUserId)
    : IRequest<AccountMergeRecord>
{
}
