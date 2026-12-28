using MediatR;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.PlayerProgress.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.PlayerProgress.Application;

internal sealed class PumbilityPoolReader(IMediator mediator) : IPumbilityPoolReader
{
    public async Task<IReadOnlySet<Guid>> GetChartsInPool(MixEnum mix, Guid userId,
        CancellationToken cancellationToken)
    {
        if (!mix.HasPumbility()) return new HashSet<Guid>();
        var pool = await mediator.Send(new GetTop50ForPlayerQuery(userId, null, Mix: mix), cancellationToken);
        return pool.Select(best => best.ChartId).ToHashSet();
    }
}
