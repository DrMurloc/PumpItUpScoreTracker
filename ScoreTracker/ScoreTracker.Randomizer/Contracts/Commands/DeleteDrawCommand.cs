using MediatR;

namespace ScoreTracker.Randomizer.Contracts.Commands
{
    [ExcludeFromCodeCoverage]
    public sealed record DeleteDrawCommand(Guid DrawId) : IRequest
    {
    }
}
