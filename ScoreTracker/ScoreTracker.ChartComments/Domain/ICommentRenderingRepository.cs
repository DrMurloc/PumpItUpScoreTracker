namespace ScoreTracker.ChartComments.Domain;

internal sealed record CommentRenderingRow(Guid CommentId, string Locale, string Text, string TranslatedBy);

internal interface ICommentRenderingRepository
{
    Task StoreTranslation(Guid commentId, string sourceLanguage,
        IReadOnlyDictionary<string, string> renderings, string translatedBy, DateTimeOffset now,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<CommentRenderingRow>> GetFor(IReadOnlyList<Guid> commentIds,
        CancellationToken cancellationToken = default);

    Task<bool> AnyFor(Guid commentId, CancellationToken cancellationToken = default);

    Task DeleteFor(Guid commentId, CancellationToken cancellationToken = default);

    Task ClearTranslationQueued(Guid commentId, CancellationToken cancellationToken = default);
}
