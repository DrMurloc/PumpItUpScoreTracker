using MediatR;

namespace ScoreTracker.Randomizer.Contracts.Commands
{
    [ExcludeFromCodeCoverage]
    public sealed record PutBackMatchCommand(DrawDto Match) : IRequest;
}
