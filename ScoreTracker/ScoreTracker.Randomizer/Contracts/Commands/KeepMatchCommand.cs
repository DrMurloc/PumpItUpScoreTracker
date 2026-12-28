using MediatR;

namespace ScoreTracker.Randomizer.Contracts.Commands
{
    [ExcludeFromCodeCoverage]
    public sealed record KeepMatchCommand(Guid DrawId, OpenDraw Draw) : IRequest;
}
