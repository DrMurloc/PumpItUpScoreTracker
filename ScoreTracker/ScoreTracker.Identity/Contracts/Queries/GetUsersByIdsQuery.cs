using ScoreTracker.Domain.Models;

namespace ScoreTracker.Identity.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetUsersByIdsQuery(IReadOnlyCollection<Guid> UserIds) : IQuery<IReadOnlyList<User>>;
