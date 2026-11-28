namespace ScoreTracker.Identity.Contracts;

[ExcludeFromCodeCoverage]
public sealed record MyAvatarRecord(Uri ImageUrl, bool IsPinned, Uri? ImportedImageUrl);
