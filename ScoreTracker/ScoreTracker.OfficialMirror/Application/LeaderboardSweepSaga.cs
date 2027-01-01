using MassTransit;
using MediatR;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Domain.Services;
using ScoreTracker.Domain.Services.Contracts;
using ScoreTracker.OfficialMirror.Contracts;
using ScoreTracker.OfficialMirror.Contracts.Commands;
using ScoreTracker.OfficialMirror.Contracts.Events;
using ScoreTracker.OfficialMirror.Contracts.Messages;
using ScoreTracker.OfficialMirror.Contracts.Queries;
using ScoreTracker.OfficialMirror.Domain;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.OfficialMirror.Application;

internal sealed class LeaderboardSweepSaga : IConsumer<StartLeaderboardImportCommand>,
    IConsumer<FinishLeaderboardRunCommand>,
    IConsumer<RebuildWeeklyHighlightsCommand>,
    IConsumer<RefreshPopularityCommand>,
    IRequestHandler<GetLastLeaderboardImportTimestampQuery, DateTimeOffset?>,
    IRequestHandler<GetMissingChartsQuery, IReadOnlyList<MissingChartRecord>>,
    IRequestHandler<ResolveMissingChartCommand>
{
    private static readonly SemaphoreSlim FinishGate = new(1, 1);

    private readonly IOfficialSiteClient _officialSite;
    private readonly IOfficialSnapshotRepository _snapshots;
    private readonly IOfficialRecordRepository _records;
    private readonly IOfficialPlayerIdentityRepository _identity;
    private readonly IChartRepository _charts;
    private readonly ITierListRepository _tierLists;
    private readonly IDateTimeOffsetAccessor _dateTime;
    private readonly IBus _bus;
    private readonly IMediator _mediator;
    private readonly ILogger _logger;

    public LeaderboardSweepSaga(IOfficialSiteClient officialSite, IOfficialSnapshotRepository snapshots,
        IOfficialRecordRepository records, IOfficialPlayerIdentityRepository identity,
        IChartRepository charts, ITierListRepository tierLists, IDateTimeOffsetAccessor dateTime,
        IBus bus, IMediator mediator, ILogger<LeaderboardSweepSaga> logger)
    {
        _mediator = mediator;
        _officialSite = officialSite;
        _snapshots = snapshots;
        _records = records;
        _identity = identity;
        _charts = charts;
        _tierLists = tierLists;
        _dateTime = dateTime;
        _bus = bus;
        _logger = logger;
    }

    public async Task<DateTimeOffset?> Handle(GetLastLeaderboardImportTimestampQuery request,
        CancellationToken cancellationToken)
    {
        return (await _snapshots.GetLatestSealed(request.Mix, cancellationToken))?.CompletedAt;
    }

    public async Task<IReadOnlyList<MissingChartRecord>> Handle(GetMissingChartsQuery request,
        CancellationToken cancellationToken)
    {
        return (await _snapshots.GetMissingCharts(request.Mix, cancellationToken))
            .Select(m => new MissingChartRecord(m.Id, m.SongName, m.ChartType, m.Level, m.FirstIdentified,
                m.LastIdentified))
            .ToArray();
    }

    public Task Handle(ResolveMissingChartCommand request, CancellationToken cancellationToken)
    {
        return _snapshots.DeleteMissingChart(request.Id, cancellationToken);
    }

    public async Task Consume(ConsumeContext<StartLeaderboardImportCommand> context)
    {
        var mix = context.Message.Mix;
        var ct = context.CancellationToken;
        var now = _dateTime.Now;

        if (await _snapshots.HasLiveRun(mix, now - SweepRuns.HeartbeatWindow, ct))
        {
            _logger.LogWarning(
                "A {Mix} leaderboard sweep is already in flight (heartbeat within {Window}); skipping this trigger",
                mix, SweepRuns.HeartbeatWindow);
            return;
        }

        var isBaseline = !await _snapshots.AnySealed(mix, ct);
        var snapshotId = await _snapshots.CreateRun(mix, isBaseline, now, ct);
        try
        {
            await RunSweep(snapshotId, mix, isBaseline, ct);
        }
        catch (Exception e)
        {
            _logger.LogError(e, "{Mix} leaderboard sweep failed; snapshot {SnapshotId} stays unsealed", mix,
                snapshotId);
            await _snapshots.MarkFailed(snapshotId, FailureText.Of(e), CancellationToken.None);
            throw;
        }
    }

    public async Task Consume(ConsumeContext<FinishLeaderboardRunCommand> context)
    {
        var (mix, snapshotId) = (context.Message.Mix, context.Message.SnapshotId);
        var ct = context.CancellationToken;
        await FinishGate.WaitAsync(ct);
        try
        {
            var run = SweepRuns.NextToFinish(await _snapshots.GetUnfinishedRuns(mix, ct),
                await _snapshots.GetLatestSealed(mix, ct), _dateTime.Now);
            if (run?.Id != snapshotId)
            {
                _logger.LogWarning("{Mix} snapshot {SnapshotId} is not the run to finish next", mix, snapshotId);
                return;
            }

            try
            {
                await _records.DeleteHighlights(snapshotId, false, ct);
                await FinishRun(snapshotId, mix, run.IsBaseline, run.LastProgressAt, ct);
            }
            catch (Exception e)
            {
                _logger.LogError(e, "Finishing {Mix} snapshot {SnapshotId} failed; it stays unsealed", mix,
                    snapshotId);
                await _snapshots.MarkFailed(snapshotId, FailureText.Of(e), CancellationToken.None);
                throw;
            }
        }
        finally
        {
            FinishGate.Release();
        }
    }

    private async Task RunSweep(int snapshotId, MixEnum mix, bool isBaseline, CancellationToken ct)
    {
        var players = new SweepPlayerCache(_snapshots, mix, _dateTime.Now);

        await _snapshots.UpdateProgress(snapshotId, "RatingBoards", 0, 0, 0, _dateTime.Now, ct);
        await SweepRatingBoards(snapshotId, mix, players, ct);

        var chartScores = await SweepChartBoards(snapshotId, mix, players, ct);

        await _snapshots.UpdateProgress(snapshotId, "Popularity", 0, 0, 0, _dateTime.Now, ct);
        await SweepPopularity(snapshotId, mix, ct);

        await _snapshots.UpdateProgress(snapshotId, "TierLists", 0, 0, 0, _dateTime.Now, ct);
        await PopulateOfficialScoresTierList(mix, chartScores, ct);

        await _snapshots.UpdateProgress(snapshotId, SweepRuns.HighlightsStage, 0, 0, 0, _dateTime.Now, ct);
        await FinishGate.WaitAsync(ct);
        try
        {
            await FinishRun(snapshotId, mix, isBaseline, null, ct);
        }
        finally
        {
            FinishGate.Release();
        }
    }

    private async Task FinishRun(int snapshotId, MixEnum mix, bool isBaseline, DateTimeOffset? sealedAt,
        CancellationToken ct)
    {
        await ComputeHighlights(snapshotId, mix, isBaseline, ct);

        await _snapshots.Seal(snapshotId, sealedAt ?? _dateTime.Now, ct);
        _logger.LogInformation("{Mix} snapshot {SnapshotId} sealed", mix, snapshotId);

        await _bus.Publish(new OfficialSnapshotSealedEvent(mix, isBaseline), ct);
    }

    private async Task ComputeHighlights(int snapshotId, MixEnum mix, bool isBaseline, CancellationToken ct)
    {
        var previous = await _snapshots.GetSealedBefore(mix, snapshotId, ct);
        var boards = await _snapshots.GetBoards(mix, ct);
        var current = await _snapshots.GetPlacements(snapshotId, PlacementScope.OfficialOnly, ct);
        var previousPlacements = previous == null
            ? null
            : await _snapshots.GetPlacements(previous.Id, PlacementScope.OfficialOnly, ct);

        if (!isBaseline && previousPlacements != null &&
            await ExplainVanishedTags(snapshotId, mix, boards, current, previousPlacements, ct) > 0)
        {
            current = await _snapshots.GetPlacements(snapshotId, PlacementScope.OfficialOnly, ct);
            previousPlacements = await _snapshots.GetPlacements(previous!.Id, PlacementScope.OfficialOnly, ct);
        }

        var seen = isBaseline
            ? null
            : SeenPlayers.Combine(boards, previousPlacements, await _snapshots.GetSeenPlayerIds(mix, snapshotId,
                PlacementScope.OfficialOnly, SeenPlayers.ToCheck(boards, current, previousPlacements), ct));
        var input = new HighlightsInput(mix, snapshotId, isBaseline, boards, current, previousPlacements,
            await _records.GetBoardRecords(mix, ct),
            await _records.GetFolderRecords(mix, ct),
            await _records.GetCrossMixHighs(mix, ct),
            seen,
            ScoringConfiguration.PumbilityScoring(mix, false));
        var result = HighlightsCalculator.Calculate(input);
        await _records.WriteHighlights(snapshotId, mix, result.Highlights, false, ct);
        await _records.UpsertBoardRecords(result.UpdatedBoardRecords, ct);
        await _records.UpsertFolderRecords(mix, result.UpdatedFolderRecords, ct);
        _logger.LogInformation("{Mix} snapshot {SnapshotId}: {Count} highlights", mix, snapshotId,
            result.Highlights.Count);
    }

    private async Task<int> ExplainVanishedTags(int snapshotId, MixEnum mix,
        IReadOnlyList<BoardDimension> boards, IReadOnlyList<PlacementRow> current,
        IReadOnlyList<PlacementRow> previous, CancellationToken ct)
    {
        var findings = VanishedTagAnalyzer.Analyze(snapshotId, await _snapshots.GetPlayers(mix, ct),
            boards, current, previous);
        var written = await _identity.WriteFindings(mix, findings, ct);

        var pending = (await _identity.GetFindings(mix, true, ct))
            .Where(f => f.Verdict == VanishVerdicts.Merge && f.NewPlayerId != null)
            .ToArray();

        var merged = 0;
        foreach (var finding in pending)
            try
            {
                await _mediator.Send(new AcceptRenameProposalCommand(finding.Id, true), ct);
                merged++;
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                _logger.LogError(e, "{Mix} snapshot {SnapshotId}: merging {Old} into {New} failed",
                    mix, snapshotId, finding.OldUsername, finding.NewUsername);
            }

        if (findings.Count > 0 || merged > 0)
            _logger.LogInformation(
                "{Mix} snapshot {SnapshotId}: {Found} tags left the boards ({New} new), {Merged} of {Eligible} merged",
                mix, snapshotId, findings.Count, written.Count, merged, pending.Length);
        return merged;
    }

    public async Task Consume(ConsumeContext<RefreshPopularityCommand> context)
    {
        var mix = context.Message.Mix;
        var ct = context.CancellationToken;
        var latest = await _snapshots.GetLatestSealed(mix, ct);
        if (latest == null)
        {
            _logger.LogWarning("No sealed {Mix} snapshot to attach popularity to; run an import first", mix);
            return;
        }

        await _snapshots.DeletePopularity(latest.Id, ct);
        await SweepPopularity(latest.Id, mix, ct);
        _logger.LogInformation("{Mix} popularity refreshed onto snapshot {SnapshotId}", mix, latest.Id);
    }

    public async Task Consume(ConsumeContext<RebuildWeeklyHighlightsCommand> context)
    {
        var mix = context.Message.Mix;
        var ct = context.CancellationToken;
        await _records.DeleteHighlights(mix, ct);
        await _records.ResetRecords(mix, ct);

        var runs = await _snapshots.GetSealedAscending(mix, ct);
        var boards = await _snapshots.GetBoards(mix, ct);
        var crossMix = await _records.GetCrossMixHighs(mix, ct);
        var scoring = ScoringConfiguration.PumbilityScoring(mix, false);
        var seen = new HashSet<int>();
        IReadOnlyList<PlacementRow>? previous = null;
        var isFirst = true;
        foreach (var run in runs)
        {
            var current = await _snapshots.GetPlacements(run.Id, PlacementScope.OfficialOnly, ct);
            var input = new HighlightsInput(mix, run.Id, isFirst || run.IsBaseline, boards, current, previous,
                await _records.GetBoardRecords(mix, ct), await _records.GetFolderRecords(mix, ct), crossMix,
                seen, scoring);
            var result = HighlightsCalculator.Calculate(input);
            await _records.WriteHighlights(run.Id, mix, result.Highlights, false, ct);
            await _records.UpsertBoardRecords(result.UpdatedBoardRecords, ct);
            await _records.UpsertFolderRecords(mix, result.UpdatedFolderRecords, ct);
            seen.UnionWith(SeenPlayers.OnChartBoards(boards, current));
            previous = current;
            isFirst = false;
        }

        _logger.LogInformation("{Mix} weekly highlights rebuilt across {Count} snapshots", mix, runs.Count);
    }

    private async Task SweepRatingBoards(int snapshotId, MixEnum mix, SweepPlayerCache players,
        CancellationToken ct)
    {
        var entries = (await _officialSite.GetRatingBoards(mix, ct)).ToArray();
        await WriteRatingBoards(snapshotId, mix, players, entries, ct);
    }

    private async Task WriteRatingBoards(int snapshotId, MixEnum mix, SweepPlayerCache players,
        IReadOnlyCollection<RatingBoardEntry> entries, CancellationToken ct)
    {
        foreach (var boardGroup in entries.GroupBy(e => e.BoardName))
        {
            var board = await _snapshots.EnsureBoard(mix, LeaderboardTypes.Rating, boardGroup.Key, null, null,
                null, ct);
            var ids = await players.Resolve(boardGroup.Select(e => (e.Username, e.AvatarUrl)).ToArray(), ct);
            var rows = Placements.Olympic(boardGroup, e => e.Value)
                .Select(p => new PlacementRow(board.Id, ids[p.Item.Username], p.Place, p.Item.Value))
                .ToArray();
            await _snapshots.WritePlacements(snapshotId, rows, ct);
        }
    }

    private async Task<List<(Chart Chart, string Username, PhoenixScore Score)>> SweepChartBoards(int snapshotId,
        MixEnum mix, SweepPlayerCache players, CancellationToken ct)
    {
        var chartScores = new List<(Chart Chart, string Username, PhoenixScore Score)>();
        var misses = new List<MissingChartSighting>();
        var written = 0;
        var skipped = 0;
        await foreach (var board in _officialSite.GetOfficialChartBoards(mix, ct))
        {
            if (board.Chart == null || board.SkipReason != null)
            {
                skipped++;
                if (board.Missing != null) misses.Add(board.Missing);
                _logger.LogWarning("Skipping board {Index}/{Total}: {Reason}", board.BoardIndex,
                    board.BoardsTotal, board.SkipReason);
                await _snapshots.UpdateProgress(snapshotId, "ChartBoards", board.BoardsTotal, written, skipped,
                    _dateTime.Now, ct);
                continue;
            }

            var chart = board.Chart;
            var dim = await _snapshots.EnsureBoard(mix, LeaderboardTypes.Chart,
                chart.Song.Name + " " + chart.DifficultyString, chart.Id, chart.Type.ToString(),
                chart.Level, ct);
            var ids = await players.Resolve(
                board.Entries.Select(e => (e.Username, e.AvatarUrl)).ToArray(), ct);
            var rows = Placements.Olympic(board.Entries, e => (int)e.Score)
                .Select(p => new PlacementRow(dim.Id, ids[p.Item.Username], p.Place, (int)p.Item.Score))
                .ToArray();
            await _snapshots.WritePlacements(snapshotId, rows, ct);
            chartScores.AddRange(board.Entries.Select(e => (chart, e.Username, e.Score)));

            written++;
            await _snapshots.UpdateProgress(snapshotId, "ChartBoards", board.BoardsTotal, written, skipped,
                _dateTime.Now, ct);
        }

        await _snapshots.UpsertMissingCharts(mix, misses, _dateTime.Now, ct);
        return chartScores;
    }

    private async Task SweepPopularity(int snapshotId, MixEnum mix, CancellationToken ct)
    {
        var (popularity, missing) = await _officialSite.GetOfficialChartLeaderboardEntries(mix, ct);
        var entries = popularity.ToArray();
        await _snapshots.UpsertMissingCharts(mix, missing, _dateTime.Now, ct);
        await _snapshots.WritePopularity(snapshotId,
            entries.Where(e => e.Place > 0).Select(e => (e.Chart.Id, e.Place)).ToArray(), ct);

        foreach (var levelTypeGroup in entries.GroupBy(e => (e.Chart.Level, e.Chart.Type)))
        {
            var charts = levelTypeGroup.ToArray();
            var average = charts.Average(c => c.Place);
            var standardDev = StdDev(charts.Select(c => c.Place), true);
            var mediumMin = average - standardDev / 2;
            var easyMin = average + standardDev / 2;
            var veryEasyMin = average + standardDev;
            var oneLevelOverrated = average + standardDev * 1.5;
            var hardMin = average - standardDev;
            var veryHardMin = average - standardDev * 1.5;
            foreach (var (chart, place, _) in levelTypeGroup)
            {
                var category = TierListCategory.Unrecorded;
                if (place == -1)
                    category = TierListCategory.Unrecorded;
                else if (place < veryHardMin)
                    category = TierListCategory.Overrated;
                else if (place < hardMin)
                    category = TierListCategory.VeryEasy;
                else if (place < mediumMin)
                    category = TierListCategory.Easy;
                else if (place < easyMin)
                    category = TierListCategory.Medium;
                else if (place < veryEasyMin)
                    category = TierListCategory.Hard;
                else if (place < oneLevelOverrated)
                    category = TierListCategory.VeryHard;
                else
                    category = TierListCategory.Underrated;

                await _tierLists.SaveEntry(mix, new SongTierListEntry("Popularity", chart.Id, category, place),
                    ct);
            }
        }
    }

    private async Task PopulateOfficialScoresTierList(MixEnum mix,
        List<(Chart Chart, string Username, PhoenixScore Score)> entries, CancellationToken ct)
    {
        var chartLevelGroups = entries.GroupBy(e => (e.Chart.Type, e.Chart.Level))
            .ToDictionary(g => g.Key,
                g => (IDictionary<string, IDictionary<Guid, PhoenixScore>>)g.GroupBy(e => e.Username)
                    .ToDictionary(gu => gu.Key,
                        gu => (IDictionary<Guid, PhoenixScore>)gu.ToDictionary(u => u.Chart.Id, u => u.Score)));

        foreach (var group in chartLevelGroups)
        {
            var tierListEntries =
                TierListProcessor.ProcessIntoTierList(group.Value, group.Key.Level, "Official Scores");
            foreach (var entry in tierListEntries) await _tierLists.SaveEntry(mix, entry, ct);
        }
    }

    private static double StdDev(IEnumerable<int> values, bool asSample)
    {
        var list = values.ToArray();
        double mean = list.Sum() / (double)list.Length;
        var sumOfSquares = list.Select(value => (value - mean) * (value - mean)).Sum();
        return Math.Sqrt(sumOfSquares / (asSample ? list.Length - 1 : list.Length));
    }

    private sealed class SweepPlayerCache
    {
        private readonly Dictionary<string, (int Id, bool HasAvatar)> _players =
            new(StringComparer.OrdinalIgnoreCase);

        private readonly IOfficialSnapshotRepository _snapshots;
        private readonly MixEnum _mix;
        private readonly DateTimeOffset _seenAt;

        public SweepPlayerCache(IOfficialSnapshotRepository snapshots, MixEnum mix, DateTimeOffset seenAt)
        {
            _snapshots = snapshots;
            _mix = mix;
            _seenAt = seenAt;
        }

        public async Task<IReadOnlyDictionary<string, int>> Resolve(
            IReadOnlyCollection<(string Username, Uri? Avatar)> players, CancellationToken ct)
        {
            var requested = players
                .Select(p => (p.Username, Tag: OfficialPlayerTag.Normalize(p.Username), p.Avatar))
                .ToArray();
            var toEnsure = requested
                .Where(p => !_players.TryGetValue(p.Tag, out var known) ||
                            (!known.HasAvatar && p.Avatar != null))
                .GroupBy(p => p.Tag, StringComparer.OrdinalIgnoreCase)
                .Select(g => g.OrderByDescending(p => p.Avatar != null).First())
                .Select(p => (p.Username, p.Avatar))
                .ToArray();
            if (toEnsure.Length > 0)
            {
                var ensured = await _snapshots.EnsurePlayers(_mix, toEnsure, _seenAt, ct);
                foreach (var player in ensured)
                    _players[player.Username] = (player.Id, player.Avatar != null);
            }

            return requested
                .GroupBy(p => p.Username, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(g => g.Key, g => _players[g.First().Tag].Id, StringComparer.OrdinalIgnoreCase);
        }
    }
}
