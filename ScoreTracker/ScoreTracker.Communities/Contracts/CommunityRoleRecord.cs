using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Communities.Contracts;

[ExcludeFromCodeCoverage]
public sealed record CommunityRoleRecord(CommunityRole? Role, CommunityPermission Permissions);
