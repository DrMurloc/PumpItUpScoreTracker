using MediatR;

namespace ScoreTracker.Randomizer.Contracts.Commands
{
    [ExcludeFromCodeCoverage]
    public sealed record KeepDrawCommand(OpenDraw Draw, string? Name = null, string? WhosPlaying = null,
        Guid? SlugOfAFirstOne = null) : IRequest<DrawDto>;
}
