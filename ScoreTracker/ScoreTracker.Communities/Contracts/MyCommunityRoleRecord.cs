using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Communities.Contracts;

[ExcludeFromCodeCoverage]
public sealed record MyCommunityRoleRecord(Guid CommunityId, Name CommunityName, CommunityRole Role,
    CommunityPermission Permissions);
