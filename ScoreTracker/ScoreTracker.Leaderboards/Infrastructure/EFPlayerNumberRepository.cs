using Microsoft.EntityFrameworkCore;
using ScoreTracker.Data.Persistence;
using ScoreTracker.Leaderboards.Domain;
using ScoreTracker.Leaderboards.Infrastructure.Entities;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Leaderboards.Infrastructure;

internal sealed class EFPlayerNumberRepository(IDbContextFactory<ChartAttemptDbContext> factory)
    : IPlayerNumberRepository
{
    public async Task Save(MixEnum mix, Guid userId, IReadOnlyList<PlayerNumber> numbers,
        CancellationToken cancellationToken)
    {
        var mixId = MixIds.For(mix);
        await using var database = await factory.CreateDbContextAsync(cancellationToken);
        var outdated = await database.Set<PlayerNumberEntity>()
            .Where(n => n.UserId == userId && n.MixId == mixId)
            .ToDictionaryAsync(n => n.Number, cancellationToken);

        foreach (var number in numbers)
        {
            var name = number.Kind.ToString();
            if (!outdated.Remove(name, out var row))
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
