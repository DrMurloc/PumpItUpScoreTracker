using Microsoft.Extensions.Configuration;

namespace ScoreTracker.ExplorationTests.Catalog;

internal static class CatalogProbeConfiguration
{
    private static readonly Lazy<IConfigurationRoot> Configuration = new(() =>
        new ConfigurationBuilder()
            .AddUserSecrets<CatalogProbeFactAttribute>(true)
            .Build());

    public static string? ConnectionString =>
        Environment.GetEnvironmentVariable("SCORETRACKER_CATALOG_CONNECTION")
        ?? Configuration.Value["CatalogProbe:ConnectionString"];

    public static bool ConnectionConfigured => !string.IsNullOrWhiteSpace(ConnectionString);

    public static string? Setting(string key) => Configuration.Value[key];
}
