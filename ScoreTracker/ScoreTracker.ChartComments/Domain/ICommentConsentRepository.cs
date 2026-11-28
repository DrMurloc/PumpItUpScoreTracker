namespace ScoreTracker.ChartComments.Domain;

internal interface ICommentConsentRepository
{
    Task<CommentConsent?> GetFor(Guid userId, CancellationToken cancellationToken = default);

    Task Record(Guid userId, int termsVersion, bool consentedToPublicIdentity, DateTimeOffset at,
        CancellationToken cancellationToken = default);
}

internal sealed record CommentConsent(
    DateTimeOffset AgreedToTermsAt,
    int TermsVersion,
    DateTimeOffset? ConsentedToPublicIdentityAt);
