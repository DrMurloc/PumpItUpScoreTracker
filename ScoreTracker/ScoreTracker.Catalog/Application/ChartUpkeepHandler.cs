using MediatR;
using ScoreTracker.Catalog.Contracts.Commands;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Domain.SecondaryPorts;

namespace ScoreTracker.Catalog.Application;

internal sealed class ChartUpkeepHandler(IChartRepository charts) : IRequestHandler<SetChartVideoCommand>, IRequestHandler<ClearChartCacheCommand>,
    IRequestHandler<GetKnownChartIdsQuery, IReadOnlySet<Guid>>
{
    public async Task Handle(SetChartVideoCommand request, CancellationToken cancellationToken)
    {
        await charts.SetChartVideo(request.ChartId, request.Video, request.Channel, cancellationToken);
        charts.ClearCache();
    }

    public Task Handle(ClearChartCacheCommand request, CancellationToken cancellationToken)
    {
        charts.ClearCache();
        return Task.CompletedTask;
    }

    public Task<IReadOnlySet<Guid>> Handle(GetKnownChartIdsQuery request, CancellationToken cancellationToken) => charts.GetKnownIds(request.Ids, cancellationToken);
}
