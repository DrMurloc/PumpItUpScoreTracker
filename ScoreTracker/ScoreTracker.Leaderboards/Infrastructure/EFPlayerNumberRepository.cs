using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using ScoreTracker.Data.Persistence;
using ScoreTracker.Leaderboards.Domain;
using ScoreTracker.Leaderboards.Infrastructure.Entities;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Leaderboards.Infrastructure;

internal sealed class EFPlayerNumberRepository(IDbContextFactory<ChartAttemptDbContext> factory)
    : IPlayerNumberRepository
{
    private static readonly string[] CountedForEveryoneAtOnce = Enum.GetValues<PlayerNumberKind>()
        .Where(k => k.IsCountedForEveryoneAtOnce()).Select(k => k.ToString()).ToArray();

    public Task Save(MixEnum mix, Guid userId, IReadOnlyList<PlayerNumber> numbers,
        CancellationToken cancellationToken)
    {
        return Replace(mix, n => n.UserId == userId && !CountedForEveryoneAtOnce.Contains(n.Number),
            numbers.Select(n => (userId, n)), cancellationToken);
    }

    public Task SaveForEveryone(MixEnum mix, IReadOnlyList<(Guid UserId, PlayerNumber Number)> numbers,
        CancellationToken cancellationToken)
    {
        return Replace(mix, n => CountedForEveryoneAtOnce.Contains(n.Number), numbers, cancellationToken);
    }

    private async Task Replace(MixEnum mix, Expression<Func<PlayerNumberEntity, bool>> outdatedRows,
        IEnumerable<(Guid UserId, PlayerNumber Number)> numbers, CancellationToken cancellationToken)
    {
        var mixId = MixIds.For(mix);
        await using var database = await factory.CreateDbContextAsync(cancellationToken);
        var outdated = await database.Set<PlayerNumberEntity>()
            .Where(n => n.MixId == mixId).Where(outdatedRows)
            .ToDictionaryAsync(n => (n.UserId, n.Number), cancellationToken);

        foreach (var (userId, number) in numbers)
        {
            var name = number.Kind.ToString();
            if (!outdated.Remove((userId, name), out var row))
            {
                row = new PlayerNumberEntity { MixId = mixId, Number = name, UserId = userId };
                database.Add(row);
            }

            row.Value = number.Value;
            row.Count = number.Count;
            row.ChartId = number.ChartId;
        }

        database.RemoveRange(outdated.Values);
        await database.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Guid>> GetPlayers(MixEnum mix, CancellationToken cancellationToken)
    {
        var mixId = MixIds.For(mix);
        await using var database = await factory.CreateDbContextAsync(cancellationToken);
        return await database.Set<PlayerNumberEntity>()
            .Where(n => n.MixId == mixId)
            .Select(n => n.UserId)
            .Distinct()
            .ToArrayAsync(cancellationToken);
    }

    public async Task<ILookup<Guid, PlayerNumber>> GetNumbers(MixEnum mix,
        IReadOnlyCollection<PlayerNumberKind> kinds, CancellationToken cancellationToken)
    {
        if (kinds.Count == 0) return Array.Empty<PlayerNumber>().ToLookup(_ => Guid.Empty);

        var mixId = MixIds.For(mix);
        var names = kinds.Select(k => k.ToString()).ToArray();
        await using var database = await factory.CreateDbContextAsync(cancellationToken);
        return (await database.Set<PlayerNumberEntity>().AsNoTracking()
                .Where(n => n.MixId == mixId && names.Contains(n.Number))
                .ToArrayAsync(cancellationToken))
            .ToLookup(n => n.UserId,
                n => new PlayerNumber(Enum.Parse<PlayerNumberKind>(n.Number), n.Value, n.Count, n.ChartId));
    }
}
