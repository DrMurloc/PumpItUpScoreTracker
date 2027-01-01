using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.OfficialMirror.Contracts;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.OfficialMirror.Domain;

internal interface IOfficialSnapshotRepository
{
    Task<int> CreateRun(MixEnum mix, bool isBaseline, DateTimeOffset startedAt, CancellationToken ct);
    Task UpdateProgress(int snapshotId, string stage, int boardsExpected, int boardsWritten, int boardsSkipped,
        DateTimeOffset at, CancellationToken ct);
    Task MarkFailed(int snapshotId, string error, CancellationToken ct);
    Task Seal(int snapshotId, DateTimeOffset completedAt, CancellationToken ct);

    Task<bool> HasLiveRun(MixEnum mix, DateTimeOffset heartbeatCutoff, CancellationToken ct);
    Task<SnapshotRun?> GetLatestSealed(MixEnum mix, CancellationToken ct);

    Task<SnapshotRun?> GetSealedBefore(MixEnum mix, int snapshotId, CancellationToken ct);

    Task<IReadOnlyList<SnapshotRun>> GetSealedAscending(MixEnum mix, CancellationToken ct);
    Task<IReadOnlyList<SnapshotRun>> GetRecentRuns(MixEnum mix, int count, CancellationToken ct);

    Task<IReadOnlyList<SnapshotRun>> GetUnfinishedRuns(MixEnum mix, CancellationToken ct);
    Task<bool> AnySealed(MixEnum mix, CancellationToken ct);

    Task<IReadOnlyList<BoardDimension>> GetBoards(MixEnum mix, CancellationToken ct);
    Task<BoardDimension> EnsureBoard(MixEnum mix, string leaderboardType, string name, Guid? chartId,
        string? chartType, int? level, CancellationToken ct);

    Task<IReadOnlyList<PlayerDimension>> EnsurePlayers(MixEnum mix,
        IReadOnlyCollection<(string Username, Uri? Avatar)> players, DateTimeOffset seenAt, CancellationToken ct);

    Task<IReadOnlyList<PlayerDimension>> GetPlayers(MixEnum mix, CancellationToken ct);

    Task WritePlacements(int snapshotId, IReadOnlyCollection<PlacementRow> rows, CancellationToken ct);
    Task<IReadOnlyList<PlacementRow>> GetPlacements(int snapshotId, PlacementScope scope, CancellationToken ct);

    Task<IReadOnlyList<PlacementRow>> GetPlacementsInPieces(int snapshotId, IReadOnlyCollection<int> leaderboardIds,
        PlacementScope scope, CancellationToken ct);

    Task<IReadOnlyList<ChartBoardScore>> GetChartBoardScoresIn(MixEnum mix, int snapshotId,
        PlacementScope scope, CancellationToken ct);

    Task<int> ReplaceSupplemented(int snapshotId, IReadOnlyCollection<PlacementRow> stored,
        IReadOnlyCollection<PlacementRow> wanted, CancellationToken ct);

    Task<bool> AnySupplementedBefore(MixEnum mix, int snapshotId, CancellationToken ct);

    Task<(int Players, int Rows)> CountSupplemented(int snapshotId, CancellationToken ct);
    Task WritePopularity(int snapshotId, IReadOnlyCollection<(Guid ChartId, int Place)> rows, CancellationToken ct);

    Task<IReadOnlyList<(Guid ChartId, int Place)>> GetPopularity(int snapshotId, CancellationToken ct);

    Task<IReadOnlyList<PlayerDimension>> GetPlayersByIds(IReadOnlyCollection<int> playerIds, CancellationToken ct);
    Task<PlayerDimension?> GetPlayerByUsername(MixEnum mix, string username, CancellationToken ct);

    Task<PlayerDimension?> GetPlayerByUserId(MixEnum mix, Guid userId, CancellationToken ct);

    Task<IReadOnlyList<PlayerDimension>> GetPlayersByUserIds(MixEnum mix, IReadOnlyCollection<Guid> userIds,
        CancellationToken ct);

    Task<IReadOnlyList<string>> GetPlayerNames(MixEnum mix, PlacementScope scope, CancellationToken ct);

    Task<IReadOnlyList<OfficialPlayerRecord>> SearchPlayersInSnapshot(int snapshotId, string term, int take,
        CancellationToken ct);

    Task<IReadOnlyList<string>> FilterNamesInSnapshot(int snapshotId, IReadOnlyCollection<string> names,
        CancellationToken ct);

    Task<IReadOnlyList<PlayerDimension>> GetPlayersByUsernames(MixEnum mix,
        IReadOnlyCollection<string> usernames, CancellationToken ct);

    Task<IReadOnlyList<PlayerChartPlacement>> GetChartPlacementsFor(int snapshotId,
        IReadOnlyCollection<int> playerIds, IReadOnlyCollection<Guid> chartIds, PlacementScope scope,
        CancellationToken ct);

    Task<IReadOnlyList<BoardChartScoreRow>> GetChartScoresIn(int snapshotId, PlacementScope scope,
        CancellationToken ct);

    Task<IReadOnlySet<int>> GetSeenPlayerIds(MixEnum mix, int beforeSnapshotId, PlacementScope scope,
        IReadOnlyCollection<int> playerIds, CancellationToken ct);

    Task<IReadOnlyList<PlacementRow>> GetBoardPlacements(int snapshotId, int leaderboardId, PlacementScope scope,
        CancellationToken ct);

    Task<IReadOnlyList<PlacementRow>> GetBoardPlacements(int snapshotId, IReadOnlyCollection<int> leaderboardIds,
        PlacementScope scope, CancellationToken ct);

    Task<IReadOnlyList<PlacementDetail>> GetPlacementDetails(int snapshotId, PlacementScope scope,
        CancellationToken ct);

    Task<IReadOnlyList<PlayerTimelineRow>> GetPlayerTimeline(int playerId, PlacementScope scope,
        CancellationToken ct);

    Task<IReadOnlyList<AccountPlacement>> GetAccountPlacements(MixEnum mix, DateTimeOffset from,
        DateTimeOffset until, int minimumNames, Guid userId, PlacementScope scope, CancellationToken ct);

    Task<IReadOnlyList<NameOnABoard>> GetNamesInFirstWith(MixEnum mix, Guid chartId, DateTimeOffset from,
        DateTimeOffset until, int minimumNames, Guid userId, PlacementScope scope, CancellationToken ct);

    Task<IReadOnlyList<(int SnapshotId, Guid ChartId, int Place)>> GetPopularityHistory(MixEnum mix,
        int snapshots, CancellationToken ct);

    Task<IReadOnlyList<AccountOnBoard>> GetAccountsOnChartBoards(MixEnum mix, DateTimeOffset from, DateTimeOffset until,
        Guid userId, PlacementScope scope, CancellationToken ct);

    Task<IReadOnlyList<WeekOnBoards>> GetWeeksOnBoards(MixEnum mix, IReadOnlyCollection<Guid> userIds,
        DateTimeOffset until, PlacementScope scope, CancellationToken ct);

    Task<IReadOnlyDictionary<Guid, double>> GetAveragePopularity(MixEnum mix, CancellationToken ct);

    Task<IReadOnlyList<(int SnapshotId, DateTimeOffset CompletedAt, decimal MinScore, int Count)>>
        GetBoardFloorHistory(MixEnum mix, string boardName, int depth, PlacementScope scope, CancellationToken ct);

    Task<IReadOnlyList<ChartBoardDepth>> GetChartBoardDepths(int snapshotId, PlacementScope scope,
        CancellationToken ct);

    Task UpsertMissingCharts(MixEnum mix, IReadOnlyCollection<MissingChartSighting> sightings,
        DateTimeOffset seenAt, CancellationToken ct);

    Task<IReadOnlyList<MissingChartRow>> GetMissingCharts(MixEnum mix, CancellationToken ct);
    Task DeleteMissingChart(int id, CancellationToken ct);
    Task DeletePopularity(int snapshotId, CancellationToken ct);

    Task<IReadOnlyList<(MixEnum Mix, SnapshotRun Run)>> GetUnfinishedAndLatestRuns(CancellationToken ct);

    Task<WaitingOnTheBoards> CountWhatWaits(CancellationToken ct);
}
