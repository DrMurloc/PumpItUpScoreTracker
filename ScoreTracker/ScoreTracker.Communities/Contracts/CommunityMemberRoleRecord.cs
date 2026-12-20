using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Communities.Contracts;

[ExcludeFromCodeCoverage]
public sealed record CommunityMemberRoleRecord(Guid UserId, CommunityRole Role);
