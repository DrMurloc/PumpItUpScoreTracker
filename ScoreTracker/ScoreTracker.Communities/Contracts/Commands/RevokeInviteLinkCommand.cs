using MediatR;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Communities.Contracts.Commands;

[ExcludeFromCodeCoverage]
public sealed record RevokeInviteLinkCommand(Name CommunityName, Guid InviteCode) : IRequest;
