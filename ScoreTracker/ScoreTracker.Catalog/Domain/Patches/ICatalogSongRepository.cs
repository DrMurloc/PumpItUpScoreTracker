namespace ScoreTracker.Catalog.Domain.Patches;

internal interface ICatalogSongRepository
{
    Task<SongCatalog> GetAll(CancellationToken cancellationToken);
}
