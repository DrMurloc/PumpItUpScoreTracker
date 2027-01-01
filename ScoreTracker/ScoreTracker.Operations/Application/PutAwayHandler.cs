using MediatR;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Operations.Contracts;
using ScoreTracker.Operations.Contracts.Commands;
using ScoreTracker.Operations.Contracts.Queries;
using ScoreTracker.Operations.Domain;

namespace ScoreTracker.Operations.Application;

internal sealed class PutAwayHandler(IPutAwayRepository issues, IDateTimeOffsetAccessor clock) : IRequestHandler<PutAwayCommand>, IRequestHandler<ShowAgainCommand>,
    IRequestHandler<GetStartsAndPutAwayQuery, StartsAndPutAwayRecord>
{
    public Task Handle(PutAwayCommand request, CancellationToken cancellationToken) =>
        issues.PutAway(new PutAwayRecord(request.Key, clock.Now, request.Amount), cancellationToken);

    public Task Handle(ShowAgainCommand request, CancellationToken cancellationToken) => issues.ShowAgain(request.Keys, cancellationToken);

    public Task<StartsAndPutAwayRecord> Handle(GetStartsAndPutAwayQuery request, CancellationToken cancellationToken) => issues.GetWithStarts(request.Since, cancellationToken);
}
