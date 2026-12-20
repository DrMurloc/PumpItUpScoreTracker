using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.EventCompetition.Contracts;

[ExcludeFromCodeCoverage]
public sealed record MoMSeasonSummary(Guid Id, string Name, DateTimeOffset StartsAt, DateTimeOffset EndsAt, bool IsLive);

[ExcludeFromCodeCoverage]
public sealed record MoMBoardRow(int Place, Guid SessionId, Guid UserId, User? Player, int SessionNumber,
    int TotalScore, int ChartsPlayed, double AverageBalancedLevel, TimeSpan Downtime, DateTimeOffset PublishedAt,
    Uri? VideoUrl);

[ExcludeFromCodeCoverage]
public sealed record MoMStanding(int Place, int Of, Guid SessionId, int TotalScore, int ChartsPlayed,
    TimeSpan Downtime, int SessionCount);

[ExcludeFromCodeCoverage]
public sealed record MoMBoardView(Guid BoardId, ChartType ChartType, MixEnum Mix, TimeSpan Window,
    IReadOnlyList<MoMBoardRow> Rows, MoMStanding? Viewer);

[ExcludeFromCodeCoverage]
public sealed record MoMSeasonPage(MoMSeasonSummary Season, IReadOnlyList<MoMBoardView> Boards,
    MoMSeasonSummary? Previous, MoMSeasonSummary? Next, bool ViewerHasPublished = false);

[ExcludeFromCodeCoverage]
public sealed record MoMLeverPlaces(int Charts, int Difficulty, int Grade, int Downtime, int Of);

[ExcludeFromCodeCoverage]
public sealed record MoMBoardSessionSummary(Guid SessionId, Guid UserId, User? Player, int Place, int SessionNumber,
    MoMLevers Levers);

[ExcludeFromCodeCoverage]
public sealed record MoMPastSession(Guid SessionId, MoMSeasonSummary Season, int TotalScore, DateTimeOffset PublishedAt);

[ExcludeFromCodeCoverage]
public sealed record MoMSessionView(
    Guid SessionId,
    MoMSeasonSummary Season,
    Guid BoardId,
    ChartType ChartType,
    MixEnum Mix,
    TimeSpan Window,
    Guid UserId,
    User? Player,
    DateTimeOffset? PublishedAt,
    Uri? VideoUrl,
    int TotalScore,
    int Place,
    int Of,
    MoMLevers Levers,
    MoMLeverPlaces Places,
    IReadOnlyList<MoMTimedChart> Charts,
    IReadOnlyList<MoMBoardSessionSummary> BoardSessions,
    IReadOnlyList<MoMPastSession> OwnersPastSessions)
{
    public bool IsDraft => PublishedAt == null;
}

[ExcludeFromCodeCoverage]
public sealed record MoMComparison(
    Guid SessionId,
    Guid OtherSessionId,
    MoMLevers Mine,
    MoMLevers Theirs,
    User? Other,
    MoMSeasonSummary OtherSeason,
    bool SameBoard,
    IReadOnlyList<MoMSharedChart> Shared,
    MoMRepricingSplit? Repricing,
    bool OlderIsMine);

[ExcludeFromCodeCoverage]
public sealed record MoMSeasonBoardListing(Guid BoardId, ChartType ChartType, int SessionCount, User? Winner,
    int? WinningScore, int? ViewerPlace, int? ViewerScore);

[ExcludeFromCodeCoverage]
public sealed record MoMSeasonListing(MoMSeasonSummary Season, IReadOnlyList<MoMSeasonBoardListing> Boards);

[ExcludeFromCodeCoverage]
public sealed record MoMBoardLocator(Guid SeasonId, ChartType ChartType, MixEnum Mix, bool IsLive);
