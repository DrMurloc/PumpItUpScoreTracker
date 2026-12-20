using MediatR;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Communities.Contracts.Commands;

[ExcludeFromCodeCoverage]
public sealed record SetDefaultAdminPermissionsCommand(Name CommunityName, CommunityPermission Permissions) : IRequest;
