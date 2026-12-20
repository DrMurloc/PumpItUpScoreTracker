using MediatR;

namespace ScoreTracker.Randomizer.Contracts.Commands
{
    [ExcludeFromCodeCoverage]
    public sealed record PushDrawToDiscordCommand(Guid DrawId) : IRequest
    {
    }
}
