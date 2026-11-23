using ScoreTracker.Domain.Models;

namespace ScoreTracker.WeeklyChallenge.Contracts;

[ExcludeFromCodeCoverage]
public sealed record DailyStepBoardView(
    DailyStepBoard Board,
    IReadOnlyList<DailyStepBoardRow> Rows,
    DailyStepBoardRow? MyRow);

[ExcludeFromCodeCoverage]
public sealed record DailyStepBoardRow(int Place, User? Player, DailyStepEntry Entry);
