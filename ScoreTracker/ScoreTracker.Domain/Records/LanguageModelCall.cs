namespace ScoreTracker.Domain.Records;

[ExcludeFromCodeCoverage]
public sealed record LanguageModelRequest(
    string ModelId,
    string SystemPrompt,
    string UserPrompt,
    string? JsonSchema = null);

[ExcludeFromCodeCoverage]
public sealed record LanguageModelUsage(
    int InputTokens,
    int OutputTokens,
    int CacheCreationInputTokens = 0,
    int CacheReadInputTokens = 0);

[ExcludeFromCodeCoverage]
public sealed record LanguageModelResponse(string Text, string ModelId, LanguageModelUsage Usage);
