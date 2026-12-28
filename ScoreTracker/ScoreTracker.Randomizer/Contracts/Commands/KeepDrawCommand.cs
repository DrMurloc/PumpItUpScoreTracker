using MediatR;

namespace ScoreTracker.Randomizer.Contracts.Commands
{
    [ExcludeFromCodeCoverage]
    public sealed record KeepDrawCommand(OpenDraw Draw, string? Name = null, string? WhosPlaying = null)
        : IRequest<DrawDto>;
}
