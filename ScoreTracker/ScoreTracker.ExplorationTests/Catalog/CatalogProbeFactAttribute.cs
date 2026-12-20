namespace ScoreTracker.ExplorationTests.Catalog;

public sealed class CatalogProbeFactAttribute : FactAttribute
{
    public CatalogProbeFactAttribute()
    {
        if (!CatalogProbeConfiguration.ConnectionConfigured)
            Skip = "Catalog probe: configure the CatalogProbe:ConnectionString user-secret (AppHost " +
                   "store) or the SCORETRACKER_CATALOG_CONNECTION env var to run against a populated database.";
    }
}
