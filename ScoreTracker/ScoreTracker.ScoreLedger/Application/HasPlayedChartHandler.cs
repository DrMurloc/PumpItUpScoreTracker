using MediatR;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.ScoreLedger.Contracts.Queries;
using ScoreTracker.ScoreLedger.Domain;

namespace ScoreTracker.ScoreLedger.Application;

internal sealed class HasPlayedChartHandler(IScoreJournalRepository journal, ICurrentUserAccessor currentUser)
    : IRequestHandler<HasPlayedChartQuery, bool>
{
    public async Task<bool> Handle(HasPlayedChartQuery request, CancellationToken cancellationToken)
    {
        return currentUser.IsLoggedIn && await journal.HasPlayed(currentUser.User.Id, request.ChartId, cancellationToken);
    }
}
