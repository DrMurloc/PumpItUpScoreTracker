using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Domain.Models;

namespace ScoreTracker.EventCompetition.Domain;

internal sealed record MoMSeason(Guid Id, int? Year, byte? Quarter, string Name,
    DateTimeOffset StartsAt, DateTimeOffset EndsAt, DateTimeOffset CreatedAt);

internal sealed record MoMBoardSeed(Guid Id, MixEnum Mix, ChartType ChartType,
    TournamentConfiguration Configuration, IReadOnlyDictionary<Guid, double> SnapshotDeltas);

internal sealed record MoMBoardKey(MixEnum Mix, ChartType ChartType);

internal interface IMoMRepository
{
    Task<MoMSeason?> GetSeason(int year, int quarter, CancellationToken cancellationToken);

    Task CreateSeason(MoMSeason season, IReadOnlyList<MoMBoardSeed> boards,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<MoMBoardKey>> GetBoardKeys(Guid seasonId, CancellationToken cancellationToken);

    Task AddBoards(Guid seasonId, IReadOnlyList<MoMBoardSeed> boards, CancellationToken cancellationToken);

    Task PruneEndedEmptySeasons(DateTimeOffset now, CancellationToken cancellationToken);

    Task<Guid?> GetDraftId(Guid boardId, Guid userId, CancellationToken cancellationToken);

    Task SaveSession(Guid sessionId, TournamentSession session, CancellationToken cancellationToken);

    Task PublishSession(Guid sessionId, DateTimeOffset publishedAt, CancellationToken cancellationToken);

    Task DeleteSession(Guid sessionId, CancellationToken cancellationToken);
}
