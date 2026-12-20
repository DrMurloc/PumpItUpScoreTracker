namespace ScoreTracker.Translations.Contracts.Events;

[ExcludeFromCodeCoverage]
public sealed record TextTranslatedEvent(
    string SourceKey,
    string SourceText,
    string SourceLanguage,
    IReadOnlyDictionary<string, string> Translations,
    string TranslatedBy);
