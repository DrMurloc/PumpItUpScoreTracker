using ScoreTracker.Domain.Records;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Identity.Contracts;

[ExcludeFromCodeCoverage]
public sealed record PlayerSearchHit(
    Guid UserId,
    Name Name,
    Name? GameTag,
    Uri Avatar,
    Name? Country,
    PlayerVisibility Visibility);
