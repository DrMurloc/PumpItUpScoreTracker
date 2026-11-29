using MediatR;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Communities.Contracts.Commands;

[ExcludeFromCodeCoverage]
public sealed record SetCommunityLanguageCommand(Name CommunityName, string? Culture) : IRequest;
