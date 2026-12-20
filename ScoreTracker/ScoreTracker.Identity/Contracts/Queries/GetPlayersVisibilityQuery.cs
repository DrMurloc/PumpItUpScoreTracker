using ScoreTracker.Domain.Records;

namespace ScoreTracker.Identity.Contracts.Queries;

[ExcludeFromCodeCoverage]
public sealed record GetPlayersVisibilityQuery(IReadOnlyCollection<Guid> UserIds)
    : IQuery<IReadOnlyDictionary<Guid, PlayerVisibility>>;
