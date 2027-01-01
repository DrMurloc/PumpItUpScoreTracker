using Microsoft.EntityFrameworkCore;
using ScoreTracker.Catalog.Domain;
using ScoreTracker.Catalog.Infrastructure.Entities;
using ScoreTracker.Data.Persistence;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Catalog.Infrastructure;

internal sealed class EFSongMixRepository : ISongMixRepository
{
    private readonly ChartCatalogKeeper _catalog;
    private readonly IDbContextFactory<ChartAttemptDbContext> _factory;

    public EFSongMixRepository(IDbContextFactory<ChartAttemptDbContext> factory, ChartCatalogKeeper catalog)
    {
        _factory = factory;
        _catalog = catalog;
    }

    public async Task SetChannel(MixEnum mix, Guid songId, Channel channel,
        CancellationToken cancellationToken = default)
    {
        var mixId = MixIds.For(mix);
        await using var database = await _factory.CreateDbContextAsync(cancellationToken);
        var row = await database.Set<SongMixEntity>()
            .FirstOrDefaultAsync(r => r.SongId == songId && r.MixId == mixId, cancellationToken);
        if (row == null)
        {
            row = new SongMixEntity { SongId = songId, MixId = mixId };
            await database.Set<SongMixEntity>().AddAsync(row, cancellationToken);
        }

        row.Channel = channel.ToString();
        await database.SaveChangesAsync(cancellationToken);
        _catalog.Forget();
    }
}
