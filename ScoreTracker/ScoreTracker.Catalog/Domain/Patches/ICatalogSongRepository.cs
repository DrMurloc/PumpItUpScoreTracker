using ScoreTracker.Catalog.Contracts;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Catalog.Domain.Patches;

internal interface ICatalogSongRepository
{
    Task<SongCatalog> GetAll(CancellationToken cancellationToken);

    Task<Guid?> Add(MixEnum mix, string version, DateOnly? day, SongToAdd song, CancellationToken cancellationToken);
}
