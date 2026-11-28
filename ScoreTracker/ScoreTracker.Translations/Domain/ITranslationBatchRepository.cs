using ScoreTracker.Domain.Records;

namespace ScoreTracker.Translations.Domain;

internal sealed record TranslationBatchInfo(
    Guid Id,
    string ProviderBatchId,
    TranslationState Stage,
    DateTimeOffset SubmittedAt);

internal interface ITranslationBatchRepository
{
    Task Record(TranslationBatchInfo batch, int itemCount, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<TranslationBatchInfo>> Open(CancellationToken cancellationToken = default);

    Task Complete(Guid id, LanguageModelUsage totalUsage, decimal costUsd, DateTimeOffset now,
        CancellationToken cancellationToken = default);

    Task<decimal> SpendSince(DateTimeOffset cutoff, CancellationToken cancellationToken = default);

    Task<DateTimeOffset?> LastSubmittedAt(CancellationToken cancellationToken = default);

    Task<DateTimeOffset?> LastCollectedAt(CancellationToken cancellationToken = default);
}
