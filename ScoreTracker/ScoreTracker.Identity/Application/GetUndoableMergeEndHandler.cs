using MediatR;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Identity.Contracts.Queries;
using ScoreTracker.Identity.Domain;

namespace ScoreTracker.Identity.Application;

internal sealed class GetUndoableMergeEndHandler(ICurrentUserAccessor currentUser, IAccountProofReader proofs, IMergeRequestRepository merges)
    : IRequestHandler<GetUndoableMergeEndQuery, DateTimeOffset?>
{
    public async Task<DateTimeOffset?> Handle(GetUndoableMergeEndQuery request, CancellationToken cancellationToken)
    {
        if (!currentUser.IsLoggedIn) return null;

        var me = currentUser.User.Id;
        if (request.UserId != me && !proofs.HasProof(me, request.UserId)) return null;

        return (await merges.GetActiveInvolving(request.UserId, cancellationToken)).Max(merge => (DateTimeOffset?)merge.PurgeAfter);
    }
}
