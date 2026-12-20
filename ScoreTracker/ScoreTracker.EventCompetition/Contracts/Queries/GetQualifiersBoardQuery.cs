using MediatR;
using ScoreTracker.SharedKernel.Messaging;

namespace ScoreTracker.EventCompetition.Contracts.Queries
{
    [ExcludeFromCodeCoverage]
    public sealed record GetQualifiersBoardQuery(Guid TournamentId) : IQuery<QualifierBoard>
    {
    }
}
