using ScoreTracker.Domain.Models.Titles.Phoenix2;
using MediatR;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.OfficialMirror.Application;
using ScoreTracker.OfficialMirror.Contracts.Queries;
using ScoreTracker.OfficialMirror.Domain;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.OfficialMirror.Infrastructure;

internal sealed class OfficialPlacementReader(IMediator mediator, BoardPeerReader boardPeers,
        IOfficialSnapshotRepository snapshots)
    : IOfficialPlacementReader
{
    public Task<IReadOnlyList<AccountPlacement>> GetAccountPlacements(MixEnum mix, DateTimeOffset from,
        DateTimeOffset until, int minimumNames, Guid userId, CancellationToken cancellationToken = default)
    {
        return snapshots.GetAccountPlacements(mix, from, until, minimumNames, userId, PlacementScope.OfficialOnly,
            cancellationToken);
    }

    public Task<IReadOnlyList<NameOnABoard>> GetNamesInFirstWith(MixEnum mix, Guid chartId, DateTimeOffset from,
        DateTimeOffset until, int minimumNames, Guid userId, CancellationToken cancellationToken = default)
    {
        return snapshots.GetNamesInFirstWith(mix, chartId, from, until, minimumNames, userId, PlacementScope.OfficialOnly,
            cancellationToken);
    }

    public Task<IReadOnlyList<AccountOnBoard>> GetAccountsOnChartBoards(MixEnum mix, DateTimeOffset from,
        DateTimeOffset until, Guid userId, CancellationToken cancellationToken = default)
    {
        return snapshots.GetAccountsOnChartBoards(mix, from, until, userId, PlacementScope.OfficialOnly, cancellationToken);
    }

    public Task<IReadOnlyList<WeekOnBoards>> GetWeeksOnBoards(MixEnum mix, IReadOnlyCollection<Guid> userIds,
        DateTimeOffset until, CancellationToken cancellationToken = default)
    {
        return snapshots.GetWeeksOnBoards(mix, userIds, until, PlacementScope.OfficialOnly, cancellationToken);
    }

    public Task<IReadOnlyDictionary<Guid, double>> GetAveragePopularity(MixEnum mix,
        CancellationToken cancellationToken = default)
    {
        return snapshots.GetAveragePopularity(mix, cancellationToken);
    }

    public Task<BoardPeerGroupReading?> GetBoardPeers(MixEnum mix, ChartType chartType, double minimumPool,
        double maximumPool, Guid? viewerAccountId, CancellationToken cancellationToken)
    {
        return boardPeers.GetBoardPeers(mix, chartType, minimumPool, maximumPool, viewerAccountId,
            cancellationToken);
    }

    public Task<BoardPeerGroupReading?> GetBoardBand(MixEnum mix, PumbilityPool pool, double floor, double? ceiling,
        CancellationToken cancellationToken)
    {
        return boardPeers.GetBoardBand(mix, pool, floor, ceiling, cancellationToken);
    }

    public Task<BoardScoreReadings> GetBoardScoresOn(MixEnum mix,
        IReadOnlyCollection<int> boardPlayerIds, IReadOnlyCollection<Guid> chartIds,
        CancellationToken cancellationToken)
    {
        return boardPeers.GetBoardScoresOn(mix, boardPlayerIds, chartIds, cancellationToken);
    }

    public Task<IReadOnlyList<BoardScoreReading>> GetBoardScores(MixEnum mix, ChartType chartType,
        IReadOnlyCollection<int> boardPlayerIds, int minimumLevel, int maximumLevel,
        CancellationToken cancellationToken)
    {
        return boardPeers.GetBoardScores(mix, chartType, boardPlayerIds, minimumLevel, maximumLevel,
            cancellationToken);
    }

    public Task<IReadOnlySet<Guid>> GetChartsWithBoards(MixEnum mix, CancellationToken cancellationToken)
    {
        return boardPeers.GetChartsWithBoards(mix, cancellationToken);
    }

    public Task<IReadOnlyDictionary<Guid, OfficialChartRanking>> GetChartRankings(MixEnum mix,
        CancellationToken cancellationToken)
    {
        return boardPeers.GetChartRankings(mix, cancellationToken);
    }

    public async Task<IReadOnlyDictionary<Guid, OfficialPlacementReading>> EstimatePlacements(MixEnum mix,
        Guid userId, IReadOnlyList<(Guid ChartId, int Score)> scores, CancellationToken cancellationToken)
    {
        var estimates = await mediator.Send(new GetOfficialChartPlacementsQuery(mix, userId,
            scores.Select(s => new GetOfficialChartPlacementsQuery.ChartScore(s.ChartId, s.Score)).ToArray()),
            cancellationToken);
        return estimates.ToDictionary(kv => kv.Key,
            kv => new OfficialPlacementReading(kv.Value.Place, kv.Value.BoardDepth, kv.Value.AsOf));
    }

    public async Task<OfficialBoardReading?> GetPumbilityBoard(MixEnum mix, string boardName,
        CancellationToken cancellationToken)
    {
        var board = await mediator.Send(new GetOfficialPumbilityBoardQuery(mix, boardName), cancellationToken);
        return board == null ? null : new OfficialBoardReading(board.AsOf, board.DescendingValues);
    }
}
