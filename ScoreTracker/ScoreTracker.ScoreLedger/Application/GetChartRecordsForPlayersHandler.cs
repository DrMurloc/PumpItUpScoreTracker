using MediatR;
using ScoreTracker.ScoreLedger.Contracts;
using ScoreTracker.ScoreLedger.Contracts.Queries;
using ScoreTracker.ScoreLedger.Domain;

namespace ScoreTracker.ScoreLedger.Application;

internal sealed class GetChartRecordsForPlayersHandler
    : IRequestHandler<GetChartRecordsForPlayersQuery, IReadOnlyList<PlayerChartRecord>>
{
    private readonly IPhoenixRecordRepository _records;

    public GetChartRecordsForPlayersHandler(IPhoenixRecordRepository records)
    {
        _records = records;
    }

    public async Task<IReadOnlyList<PlayerChartRecord>> Handle(GetChartRecordsForPlayersQuery request,
        CancellationToken cancellationToken)
    {
        if (request.UserIds.Count == 0) return Array.Empty<PlayerChartRecord>();

        var wanted = request.UserIds as IReadOnlySet<Guid> ?? request.UserIds.ToHashSet();
        return (await _records.GetRecordedScoresForChart(request.Mix, request.ChartId, cancellationToken))
            .Where(r => wanted.Contains(r.UserId))
            .Select(r => new PlayerChartRecord(r.UserId, r.Record))
            .ToArray();
    }
}
