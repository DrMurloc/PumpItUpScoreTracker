using MediatR;

namespace ScoreTracker.Randomizer.Contracts.Commands
{
    [ExcludeFromCodeCoverage]
    public sealed record EndMatchCommand(Guid DrawId) : IRequest;
}
