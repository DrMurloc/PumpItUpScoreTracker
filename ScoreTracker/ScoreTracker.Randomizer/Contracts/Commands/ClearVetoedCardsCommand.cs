using MediatR;

namespace ScoreTracker.Randomizer.Contracts.Commands
{
    [ExcludeFromCodeCoverage]
    public sealed record ClearVetoedCardsCommand(Guid DrawId) : IRequest<DrawDto>
    {
    }
}
