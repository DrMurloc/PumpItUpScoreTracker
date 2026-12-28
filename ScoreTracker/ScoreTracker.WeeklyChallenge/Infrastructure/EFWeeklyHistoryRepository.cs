using Microsoft.EntityFrameworkCore;
using ScoreTracker.Data.Persistence;
using ScoreTracker.Domain.Services;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.WeeklyChallenge.Contracts;
using ScoreTracker.WeeklyChallenge.Domain;
using ScoreTracker.WeeklyChallenge.Infrastructure.Entities;

namespace ScoreTracker.WeeklyChallenge.Infrastructure;

internal sealed class EFWeeklyHistoryRepository(IDbContextFactory<ChartAttemptDbContext> factory)
    : IWeeklyHistoryRepository
{
    public async Task<IReadOnlyList<PlayerBoards.WeeklyChart>> GetFinishedWeeks(MixEnum mix, Guid userId,
        CancellationToken cancellationToken)
    {
        var mixId = MixIds.For(mix);
        await using var database = await factory.CreateDbContextAsync(cancellationToken);
        var entries = database.Set<UserWeeklyPlacingEntity>().Where(e => e.MixId == mixId);
        var finished = await (from mine in entries.Where(e => e.UserId == userId)
                join entry in entries on new { mine.ObtainedDate, mine.ChartId }
                    equals new { entry.ObtainedDate, entry.ChartId }
                group entry.Score > mine.Score ? 1 : 0 by new { mine.ObtainedDate, mine.ChartId, mine.Score }
                into board
                select new { board.Key, Ahead = board.Sum(), Players = board.Count() })
            .ToArrayAsync(cancellationToken);
        return finished.Select(board => new PlayerBoards.WeeklyChart(
                PlayWeek.OfTheBoardThatEnds(board.Key.ObtainedDate), board.Key.ChartId, board.Key.Score,
                board.Ahead + 1, board.Players, false))
            .ToArray();
    }

    public async Task<IReadOnlyList<PlayerBoards.DailyStep>> GetFinishedDays(MixEnum mix, Guid userId,
        CancellationToken cancellationToken)
    {
        var mixId = MixIds.For(mix);
        await using var database = await factory.CreateDbContextAsync(cancellationToken);
        var entries = database.Set<UserDailyStepPlacingEntity>().Where(e => e.MixId == mixId);
        var finished = await (from mine in entries.Where(e => e.UserId == userId)
                join entry in entries on mine.ForDate equals entry.ForDate
                group (mine.IsLimbo ? entry.Score < mine.Score : entry.Score > mine.Score) ? 1 : 0
                    by new { mine.ForDate, mine.ChartId, mine.IsLimbo, mine.Score }
                into board
                select new { board.Key, Ahead = board.Sum(), Players = board.Count() })
            .ToArrayAsync(cancellationToken);
        return finished.Select(board => new PlayerBoards.DailyStep(PlayDay.Of(board.Key.ForDate), board.Key.ChartId,
                board.Key.Score, board.Ahead + 1, board.Players, false, board.Key.IsLimbo))
            .ToArray();
    }
}
