using ScoreTracker.Domain.Records;

namespace ScoreTracker.Leaderboards.Domain;

[ExcludeFromCodeCoverage]
internal sealed record ChallengeEntries(IReadOnlyList<WeekEntry> Weekly, IReadOnlyList<DayEntry> Daily);
