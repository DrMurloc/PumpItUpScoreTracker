using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.WeeklyChallenge.Contracts;

[ExcludeFromCodeCoverage]
public sealed record MonthlyLeaderboardView(
    IReadOnlyList<MonthlyLeaderboardRow> Rows,
    int WeekInMonth,
    int CountedPerPlayer,
    DateTimeOffset? WindowStart,
    DateTimeOffset? WindowEnd);

[ExcludeFromCodeCoverage]
public sealed record MonthlyLeaderboardRow(
    int Place,
    User? Player,
    double Total,
    IReadOnlyList<MonthlyEntry> TopFour,
    IReadOnlyList<MonthlyEntry> AllCounted,
    double CompetitiveLevel = 0);

[ExcludeFromCodeCoverage]
public sealed record MonthlyEntry(Guid ChartId, PhoenixScore Score, PhoenixPlate? Plate, bool IsBroken,
    double Points);
