using MediatR;

namespace ScoreTracker.Identity.Contracts.Commands;

[ExcludeFromCodeCoverage]
public sealed record DisconnectExternalProviderCommand(string LoginProviderName) : IRequest
{
}
