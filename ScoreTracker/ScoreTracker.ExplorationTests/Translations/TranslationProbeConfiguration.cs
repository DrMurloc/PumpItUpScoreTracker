using Microsoft.Extensions.Configuration;

namespace ScoreTracker.ExplorationTests.Translations;

internal static class TranslationProbeConfiguration
{
    private static readonly Lazy<IConfigurationRoot> Configuration = new(() =>
        new ConfigurationBuilder()
            .AddUserSecrets<TranslationProbeFactAttribute>(true)
            .Build());

    public static string? ApiKey => Configuration.Value["ClaudeApi:ApiKey"];

    public static bool KeyConfigured => !string.IsNullOrWhiteSpace(ApiKey);

    public static string ReportDirectory =>
        Environment.GetEnvironmentVariable("SCORETRACKER_TRANSLATION_REPORTS")
        ?? Path.Combine(Path.GetTempPath(), "scoretracker-translation-probe");
}
