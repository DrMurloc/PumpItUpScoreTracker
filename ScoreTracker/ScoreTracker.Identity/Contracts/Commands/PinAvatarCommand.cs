using MediatR;

namespace ScoreTracker.Identity.Contracts.Commands;

[ExcludeFromCodeCoverage]
public sealed record PinAvatarCommand(Uri ImageUrl) : IRequest;
