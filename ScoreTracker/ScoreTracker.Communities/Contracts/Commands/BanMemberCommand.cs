using MediatR;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Communities.Contracts.Commands;

[ExcludeFromCodeCoverage]
public sealed record BanMemberCommand(Name CommunityName, Guid UserId) : IRequest;
