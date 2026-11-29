using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.EventCompetition.Domain;

internal sealed record MoMBoardInfo(Guid Id, Guid SeasonId, MixEnum Mix, ChartType ChartType,
    TournamentConfiguration Configuration);

internal sealed record MoMStoredSession(Guid Id, Guid BoardId, Guid UserId, DateTimeOffset? PublishedAt,
    int TotalScore, int ChartsPlayed, TimeSpan Downtime, double AverageDifficulty, double AverageGrade,
    int LowestLevel, int HighestLevel, Uri? VideoUrl, DateTimeOffset CreatedAt);

internal sealed record MoMStoredSessionChart(Guid SessionId, int Ordinal, Guid ChartId, PhoenixScore Score,
    PhoenixPlate Plate, bool IsBroken, int SessionScore, int BonusPoints, DateTimeOffset? PlayedAt);

internal interface IMoMReadRepository
{
    Task<IReadOnlyList<MoMSeason>> GetSeasons(CancellationToken cancellationToken);
    Task<IReadOnlyList<MoMBoardInfo>> GetBoards(IEnumerable<Guid> seasonIds, CancellationToken cancellationToken);
    Task<MoMBoardInfo?> GetBoard(Guid boardId, CancellationToken cancellationToken);
    Task<IReadOnlyList<MoMStoredSession>> GetPublishedSessions(IEnumerable<Guid> boardIds,
        CancellationToken cancellationToken);
    Task<MoMStoredSession?> GetSession(Guid sessionId, CancellationToken cancellationToken);
    Task<IReadOnlyList<MoMStoredSessionChart>> GetSessionCharts(IEnumerable<Guid> sessionIds,
        CancellationToken cancellationToken);
}
