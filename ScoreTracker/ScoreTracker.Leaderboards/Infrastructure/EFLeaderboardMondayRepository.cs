using Microsoft.EntityFrameworkCore;
using ScoreTracker.Data.Persistence;
using ScoreTracker.Leaderboards.Contracts;
using ScoreTracker.Leaderboards.Domain;
using ScoreTracker.Leaderboards.Infrastructure.Entities;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Leaderboards.Infrastructure;

internal sealed class EFLeaderboardMondayRepository(IDbContextFactory<ChartAttemptDbContext> factory)
    : ILeaderboardMondayRepository
{
    public async Task<DateOnly?> GetMonday(MixEnum mix, CancellationToken cancellationToken)
    {
        var mixId = MixIds.For(mix);
        await using var database = await factory.CreateDbContextAsync(cancellationToken);
        return await database.Set<LeaderboardMondayEntity>().Where(f => f.MixId == mixId)
            .MaxAsync(f => (DateOnly?)f.Monday, cancellationToken);
    }

    public async Task<ILookup<Guid, MondayFigure>> GetFigures(MixEnum mix, CancellationToken cancellationToken)
    {
        var mixId = MixIds.For(mix);
        await using var database = await factory.CreateDbContextAsync(cancellationToken);
        return (await database.Set<LeaderboardMondayEntity>()
                .Where(f => f.MixId == mixId)
                .Select(f => new { f.UserId, f.Board, f.Value })
                .ToArrayAsync(cancellationToken))
            .ToLookup(f => f.UserId,
                f => new MondayFigure(f.UserId, Enum.Parse<LeaderboardKind>(f.Board), f.Value));
    }

    public async Task Replace(MixEnum mix, DateOnly monday, IReadOnlyList<MondayFigure> figures,
        CancellationToken cancellationToken)
    {
        var mixId = MixIds.For(mix);
        await using var database = await factory.CreateDbContextAsync(cancellationToken);
        await using var transaction = await database.Database.BeginTransactionAsync(cancellationToken);
        await database.Set<LeaderboardMondayEntity>().Where(f => f.MixId == mixId)
            .ExecuteDeleteAsync(cancellationToken);
        database.AddRange(figures.Select(f => new LeaderboardMondayEntity
        {
            MixId = mixId, Board = f.Board.ToString(), UserId = f.UserId, Value = f.Value, Monday = monday
        }));
        await database.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }
}
