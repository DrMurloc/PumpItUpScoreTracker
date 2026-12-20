using MediatR;

namespace ScoreTracker.EventCompetition.Contracts.Commands
{
    [ExcludeFromCodeCoverage]
    public sealed record SetQualifierAutoSubmitCommand(Guid TournamentId, bool Enabled) : IRequest
    {
    }
}
