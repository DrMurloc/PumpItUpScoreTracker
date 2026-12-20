using MediatR;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Communities.Contracts.Commands;

[ExcludeFromCodeCoverage]
public sealed record SetCommunityPrivacyCommand(Name CommunityName, CommunityPrivacyType PrivacyType) : IRequest;
