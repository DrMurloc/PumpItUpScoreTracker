using MediatR;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.EventCompetition.Contracts.Commands
{
    [ExcludeFromCodeCoverage]
    public sealed record DeleteQualifierSubmissionCommand(Guid TournamentId, Name UserName, Guid ChartId) : IRequest
    {
    }
}
