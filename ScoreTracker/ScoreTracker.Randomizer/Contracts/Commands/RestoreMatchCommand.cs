using MediatR;

namespace ScoreTracker.Randomizer.Contracts.Commands
{
    [ExcludeFromCodeCoverage]
    public sealed record RestoreMatchCommand(Guid DrawId, bool TakesBackTheEnd = false) : IRequest;
}
