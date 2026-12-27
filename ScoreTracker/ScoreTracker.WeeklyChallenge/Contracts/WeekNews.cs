using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.WeeklyChallenge.Contracts;

public enum BoardStoryKind
{
    PassedYou,
    IsBehindYou,
    SharesFirstPlace,
    LeadsBy,
    IsTheOnlyOne,
    CameIn
}

[ExcludeFromCodeCoverage]
public sealed record BoardStory(BoardStoryKind Kind, Guid UserId, User? Player, int Number = 0)
{
    public User? With { get; init; }

    public DateTimeOffset? At { get; init; }
}

public enum NewsKind
{
    PassedYou,
    FirstOnIt,
    TookFirstPlace
}

[ExcludeFromCodeCoverage]
public sealed record NewsOnABoard(Chart Chart, WeekRow Row, int Of, NewsKind? Kind = null);

[ExcludeFromCodeCoverage]
public sealed record PlayerNews(Guid UserId, User? Player, DateTimeOffset At, IReadOnlyList<NewsOnABoard> Boards);

[ExcludeFromCodeCoverage]
public sealed record DayOfNews(DateOnly Day, bool IsSinceYesterday, IReadOnlyList<PlayerNews> News, int FromStrangers = 0);

[ExcludeFromCodeCoverage]
public sealed record LastWeeksBest(DateTimeOffset FinishedOn, Chart Chart, int Place, int Of);
