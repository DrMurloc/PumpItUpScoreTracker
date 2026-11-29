using MediatR;

namespace ScoreTracker.Randomizer.Contracts.Commands
{
    [ExcludeFromCodeCoverage]
    public sealed record RenameDrawCommand(Guid DrawId, string NewName) : IRequest
    {
    }
}
