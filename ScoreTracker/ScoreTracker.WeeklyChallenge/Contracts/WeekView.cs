using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.WeeklyChallenge.Contracts;

[ExcludeFromCodeCoverage]
public sealed record WeekView(IReadOnlyList<WeekBoard> Boards, DateTimeOffset? EndsAt = null, Guid? OpensOn = null)
{
    public IReadOnlyList<DateTimeOffset> FinishedWeeks { get; init; } = [];

    public DateTimeOffset? FinishedOn { get; init; }

    public TodaysStep? Daily { get; init; }
}

[ExcludeFromCodeCoverage]
public sealed record TodaysStep(WeekBoard Board, bool IsLimbo, DateTimeOffset EndsAt, IReadOnlyList<PastStep> YourLast);

[ExcludeFromCodeCoverage]
public sealed record PastStep(Chart Chart, DailyStepHistoryRecord Placement);

[ExcludeFromCodeCoverage]
public sealed record WeekBoard(Chart Chart, IReadOnlyList<WeekRow> Rows, WeekStanding? Yours = null);

[ExcludeFromCodeCoverage]
public sealed record WeekRow(int Place, Guid UserId, User? Player, PhoenixScore Score, PhoenixPlate? Plate, bool IsBroken,
    DateTimeOffset? ScoreSetAt, bool IsImported);

[ExcludeFromCodeCoverage]
public sealed record WeekStanding(int Place, NextPlace? Next = null, int? FirstBy = null);

[ExcludeFromCodeCoverage]
public sealed record NextPlace(int Place, int Points);
