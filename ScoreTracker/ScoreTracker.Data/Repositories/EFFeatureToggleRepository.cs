using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using ScoreTracker.Data.Persistence;
using ScoreTracker.Data.Persistence.Entities;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;

namespace ScoreTracker.Data.Repositories;

public sealed class EFFeatureToggleRepository(IDbContextFactory<ChartAttemptDbContext> factory, IMemoryCache cache)
    : IFeatureToggleRepository, IFeatureToggleReader
{
    private const string FlippedKey = $"{nameof(EFFeatureToggleRepository)}__Flipped";

    public bool IsOnFor(FeatureToggle toggle, User? person)
    {
        return Read(toggle).State.IsOnFor(person);
    }

    public Task<IReadOnlyList<FeatureToggleRecord>> GetAll(CancellationToken cancellationToken)
    {
        return Task.FromResult<IReadOnlyList<FeatureToggleRecord>>(Enum.GetValues<FeatureToggle>()
            .Select(Read).ToArray());
    }

    public async Task SetState(FeatureToggle toggle, FeatureState state, DateTimeOffset changedAt,
        CancellationToken cancellationToken)
    {
        var name = toggle.ToString();
        await using var database = await factory.CreateDbContextAsync(cancellationToken);
        var row = await database.FeatureToggle.SingleOrDefaultAsync(t => t.Name == name, cancellationToken);
        if (row == null) database.FeatureToggle.Add(row = new FeatureToggleEntity { Name = name });
        row.State = state.ToString();
        row.ChangedAt = changedAt;
        await database.SaveChangesAsync(cancellationToken);
        cache.Remove(FlippedKey);
    }

    private FeatureToggleRecord Read(FeatureToggle toggle)
    {
        return Flipped().TryGetValue(toggle.ToString(), out var row) && Enum.TryParse<FeatureState>(row.State, out var state)
            ? new FeatureToggleRecord(toggle, state, row.ChangedAt)
            : new FeatureToggleRecord(toggle, FeatureState.SemiDark, null);
    }

    private IReadOnlyDictionary<string, FeatureToggleEntity> Flipped()
    {
        return cache.GetOrCreate(FlippedKey, entry =>
        {
            entry.Priority = CacheItemPriority.NeverRemove;
            using var database = factory.CreateDbContext();
            return database.FeatureToggle.AsNoTracking().ToDictionary(t => t.Name);
        })!;
    }
}
