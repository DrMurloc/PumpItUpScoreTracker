namespace ScoreTracker.Translations.Domain;

internal interface ITranslationRequestRepository
{
    Task Upsert(string sourceKey, string text, DateTimeOffset now, CancellationToken cancellationToken = default);

    Task Discard(IReadOnlyList<string> sourceKeys, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<TranslationWork>> NextIn(TranslationState state, int take,
        DateTimeOffset? notSubmittedSince = null, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Guid>> MarkSubmitted(IReadOnlyList<TranslationWork> works, Guid batchId,
        TranslationState newState, DateTimeOffset now, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<TranslationWork>> InBatch(Guid batchId, CancellationToken cancellationToken = default);

    Task CompletePivot(Guid id, string sourceLanguage, string pivotJson, DateTimeOffset now,
        CancellationToken cancellationToken = default);

    Task CompleteTranslation(Guid id, DateTimeOffset now, CancellationToken cancellationToken = default);

    Task Fail(Guid id, string reason, DateTimeOffset now, CancellationToken cancellationToken = default);

    Task<TranslationFigures> Summarize(DateTimeOffset spentSince, CancellationToken cancellationToken = default);

    Task<int> CountIn(TranslationState state, CancellationToken cancellationToken = default);

    Task<DateTimeOffset?> OldestPendingCreatedAt(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<TranslationWork>> RecentFailures(int take, CancellationToken cancellationToken = default);

    Task<int> RequeueTranslated(DateTimeOffset now, CancellationToken cancellationToken = default);

    Task<int> RequeueFailed(DateTimeOffset now, CancellationToken cancellationToken = default);
}

internal sealed record TranslationFigures(int Waiting, int Failed, decimal Spent, DateTimeOffset? LastSentAt);
