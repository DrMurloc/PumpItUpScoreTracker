using MediatR;

namespace ScoreTracker.Randomizer.Contracts.Commands
{
    [ExcludeFromCodeCoverage]
    public sealed record DrawMatchCommand(Guid TournamentId, OpenDraw Draw, string NamedFor,
        string? WhosPlaying = null) : IRequest<DrawDto>;
}
