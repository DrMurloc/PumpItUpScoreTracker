using ScoreTracker.Domain.Models;

namespace ScoreTracker.PlayerProgress.Contracts;

[ExcludeFromCodeCoverage]
public sealed record TitleHoldersRecord(
    IReadOnlyList<TitleHolder> Holders,
    int HiddenCount,
    int ClimbedPastCount = 0);

[ExcludeFromCodeCoverage]
public sealed record TitleHolder(User User, double? TotalPumbility = null);
