using MassTransit;
using Microsoft.Extensions.Logging;
using ScoreTracker.ChartComments.Domain;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Translations.Contracts.Events;

namespace ScoreTracker.ChartComments.Application;

internal sealed class CommentTranslationSaga : IConsumer<TextTranslatedEvent>, IConsumer<TextTranslationFailedEvent>
{
    private readonly ICommentRepository _comments;
    private readonly ICommentRenderingRepository _renderings;
    private readonly IDateTimeOffsetAccessor _clock;
    private readonly ILogger<CommentTranslationSaga> _logger;

    public CommentTranslationSaga(ICommentRepository comments, ICommentRenderingRepository renderings,
        IDateTimeOffsetAccessor clock, ILogger<CommentTranslationSaga> logger)
    {
        _comments = comments;
        _renderings = renderings;
        _clock = clock;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<TextTranslatedEvent> context)
    {
        var commentId = CommentSourceKeys.TryParse(context.Message.SourceKey);
        if (commentId == null) return;

        var comment = await _comments.GetById(commentId.Value, context.CancellationToken);
        if (comment == null || comment.IsDeleted || comment.Audience.IsPrivate) return;

        var marked = CommentText.ExtractLinks(comment.Text);
        if (!string.Equals(marked.Text, context.Message.SourceText, StringComparison.Ordinal)) return;

        var kept = new Dictionary<string, string>();
        foreach (var (locale, rendered) in context.Message.Translations)
        {
            var substituted = marked.Substitute(rendered);
            if (!CommentText.LinkSetsMatch(comment.Text, substituted))
            {
                _logger.LogWarning(
                    "Discarding the {Locale} rendering of comment {CommentId}: its links differ from the source",
                    locale, commentId);
                continue;
            }

            if (substituted.Length > 2000)
            {
                _logger.LogWarning(
                    "Discarding the {Locale} rendering of comment {CommentId}: {Length} characters is over the column",
                    locale, commentId, substituted.Length);
                continue;
            }

            kept[locale] = substituted;
        }

        if (kept.Count == 0) return;

        await _renderings.StoreTranslation(comment.Id, context.Message.SourceLanguage, kept,
            context.Message.TranslatedBy, _clock.Now, context.CancellationToken);
    }

    public async Task Consume(ConsumeContext<TextTranslationFailedEvent> context)
    {
        var commentId = CommentSourceKeys.TryParse(context.Message.SourceKey);
        if (commentId == null) return;

        await _renderings.ClearTranslationQueued(commentId.Value, context.CancellationToken);
    }
}
