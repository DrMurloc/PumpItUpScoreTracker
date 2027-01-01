using Microsoft.EntityFrameworkCore;
using ScoreTracker.Catalog.Domain;
using ScoreTracker.Catalog.Infrastructure.Entities;
using ScoreTracker.Data.Persistence;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Catalog.Infrastructure;

internal sealed class EFMixVersionRepository : IMixVersionRepository
{
    private readonly ChartCatalogKeeper _catalog;
    private readonly IDbContextFactory<ChartAttemptDbContext> _factory;

    public EFMixVersionRepository(IDbContextFactory<ChartAttemptDbContext> factory, ChartCatalogKeeper catalog)
    {
        _factory = factory;
        _catalog = catalog;
    }

    public async Task<IReadOnlyList<VersionStamp>> GetVersions(MixEnum mix, CancellationToken cancellationToken = default)
    {
        return (await _catalog.Get(cancellationToken)).VersionsOf(mix);
    }

    public async Task<Guid> Create(MixEnum mix, string name, DateOnly? releaseDate,
        CancellationToken cancellationToken = default)
    {
        var mixId = MixIds.For(mix);
        var trimmed = name.Trim();
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        var existing = await database.Set<MixVersionEntity>()
            .FirstOrDefaultAsync(v => v.MixId == mixId && v.Name == trimmed, cancellationToken);
        if (existing != null) return existing.Id;

        var last = await database.Set<MixVersionEntity>()
            .Where(v => v.MixId == mixId)
            .Select(v => (int?)v.SortOrder)
            .MaxAsync(cancellationToken) ?? 0;
        var entity = new MixVersionEntity
        {
            Id = Guid.NewGuid(),
            MixId = mixId,
            Name = trimmed,
            ReleaseDate = releaseDate,
            SortOrder = last + 10
        };
        await database.Set<MixVersionEntity>().AddAsync(entity, cancellationToken);
        await database.SaveChangesAsync(cancellationToken);
        _catalog.Forget();
        return entity.Id;
    }
}
