using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;

namespace ScoreTracker.WeeklyChallenge.Contracts;

[ExcludeFromCodeCoverage]
public sealed record WeeklyBoardView(
    IReadOnlyList<WeeklyBoardChartSummary> Charts,
    bool IsLive,
    bool SuggestionsAvailable);

[ExcludeFromCodeCoverage]
public sealed record WeeklyBoardChartSummary(
    Guid ChartId,
    DateTimeOffset ExpirationDate,
    int EntryCount,
    IReadOnlyList<WeeklyBoardRow> TopPlaces,
    WeeklyBoardRow? MyRow,
    bool IsSuggested,
    IReadOnlyList<WeeklyBoardRow> InRangeTopPlaces,
    int InRangeEntryCount);

[ExcludeFromCodeCoverage]
public sealed record WeeklyBoardRow(int Place, User? Player, WeeklyTournamentEntry Entry,
    ChallengeEntrySource? Source = null, bool WasWithinRange = true, int? InRangePlace = null);
