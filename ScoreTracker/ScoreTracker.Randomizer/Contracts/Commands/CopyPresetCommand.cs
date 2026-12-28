using MediatR;

namespace ScoreTracker.Randomizer.Contracts.Commands
{
    [ExcludeFromCodeCoverage]
    public sealed record CopyPresetCommand(Guid LinkId) : IRequest<bool>;
}
