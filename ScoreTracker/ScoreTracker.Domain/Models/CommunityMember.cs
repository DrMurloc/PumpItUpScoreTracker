using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Domain.Models;

[ExcludeFromCodeCoverage]
public sealed record CommunityMember(
    Guid UserId,
    CommunityRole Role,
    CommunityPermission Permissions,
    Guid? GrantedBy,
    DateTimeOffset? JoinedAt);
