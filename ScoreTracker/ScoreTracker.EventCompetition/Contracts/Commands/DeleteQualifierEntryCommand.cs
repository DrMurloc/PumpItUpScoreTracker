using MediatR;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.EventCompetition.Contracts.Commands
{
    [ExcludeFromCodeCoverage]
    public sealed record DeleteQualifierEntryCommand(Guid TournamentId, Name UserName) : IRequest
    {
    }
}
