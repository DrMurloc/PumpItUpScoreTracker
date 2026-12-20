using MediatR;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.EventCompetition.Contracts.Commands
{
    [ExcludeFromCodeCoverage]
    public sealed record CreateUnlistedTournamentCommand(Guid TournamentId, Name Name) : IRequest
    {
    }
}
