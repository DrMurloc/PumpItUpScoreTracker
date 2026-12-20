using MediatR;
using ScoreTracker.SharedKernel.Messaging;

namespace ScoreTracker.EventCompetition.Contracts.Queries
{
    [ExcludeFromCodeCoverage]
    public sealed record GetQualifiersAdminQuery(Guid TournamentId) : IQuery<QualifierAdminView>
    {
    }
}
