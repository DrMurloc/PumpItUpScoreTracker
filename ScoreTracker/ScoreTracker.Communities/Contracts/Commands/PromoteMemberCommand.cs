using MediatR;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Communities.Contracts.Commands;

[ExcludeFromCodeCoverage]
public sealed record PromoteMemberCommand(Name CommunityName, Guid UserId, CommunityPermission Permissions) : IRequest;
