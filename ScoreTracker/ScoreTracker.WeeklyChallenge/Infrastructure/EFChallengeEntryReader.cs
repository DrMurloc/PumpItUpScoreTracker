using Microsoft.EntityFrameworkCore;
using ScoreTracker.Data.Persistence;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Domain.Services;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.WeeklyChallenge.Infrastructure.Entities;

namespace ScoreTracker.WeeklyChallenge.Infrastructure;

internal sealed class EFChallengeEntryReader(IDbContextFactory<ChartAttemptDbContext> factory) : IChallengeEntryReader
{
    public async Task<IReadOnlyList<WeekEntry>> GetWeeklyEntries(MixEnum mix, IReadOnlyCollection<Guid> userIds,
        CancellationToken cancellationToken = default)
    {
        var mixId = MixIds.For(mix);
        await using var database = await factory.CreateDbContextAsync(cancellationToken);
        var boardCharts = database.Set<WeeklyTournamentChartEntity>().Where(c => c.MixId == mixId);
        var live = await database.Set<WeeklyUserEntry>().AsNoTracking()
            .Where(e => e.MixId == mixId && userIds.Contains(e.UserId))
            .Select(e => new
            {
                Entry = e,
                Ends = boardCharts.Where(c => c.ChartId == e.ChartId).Max(c => (DateTimeOffset?)c.ExpirationDate)
            })
            .ToArrayAsync(cancellationToken);
        var finished = await database.Set<UserWeeklyPlacingEntity>().AsNoTracking()
            .Where(e => e.MixId == mixId && userIds.Contains(e.UserId))
            .ToArrayAsync(cancellationToken);

        var finishedOn = finished.ToLookup(e => (e.UserId, e.ChartId), e => e.ObtainedDate);
        return finished
            .Select(e => new WeekEntry(e.UserId, PlayWeek.OfTheBoardThatEnds(e.ObtainedDate), false, e.ChartId,
                e.Score, PlateColumn.Read(e.Plate), e.IsBroken))
            .Concat(live
                .Where(e => e.Ends != null
                            && !finishedOn[(e.Entry.UserId, e.Entry.ChartId)].Any(date => date >= e.Ends))
                .Select(e => new WeekEntry(e.Entry.UserId, PlayWeek.OfTheBoardThatEnds(e.Ends!.Value), true,
                    e.Entry.ChartId, e.Entry.Score, PlateColumn.Read(e.Entry.Plate), e.Entry.IsBroken)))
            .ToArray();
    }

    public async Task<IReadOnlyList<DayEntry>> GetDailyEntries(MixEnum mix, IReadOnlyCollection<Guid> userIds,
        CancellationToken cancellationToken = default)
    {
        var mixId = MixIds.For(mix);
        await using var database = await factory.CreateDbContextAsync(cancellationToken);
        var live = await (from entry in database.Set<DailyStepEntryEntity>().AsNoTracking()
                join board in database.Set<DailyStepChartEntity>()
                    on new { entry.MixId, entry.ChartId } equals new { board.MixId, board.ChartId }
                where entry.MixId == mixId && userIds.Contains(entry.UserId)
                select new { Entry = entry, board.ForDate, board.IsLimbo })
            .ToArrayAsync(cancellationToken);
        var finished = await database.Set<UserDailyStepPlacingEntity>().AsNoTracking()
            .Where(e => e.MixId == mixId && userIds.Contains(e.UserId))
            .ToArrayAsync(cancellationToken);

        var finishedDays = finished.Select(e => (e.UserId, e.ForDate)).ToHashSet();
        return finished
            .Select(e => new DayEntry(e.UserId, PlayDay.Of(e.ForDate), false, e.IsLimbo, e.ChartId, e.Score,
                PlateColumn.Read(e.Plate), e.IsBroken))
            .Concat(live.Where(e => !finishedDays.Contains((e.Entry.UserId, e.ForDate)))
                .Select(e => new DayEntry(e.Entry.UserId, PlayDay.Of(e.ForDate), true, e.IsLimbo, e.Entry.ChartId,
                    e.Entry.Score, PlateColumn.Read(e.Entry.Plate), e.Entry.IsBroken)))
            .ToArray();
    }

    public async Task<IReadOnlyList<Guid>> GetPlayers(MixEnum mix, CancellationToken cancellationToken = default)
    {
        var mixId = MixIds.For(mix);
        await using var database = await factory.CreateDbContextAsync(cancellationToken);
        return await database.Set<UserWeeklyPlacingEntity>().Where(e => e.MixId == mixId).Select(e => e.UserId)
            .Union(database.Set<WeeklyUserEntry>().Where(e => e.MixId == mixId).Select(e => e.UserId))
            .Union(database.Set<UserDailyStepPlacingEntity>().Where(e => e.MixId == mixId).Select(e => e.UserId))
            .Union(database.Set<DailyStepEntryEntity>().Where(e => e.MixId == mixId).Select(e => e.UserId))
            .ToArrayAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<WeeklyBoardChart>> GetWeeklyCharts(MixEnum mix,
        CancellationToken cancellationToken = default)
    {
        var mixId = MixIds.For(mix);
        await using var database = await factory.CreateDbContextAsync(cancellationToken);
        var drawn = database.Set<PastTourneyChartsEntity>().Where(c => c.MixId == mixId)
            .Select(c => new { c.ChartId, At = c.PlayedOn, IsTheEnd = false });
        var entered = database.Set<UserWeeklyPlacingEntity>().Where(e => e.MixId == mixId)
            .Select(e => new { e.ChartId, At = e.ObtainedDate, IsTheEnd = true });
        var live = database.Set<WeeklyTournamentChartEntity>().Where(c => c.MixId == mixId)
            .Select(c => new { c.ChartId, At = c.ExpirationDate, IsTheEnd = true });
        return (await drawn.Union(entered).Union(live).ToArrayAsync(cancellationToken))
            .Select(c => new WeeklyBoardChart(c.IsTheEnd
                ? PlayWeek.OfTheBoardThatEnds(c.At)
                : PlayWeek.Of(PlayDay.Of(c.At)), c.ChartId))
            .Distinct()
            .ToArray();
    }

    public async Task<FirstBoards> GetFirstBoards(MixEnum mix, CancellationToken cancellationToken = default)
    {
        var mixId = MixIds.For(mix);
        await using var database = await factory.CreateDbContextAsync(cancellationToken);
        var first = await database.Mix.Where(m => m.Id == mixId)
            .Select(m => new
            {
                Week = database.Set<UserWeeklyPlacingEntity>().Where(e => e.MixId == m.Id)
                    .Min(e => (DateTimeOffset?)e.ObtainedDate),
                Day = database.Set<UserDailyStepPlacingEntity>().Where(e => e.MixId == m.Id)
                    .Min(e => (DateTimeOffset?)e.ForDate)
            })
            .SingleOrDefaultAsync(cancellationToken);
        return new FirstBoards(
            first?.Week is { } ended ? PlayWeek.OfTheBoardThatEnds(ended) : null,
            first?.Day is { } day ? PlayDay.Of(day) : null);
    }
}
