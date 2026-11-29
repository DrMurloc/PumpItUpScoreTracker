using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Communities.Contracts;

[ExcludeFromCodeCoverage]
public sealed record CommunityMemberRecord(
    Guid UserId,
    Name Name,
    Uri ProfileImage,
    CommunityRole Role,
    CommunityPermission Permissions,
    bool IsPublic);
