using MediatR;

namespace ScoreTracker.Identity.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetActiveAccountMergesQuery : IQuery<IEnumerable<AccountMergeRecord>>
{
}
