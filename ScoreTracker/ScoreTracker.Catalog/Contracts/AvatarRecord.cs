using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Catalog.Contracts;

[ExcludeFromCodeCoverage]
public sealed record AvatarRecord(
    string Name,
    IReadOnlyList<MixEnum> Mixes,
    IReadOnlyList<AvatarPictureRecord> Pictures);

[ExcludeFromCodeCoverage]
public sealed record AvatarPictureRecord(
    Uri ImageUrl,
    IReadOnlyList<MixEnum> Mixes,
    IReadOnlyList<Uri> AllUrls);
