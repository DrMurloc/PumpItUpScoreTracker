using ScoreTracker.ChartComments.Contracts;
using ScoreTracker.Components;
using ScoreTracker.Web.Services;

namespace ScoreTracker.Web.Components.ChartDetails;

public static class CommentItems
{
    public static CommentItem Of(CommentRecord comment, bool isNote, bool isSignedIn, bool mayPost, bool isAnswer = false)
    {
        var translation = comment.Translation;
        return new CommentItem(comment.Id, comment.CreatedAt)
        {
            By = isNote || comment.Deletion != null ? null : AuthorOf(comment),
            Mark = comment.ViewerIsAuthor ? PlayerMark.You : PlayerMark.None,
            IsNote = isNote,
            Words = comment.Deletion == null ? PartsOf(comment.Body) : [],
            Original = translation is { BodyIsTranslated: true } ? new CommentOriginal(PartsOf(translation.OriginalBody), CommentOffers.LanguageOf(translation.SourceLanguage)) { Tag = translation.SourceLanguage } : null,
            IsQueued = translation is { BodyIsTranslated: false, Pending: true },
            IsEdited = comment.EditedAt != null,
            Second = isAnswer ? null : comment.AnchorAt,
            Likes = isNote ? 0 : comment.Votes,
            IsLiked = comment.ViewerVoted,
            May = CommentOffers.To(comment, isNote, isAnswer, isSignedIn, mayPost),
            Gone = comment.Deletion switch
            {
                null => CommentGone.StillThere,
                CommentDeletion.ByModerator => CommentGone.Removed,
                CommentDeletion.ByDeletedAccount => CommentGone.WithItsAccount,
                _ => CommentGone.Deleted
            },
            Answers = comment.Replies.Select(reply => Of(reply, isNote, isSignedIn, mayPost, true)).ToArray()
        };
    }

    private static PlayerCard AuthorOf(CommentRecord comment) => comment.AuthorName is { } name
        ? new PlayerCard(name) { Picture = comment.AuthorImage?.ToString() }
        : new PlayerCard("") { HasLeft = true };

    private static CommentPart[] PartsOf(IEnumerable<CommentSpan> body) => body.Select(span => span.Kind switch
    {
        CommentSpanKind.LineBreak => new CommentPart("\n"),
        CommentSpanKind.Link => new CommentPart(span.Text) { Href = span.Url, IsTrusted = span.IsTrusted },
        _ => new CommentPart(span.Text)
    }).ToArray();
}
