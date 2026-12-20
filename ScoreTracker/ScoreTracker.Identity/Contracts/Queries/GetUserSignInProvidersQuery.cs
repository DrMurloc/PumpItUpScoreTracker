using MediatR;

namespace ScoreTracker.Identity.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetUserSignInProvidersQuery(Guid UserId) : IQuery<IEnumerable<string>>
{
}
