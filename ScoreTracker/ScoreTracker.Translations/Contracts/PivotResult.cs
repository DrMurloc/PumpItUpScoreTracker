namespace ScoreTracker.Translations.Contracts;

[ExcludeFromCodeCoverage]
public sealed record TranslationEntity(string Surface, string Canonical, string Kind);

[ExcludeFromCodeCoverage]
public sealed record PivotResult(
    string SourceLanguage,
    string English,
    string Register,
    bool FormalityMarked,
    string Tone,
    IReadOnlyList<TranslationEntity> Entities);
