using MediatR;

namespace ScoreTracker.Randomizer.Contracts.Commands
{
    [ExcludeFromCodeCoverage]
    public sealed record EditMatchCommand(Guid DrawId, string Name, string? WhosPlaying) : IRequest;
}
