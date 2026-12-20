namespace ScoreTracker.Translations.Contracts.Messages;

[ExcludeFromCodeCoverage]
public sealed record QueueTextForTranslationCommand(string SourceKey, string Text);

[ExcludeFromCodeCoverage]
public sealed record DiscardTranslationRequestsCommand(IReadOnlyList<string> SourceKeys);

[ExcludeFromCodeCoverage]
public sealed record SubmitTranslationBatchesCommand;

[ExcludeFromCodeCoverage]
public sealed record CollectTranslationBatchesCommand;
