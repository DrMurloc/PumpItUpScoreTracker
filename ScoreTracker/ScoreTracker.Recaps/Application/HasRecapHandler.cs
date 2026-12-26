using MediatR;
using ScoreTracker.Recaps.Contracts.Queries;
using ScoreTracker.Recaps.Domain;

namespace ScoreTracker.Recaps.Application;

internal sealed class HasRecapHandler(IRecapRepository recaps) : IRequestHandler<HasRecapQuery, bool>
{
    public async Task<bool> Handle(HasRecapQuery request, CancellationToken cancellationToken)
    {
        return (await recaps.GetSummaries(request.Edition, [request.UserId], cancellationToken)).Count > 0;
    }
}
