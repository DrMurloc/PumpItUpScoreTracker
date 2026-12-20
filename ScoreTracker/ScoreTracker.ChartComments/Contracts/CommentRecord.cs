using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.ChartComments.Contracts;

[ExcludeFromCodeCoverage]
public sealed record CommentRecord(
    Guid Id,
    Guid ChartId,
    Guid? AuthorId,
    Name? AuthorName,
    Name? AuthorCountry,
    Uri? AuthorImage,
    IReadOnlyList<CommentSpan> Body,
    int Votes,
    bool ViewerVoted,
    bool ViewerIsAuthor,
    bool ViewerMayModerate,
    DateTimeOffset CreatedAt,
    DateTimeOffset? EditedAt,
    CommentDeletion? Deletion,
    IReadOnlyList<CommentRecord> Replies,
    CommentTranslationRecord? Translation = null,
    decimal? AnchorAt = null,
    bool IsNote = false);

[ExcludeFromCodeCoverage]
public sealed record CommentTranslationRecord(
    string? SourceLanguage,
    bool BodyIsTranslated,
    string? BodyLocale,
    IReadOnlyList<CommentSpan> OriginalBody,
    IReadOnlyList<string> AvailableLocales,
    bool Pending);

[ExcludeFromCodeCoverage]
public sealed record CommentPageRecord(
    IReadOnlyList<CommentRecord> Roots,
    int TotalRoots,
    bool HasMore,
    bool TranslationOffered = false);

[ExcludeFromCodeCoverage]
public sealed record CommentScopeRecord(CommentAudience Audience, Name Label, bool CanPost = true);

[ExcludeFromCodeCoverage]
public sealed record CommentScopeCountRecord(CommentAudience Audience, int AnchoredComments);

[ExcludeFromCodeCoverage]
public sealed record CommentConsentRecord(bool NeedsTerms, bool NeedsPublicIdentityConsent)
{
    public bool NeedsAnything => NeedsTerms || NeedsPublicIdentityConsent;
}
