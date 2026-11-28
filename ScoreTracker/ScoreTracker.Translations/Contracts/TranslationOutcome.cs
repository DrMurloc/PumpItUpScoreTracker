using ScoreTracker.Domain.Records;

namespace ScoreTracker.Translations.Contracts;

[ExcludeFromCodeCoverage]
public sealed record TranslationOutcome(
    PivotResult Pivot,
    IReadOnlyDictionary<string, string> Translations,
    IReadOnlyList<TranslationCall> Calls);

[ExcludeFromCodeCoverage]
public sealed record TranslationCall(string Stage, string ModelId, LanguageModelUsage Usage);
