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

    public IReadOnlyList<WeekGroup> Groups { get; init; } = [];

    public IReadOnlyDictionary<Guid, WeekAcquaintance> Known { get; init; } = new Dictionary<Guid, WeekAcquaintance>();

    public IReadOnlyList<DayOfNews> Latest { get; init; } = [];

    public int SinceYesterday { get; init; }

    public LastWeeksBest? LastWeek { get; init; }

    public MonthView Month { get; init; } = MonthView.Empty;
}

[ExcludeFromCodeCoverage]
public sealed record WeekGroup(WeekCrowd Crowd, Name? Community, IReadOnlyList<WeekBoard> Boards, WeekBoard? Daily = null, Guid? OpensOn = null)
{
    public int SinceYesterday { get; init; }

    public IReadOnlyList<MonthBoard> Month { get; init; } = [];
}

public enum WeekCrowd
{
    Rivals,
    Community,
    Country,
    Known
}

[ExcludeFromCodeCoverage]
public sealed record WeekAcquaintance(bool IsRival, bool SharesACommunity, bool IsFromYourCountry);

[ExcludeFromCodeCoverage]
public sealed record TodaysStep(WeekBoard Board, bool IsLimbo, DateTimeOffset EndsAt, IReadOnlyList<PastStep> YourLast);

[ExcludeFromCodeCoverage]
public sealed record PastStep(Chart Chart, DailyStepHistoryRecord Placement);

[ExcludeFromCodeCoverage]
public sealed record WeekBoard(Chart Chart, IReadOnlyList<WeekRow> Rows, WeekStanding? Yours = null)
{
    public BestStanding? YourBest { get; init; }

    public IReadOnlyList<BestFromBefore> Before { get; init; } = [];

    public int PlayersBefore { get; init; }

    public BoardStory? Story { get; init; }

    public int SinceYesterday { get; init; }
}

[ExcludeFromCodeCoverage]
public sealed record WeekRow(int Place, Guid UserId, User? Player, PhoenixScore Score, PhoenixPlate? Plate, bool IsBroken,
    DateTimeOffset? ScoreSetAt, bool IsImported)
{
    public PhoenixScore? ScoreBefore { get; init; }
}

[ExcludeFromCodeCoverage]
public sealed record WeekStanding(int Place, NextPlace? Next = null, int? FirstBy = null);

[ExcludeFromCodeCoverage]
public sealed record NextPlace(int Place, int Points);

[ExcludeFromCodeCoverage]
public sealed record BestStanding(PhoenixScore Score, int Place, bool ChartSuitsYou);

[ExcludeFromCodeCoverage]
public sealed record BestFromBefore(User Player, PhoenixScore Score, DateTimeOffset SetAt);
