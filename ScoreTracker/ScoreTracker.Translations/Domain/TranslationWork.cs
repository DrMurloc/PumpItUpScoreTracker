namespace ScoreTracker.Translations.Domain;

internal enum TranslationState
{
    Pending,
    PivotSubmitted,
    PivotDone,
    FanOutSubmitted,
    Translated,
    Failed
}

internal sealed record TranslationWork(
    Guid Id,
    string SourceKey,
    string Text,
    TranslationState State,
    string? SourceLanguage,
    string? PivotJson,
    string? FailureReason,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    DateTimeOffset? LastSubmittedAt = null);
