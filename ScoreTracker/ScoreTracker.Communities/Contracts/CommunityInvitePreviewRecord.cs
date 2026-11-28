using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Communities.Contracts;

[ExcludeFromCodeCoverage]
public sealed record CommunityInvitePreviewRecord(
    Name CommunityName,
    CommunityPrivacyType PrivacyType,
    int MemberCount,
    DateOnly? ExpirationDate,
    bool IsExpired,
    bool IsBanned,
    bool IsAlreadyMember);
