namespace ScoreTracker.Domain.Records;

[ExcludeFromCodeCoverage]
public sealed record LanguageModelBatchItem(string CustomId, LanguageModelRequest Request);

[ExcludeFromCodeCoverage]
public sealed record LanguageModelBatchStatus(
    string BatchId,
    bool HasEnded,
    long Succeeded,
    long Errored,
    long Expired,
    long Canceled,
    long Processing);

[ExcludeFromCodeCoverage]
public sealed record LanguageModelBatchResult(
    string CustomId,
    LanguageModelResponse? Response,
    string? Error = null);
