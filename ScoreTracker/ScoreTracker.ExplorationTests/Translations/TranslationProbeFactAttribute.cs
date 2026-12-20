namespace ScoreTracker.ExplorationTests.Translations;

public sealed class TranslationProbeFactAttribute : FactAttribute
{
    public TranslationProbeFactAttribute()
    {
        if (!ExploreOptIn.Names(ExploreOptIn.Translations))
            Skip = ExploreOptIn.SkipReason("Translation probe (spends real tokens)", ExploreOptIn.Translations);
        else if (!TranslationProbeConfiguration.KeyConfigured)
            Skip = "Translation probe: configure the ClaudeApi:ApiKey user-secret (AppHost store). " +
                   "Running this spends real tokens.";
    }
}
