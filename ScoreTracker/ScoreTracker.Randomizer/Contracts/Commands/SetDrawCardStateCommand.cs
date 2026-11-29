using MediatR;

namespace ScoreTracker.Randomizer.Contracts.Commands
{
    [ExcludeFromCodeCoverage]
    public sealed record SetDrawCardStateCommand(Guid DrawId, Guid PullId, DrawCardState State) : IRequest
    {
    }
}
