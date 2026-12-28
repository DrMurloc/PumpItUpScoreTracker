using MediatR;

namespace ScoreTracker.Randomizer.Contracts.Commands
{
    [ExcludeFromCodeCoverage]
    public sealed record DeleteMatchCommand(Guid DrawId) : IRequest<DrawDto>;
}
