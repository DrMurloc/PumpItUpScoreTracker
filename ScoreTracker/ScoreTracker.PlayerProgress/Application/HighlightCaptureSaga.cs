using MassTransit;
using MediatR;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.ChartIntelligence.Contracts.Queries;
using ScoreTracker.Domain.Events;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.PlayerProgress.Contracts.Events;
using ScoreTracker.PlayerProgress.Contracts.Queries;
using ScoreTracker.PlayerProgress.Domain;
using ScoreTracker.SharedKernel.Caching;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.PlayerProgress.Application;

internal sealed class HighlightCaptureSaga : IConsumer<PlayerScoresUpdatedEvent>,
    IConsumer<UserWeeklyChartsProgressedEvent>,
    IRequestHandler<GetScoreHighlightsQuery, IEnumerable<ScoreHighlightRecord>>,
    IRequestHandler<GetPlayerMilestonesQuery, IEnumerable<PlayerMilestoneRecord>>,
    IRequestHandler<GetScoreHighlightsForSessionsQuery, IEnumerable<ScoreHighlightRecord>>,
    IRequestHandler<GetPlayerMilestonesForSessionsQuery, IEnumerable<PlayerMilestoneRecord>>
{
    private readonly IMemoryCache _cache;
    private readonly IChartRepository _charts;
    private readonly IDateTimeOffsetAccessor _dateTime;
    private readonly IPlayerFolderLevelRepository _folderLevels;
    private readonly IScoreHighlightRepository _highlights;
    private readonly ILogger<HighlightCaptureSaga> _logger;
    private readonly IMediator _mediator;
    private readonly IPlayerMilestoneRepository _milestones;
    private readonly IPlayerStatsReader _playerStats;
    private readonly IScoreReader _scores;
    private readonly IScoreAttemptReader _attempts;
    private readonly IOfficialPlacementReader _officialPlacements;
    private readonly ISeasonReader _seasons;

    public HighlightCaptureSaga(IChartRepository charts, IScoreReader scores,
        IPlayerStatsReader playerStats, IScoreHighlightRepository highlights,
        IPlayerMilestoneRepository milestones, IPlayerFolderLevelRepository folderLevels, IMediator mediator,
        IMemoryCache cache, IDateTimeOffsetAccessor dateTime, IScoreAttemptReader attempts,
        IOfficialPlacementReader officialPlacements, ISeasonReader seasons,
        ILogger<HighlightCaptureSaga> logger)
    {
        _seasons = seasons;
        _attempts = attempts;
        _officialPlacements = officialPlacements;
        _charts = charts;
        _scores = scores;
        _playerStats = playerStats;
        _highlights = highlights;
        _milestones = milestones;
        _folderLevels = folderLevels;
        _mediator = mediator;
        _cache = cache;
        _dateTime = dateTime;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<UserWeeklyChartsProgressedEvent> context)
    {
        var e = context.Message;
        var chart = (await _charts.GetCharts(e.Mix, chartIds: new[] { e.ChartId },
            cancellationToken: context.CancellationToken)).FirstOrDefault();
        if (chart == null) return;
        await _milestones.Append(e.Mix, e.UserId, new[]
        {
            new PlayerMilestoneWrite(MilestoneKind.WeeklyPlacement, null, _dateTime.Now,
                NewValue: e.Place, Title: chart.Song.Name, Detail: chart.DifficultyString)
        }, context.CancellationToken);
    }

    public async Task Consume(ConsumeContext<PlayerScoresUpdatedEvent> context)
    {
        var e = context.Message;
        var flags = new Dictionary<Guid, HighlightFlags>();
        var details = new Dictionary<Guid, HighlightDetail>();
        var writes = new List<ScoreHighlightWrite>();
        var lamps = new List<PlayerMilestoneWrite>();

        CaptureData? captured = null;

        if (!e.Mix.UsesLegacyScoring() && e.Changes.Any())
            try
            {
                captured = await LoadCaptureData(e, context.CancellationToken);
                writes = await ComputeFlags(e, captured, flags, details, lamps, context.CancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Highlight capture failed for user {UserId} ({Mix}) — publishing un-flagged",
                    e.UserId, e.Mix);
                flags.Clear();
                details.Clear();
                lamps.Clear();
                captured = null;
            }

        if (writes.Count > 0)
            await _highlights.UpsertFlags(e.Mix, e.UserId, writes, context.CancellationToken);
        if (lamps.Count > 0)
            await _milestones.Append(e.Mix, e.UserId, lamps, context.CancellationToken);

        var milestones = lamps
            .Select(l => new PlayerMilestoneRecord(l.Kind, l.SessionId, l.OccurredAt, l.OldValue, l.NewValue,
                l.Title, l.Detail))
            .ToList();
        var titleProgress = (IReadOnlyList<TitleProgressDelta>)Array.Empty<TitleProgressDelta>();
        var hardmode = HardmodeSaga.HardmodeReprice.None;

        if (!e.Mix.UsesLegacyScoring())
            try
            {
                var stats = await _mediator.Send(new PlayerRatingSaga.CaptureSessionStats(e.UserId, e.Mix,
                        e.Changes.Select(c => c.ChartId).Distinct().ToArray(), e.SessionId, e.Changes),
                    context.CancellationToken);
                milestones.AddRange(stats.Milestones);
                foreach (var chartId in stats.ImproverChartIds)
                    flags[chartId] = flags.GetValueOrDefault(chartId) | HighlightFlags.CompetitiveImprover;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Rating step failed for user {UserId} ({Mix}) — snapshot ships without stats",
                    e.UserId, e.Mix);
            }

        try
        {
            var titles = await _mediator.Send(new TitleSaga.CaptureSessionTitles(e.UserId, e.Mix, e.SessionId,
                e.Changes, e.TitlesFound), context.CancellationToken);
            milestones.AddRange(titles.Milestones);
            titleProgress = titles.Progress;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Title step failed for user {UserId} ({Mix}) — snapshot ships without titles",
                e.UserId, e.Mix);
        }

        try
        {
            hardmode = await _mediator.Send(new HardmodeSaga.RepriceHardmodePool(e.UserId, e.Mix, e.Changes),
                context.CancellationToken);

            var hardmodeLamps = HardmodeMilestones(hardmode, e.SessionId);
            if (hardmodeLamps.Count > 0)
            {
                await _milestones.Append(e.Mix, e.UserId, hardmodeLamps, context.CancellationToken);
                milestones.AddRange(hardmodeLamps.Select(l => new PlayerMilestoneRecord(l.Kind, l.SessionId,
                    l.OccurredAt, l.OldValue, l.NewValue, l.Title, l.Detail)));
            }

            var hardmodeWrites = FlagHardmode(e, hardmode, captured, flags, details);
            if (hardmodeWrites.Count > 0)
                await _highlights.UpsertFlags(e.Mix, e.UserId, hardmodeWrites, context.CancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Hardmode step failed for user {UserId} ({Mix}) — the board keeps its last total",
                e.UserId, e.Mix);
        }

        try
        {
            if (await RunningSeason(e.Mix, context.CancellationToken) is { } season)
                await _mediator.Send(new PlayerRatingSaga.CaptureSessionStats(e.UserId, e.Mix,
                        e.Changes.Select(c => c.ChartId).Distinct().ToArray(), e.SessionId, e.Changes, season),
                    context.CancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Season pass failed for user {UserId} ({Mix}) — the season row keeps its last total",
                e.UserId, e.Mix);
        }

        await context.Publish(ScoreHighlightsCapturedEvent.Create(e.OccurredAt, e.UserId, e.Mix, e.SessionId,
            e.Changes.Select(c => new ScoreHighlightsCapturedEvent.HighlightedChange(c.ChartId, c.IsNewPass,
                c.OldScore, c.NewScore, c.Plate, c.IsBroken,
                flags.TryGetValue(c.ChartId, out var f) ? f : HighlightFlags.None,
                details.GetValueOrDefault(c.ChartId))).ToArray(),
            milestones, titleProgress, e.Announce));
    }

    public async Task<IEnumerable<ScoreHighlightRecord>> Handle(GetScoreHighlightsQuery request,
        CancellationToken cancellationToken)
    {
        return await _highlights.GetHighlights(request.Mix, request.UserId, request.Since, request.Until,
            cancellationToken);
    }

    public async Task<IEnumerable<PlayerMilestoneRecord>> Handle(GetPlayerMilestonesQuery request,
        CancellationToken cancellationToken)
    {
        return await _milestones.GetMilestones(request.Mix, request.UserId, request.Since, request.Until,
            cancellationToken);
    }

    public async Task<IEnumerable<ScoreHighlightRecord>> Handle(GetScoreHighlightsForSessionsQuery request,
        CancellationToken cancellationToken)
    {
        return await _highlights.GetHighlightsBySessions(request.UserId, request.SessionIds, cancellationToken);
    }

    public async Task<IEnumerable<PlayerMilestoneRecord>> Handle(GetPlayerMilestonesForSessionsQuery request,
        CancellationToken cancellationToken)
    {
        return await _milestones.GetMilestonesBySessions(request.UserId, request.SessionIds, cancellationToken);
    }

    private sealed record CaptureData(
        Dictionary<Guid, Chart> Charts,
        Dictionary<Guid, RecordedPhoenixScore> Bests,
        Dictionary<Guid, int> Top50Ranks,
        IDictionary<Guid, double> ScoringLevels,
        Dictionary<(ChartType Type, DifficultyLevel Level), int> FolderSizes,
        Dictionary<(ChartType Type, DifficultyLevel Level), int> FolderClears,
        PlayerStatsRecord Stats);

    private async Task<List<ScoreHighlightWrite>> ComputeFlags(PlayerScoresUpdatedEvent e, CaptureData data,
        Dictionary<Guid, HighlightFlags> flags, Dictionary<Guid, HighlightDetail> details,
        List<PlayerMilestoneWrite> lamps, CancellationToken cancellationToken)
    {
        var known = e.Changes
            .Where(c => data.Charts.ContainsKey(c.ChartId) && data.Bests.ContainsKey(c.ChartId))
            .ToArray();

        FlagTop50(known, data, flags, details);

        var passed = FolderLevelCalculator.PassedScores(data.Bests.Values);
        var previousFolders = await LoadPreviousFolderLevels(e, cancellationToken);
        var touchedFolders = new List<FolderLevelRecord>();

        foreach (var folder in known.GroupBy(c => (data.Charts[c.ChartId].Type, data.Charts[c.ChartId].Level)))
        {
            await FlagScoreQuality(e, folder.Key, folder.ToArray(), data, flags, details, cancellationToken);
            var newPasses = folder.Where(c => c.IsNewPass && !data.Bests[c.ChartId].IsBroken).ToArray();
            CaptureFolderLamps(e, folder.ToArray(), folder.Key, data, newPasses.Length, lamps);
            FlagFolderCompletionAndDebut(e.Mix, folder.Key, newPasses, data, flags, details);

            var level = FolderLevelCalculator.ComputeOne(e.Mix, folder.Key.Type, folder.Key.Level,
                data.Charts.Values, passed);
            if (level == null) continue;
            touchedFolders.Add(level);

            var moved = FolderLevelCalculator.Diff(previousFolders?.GetValueOrDefault(level.Folder), level,
                e.SessionId, e.OccurredAt);
            if (moved != null) lamps.Add(moved);
        }

        await SaveFolderLevels(e, touchedFolders, cancellationToken);
        await SaveSeasonFolderLevels(e, touchedFolders, data, cancellationToken);

        if (e.Mix.HasOfficialBoards())
            await FlagOfficialPlacements(e, known, data, flags, details, cancellationToken);
        await RecordAttempts(e, known, data, details, cancellationToken);

        return known
            .Where(c => flags.GetValueOrDefault(c.ChartId) != HighlightFlags.None
                        || details.ContainsKey(c.ChartId))
            .Select(c => new ScoreHighlightWrite(c.ChartId, e.SessionId, e.OccurredAt,
                flags.GetValueOrDefault(c.ChartId),
                data.Charts[c.ChartId].Level,
                data.ScoringLevels.TryGetValue(c.ChartId, out var sl) ? sl : null,
                details.GetValueOrDefault(c.ChartId)))
            .ToList();
    }

    private async Task FlagOfficialPlacements(PlayerScoresUpdatedEvent e,
        PlayerScoresUpdatedEvent.ScoreChange[] known, CaptureData data,
        Dictionary<Guid, HighlightFlags> flags, Dictionary<Guid, HighlightDetail> details,
        CancellationToken cancellationToken)
    {
        var scored = known
            .Select(c => data.Bests[c.ChartId])
            .Where(b => !b.IsBroken && b.Score != null)
            .Select(b => (b.ChartId, Score: (int)b.Score!.Value))
            .ToArray();
        if (scored.Length == 0) return;

        try
        {
            var placements = await _officialPlacements.EstimatePlacements(e.Mix, e.UserId, scored,
                cancellationToken);
            foreach (var (chartId, estimate) in placements)
            {
                flags[chartId] = flags.GetValueOrDefault(chartId) | HighlightFlags.OfficialBoardPlacement;
                details[chartId] = Detail(details, chartId) with
                {
                    OfficialPlace = estimate.Place,
                    OfficialBoardDepth = estimate.BoardDepth,
                    OfficialAsOf = estimate.AsOf
                };
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Official placement estimate failed for user {UserId} ({Mix})", e.UserId, e.Mix);
        }
    }

    private async Task RecordAttempts(PlayerScoresUpdatedEvent e, PlayerScoresUpdatedEvent.ScoreChange[] known,
        CaptureData data, Dictionary<Guid, HighlightDetail> details, CancellationToken cancellationToken)
    {
        if (e.SessionId == null) return;
        var passes = known
            .Where(c => c.IsNewPass && !data.Bests[c.ChartId].IsBroken)
            .Select(c => c.ChartId)
            .ToArray();
        if (passes.Length == 0) return;

        try
        {
            var counts = await _attempts.GetSessionAttemptCounts(e.UserId, e.SessionId.Value, passes,
                cancellationToken);
            foreach (var (chartId, attempts) in counts)
                details[chartId] = Detail(details, chartId) with { AttemptsBeforeClear = attempts };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Attempt counts failed for user {UserId} ({Mix})", e.UserId, e.Mix);
        }
    }

    private async Task<CaptureData> LoadCaptureData(PlayerScoresUpdatedEvent e,
        CancellationToken cancellationToken)
    {
        var charts = (await _charts.GetCharts(e.Mix, cancellationToken: cancellationToken)).ToDictionary(c => c.Id);
        var bests = (await _scores.GetBestScores(e.Mix, e.UserId, cancellationToken)).ToDictionary(s => s.ChartId);
        var top50 = e.Mix.HasPumbility()
            ? (await _mediator.Send(new GetTop50ForPlayerQuery(e.UserId, null, Mix: e.Mix), cancellationToken))
            .Select((s, i) => (s.ChartId, Rank: i + 1))
            .ToDictionary(x => x.ChartId, x => x.Rank)
            : new Dictionary<Guid, int>();
        var scoringLevels = await _mediator.Send(new GetChartScoringLevelsQuery(e.Mix), cancellationToken);

        var stats = await _playerStats.GetStats(e.Mix, e.UserId, cancellationToken);

        var folderSizes = charts.Values.GroupBy(c => (c.Type, c.Level))
            .ToDictionary(g => g.Key, g => g.Count());
        var folderClears = bests.Values
            .Where(b => !b.IsBroken && b.Score != null && charts.ContainsKey(b.ChartId))
            .GroupBy(b => (charts[b.ChartId].Type, charts[b.ChartId].Level))
            .ToDictionary(g => g.Key, g => g.Count());
        return new CaptureData(charts, bests, top50, scoringLevels, folderSizes, folderClears, stats);
    }

    private const int PerfectGameScore = 1_000_000;

    private static HighlightDetail Detail(Dictionary<Guid, HighlightDetail> details, Guid id)
    {
        return details.TryGetValue(id, out var d) ? d : new HighlightDetail();
    }

    private List<PlayerMilestoneWrite> HardmodeMilestones(HardmodeSaga.HardmodeReprice hardmode, Guid? sessionId)
    {
        var lamps = new List<PlayerMilestoneWrite>();
        if (!hardmode.Persisted) return lamps;
        Add(MilestoneKind.HardmodePumbilityGain, hardmode.Combined);
        Add(MilestoneKind.HardmodeSinglesPumbilityGain, hardmode.Singles);
        Add(MilestoneKind.HardmodeDoublesPumbilityGain, hardmode.Doubles);
        return lamps;

        void Add(MilestoneKind kind, HardmodeSaga.HardmodePoolMove move)
        {
            if (!move.Gained) return;
            var standing = move.Rank is { } place && move.Field is { } field ? $"{place}|{field}" : null;
            lamps.Add(new PlayerMilestoneWrite(kind, sessionId, _dateTime.Now, move.Old, move.New,
                Detail: standing));
        }
    }

    private static List<ScoreHighlightWrite> FlagHardmode(PlayerScoresUpdatedEvent e,
        HardmodeSaga.HardmodeReprice hardmode, CaptureData? data,
        Dictionary<Guid, HighlightFlags> flags, Dictionary<Guid, HighlightDetail> details)
    {
        var writes = new List<ScoreHighlightWrite>();
        if (data == null || hardmode.Ranks.Count == 0) return writes;

        foreach (var change in e.Changes)
        {
            if (!hardmode.Ranks.TryGetValue(change.ChartId, out var rank)) continue;
            if (!data.Charts.TryGetValue(change.ChartId, out var chart)) continue;
            if (!data.Bests.TryGetValue(change.ChartId, out var best) || best.IsBroken || best.Score == null)
                continue;

            var gain = hardmode.Gains.TryGetValue(change.ChartId, out var g) && g > 0 ? g : (double?)null;
            flags[change.ChartId] = flags.GetValueOrDefault(change.ChartId) | HighlightFlags.HardmodeTop50;
            details[change.ChartId] = (details.GetValueOrDefault(change.ChartId) ?? new HighlightDetail())
                with { HardmodeRank = rank, HardmodeGain = gain };

            writes.Add(new ScoreHighlightWrite(change.ChartId, e.SessionId, e.OccurredAt,
                HighlightFlags.HardmodeTop50, chart.Level,
                data.ScoringLevels.TryGetValue(change.ChartId, out var sl) ? sl : null,
                details[change.ChartId]));
        }

        return writes;
    }

    private static void FlagTop50(PlayerScoresUpdatedEvent.ScoreChange[] known,
        CaptureData data, Dictionary<Guid, HighlightFlags> flags, Dictionary<Guid, HighlightDetail> details)
    {
        foreach (var change in known)
        {
            var chart = data.Charts[change.ChartId];
            var best = data.Bests[change.ChartId];
            if (best.IsBroken || best.Score == null) continue;

            if (!data.Top50Ranks.TryGetValue(chart.Id, out var rank)) continue;
            flags[chart.Id] = flags.GetValueOrDefault(chart.Id) | HighlightFlags.PumbilityTop50;
            details[chart.Id] = Detail(details, chart.Id) with { PumbilityRank = rank };
        }
    }

    private async Task FlagScoreQuality(PlayerScoresUpdatedEvent e,
        (ChartType Type, DifficultyLevel Level) folder, PlayerScoresUpdatedEvent.ScoreChange[] folderChanges,
        CaptureData data, Dictionary<Guid, HighlightFlags> flags, Dictionary<Guid, HighlightDetail> details,
        CancellationToken cancellationToken)
    {
        var singlesType = ChartTypeCategory.Single.TypeOn(e.Mix);
        if (folder.Type != singlesType && folder.Type != ChartTypeCategory.Double.TypeOn(e.Mix)) return;

        var competitive = folder.Type == singlesType
            ? data.Stats.SinglesCompetitiveLevel
            : data.Stats.DoublesCompetitiveLevel;
        if ((int)folder.Level < competitive - 5) return;

        var cohort = await GetCohortScores(e.Mix, e.UserId, folder.Type, folder.Level, competitive,
            cancellationToken);
        foreach (var change in folderChanges)
        {
            var best = data.Bests[change.ChartId];
            if (best.IsBroken || best.Score == null) continue;
            var cohortScores = cohort.GetValueOrDefault(change.ChartId, Array.Empty<PhoenixScore>());
            if (cohortScores.Length == 0) continue;

            var score = (int)best.Score.Value;
            var percentile = ScoreRankings.TieInclusivePercentile(cohortScores, best.Score.Value);
            var pgCount = cohortScores.Count(s => (int)s == PerfectGameScore);

            details[change.ChartId] = Detail(details, change.ChartId) with
            {
                PeerCount = cohortScores.Length,
                PeerBetterCount = cohortScores.Count(s => (int)s > score),
                PeerPgCount = pgCount,
                PeerPercentile = percentile
            };

            if (percentile < 0.9) continue;
            if (score == PerfectGameScore && pgCount * 2 > cohortScores.Length) continue;

            flags[change.ChartId] = flags.GetValueOrDefault(change.ChartId) | HighlightFlags.ScoreQuality90;
        }
    }

    private static void FlagFolderCompletionAndDebut(MixEnum mix, (ChartType Type, DifficultyLevel Level) folder,
        PlayerScoresUpdatedEvent.ScoreChange[] newPasses, CaptureData data,
        Dictionary<Guid, HighlightFlags> flags, Dictionary<Guid, HighlightDetail> details)
    {
        if (newPasses.Length == 0) return;
        var size = data.FolderSizes.GetValueOrDefault(folder);
        var clears = data.FolderClears.GetValueOrDefault(folder);

        if (size > 0 && clears / (double)size >= 0.9)
            foreach (var chartId in newPasses.Select(p => p.ChartId))
                flags[chartId] = flags.GetValueOrDefault(chartId) | HighlightFlags.FolderCompletion90;

        if ((int)folder.Level < CompetitiveLevels.Floor(mix, folder.Type, data.Stats)) return;
        var priorClears = clears - newPasses.Length;
        var debutSlots = 3 - priorClears;
        if (debutSlots <= 0) return;
        var ordinal = priorClears;
        foreach (var chartId in newPasses
                     .OrderByDescending(c => data.ScoringLevels.TryGetValue(c.ChartId, out var sl) ? sl : 0)
                     .ThenByDescending(c => (int?)data.Bests[c.ChartId].Score ?? 0)
                     .Take(debutSlots)
                     .Select(p => p.ChartId))
        {
            ordinal++;
            flags[chartId] = flags.GetValueOrDefault(chartId) | HighlightFlags.FolderDebut;
            details[chartId] = Detail(details, chartId) with { FolderDebutOrdinal = ordinal };
        }
    }

    private static void CaptureFolderLamps(PlayerScoresUpdatedEvent e,
        PlayerScoresUpdatedEvent.ScoreChange[] folderChanges, (ChartType Type, DifficultyLevel Level) folder,
        CaptureData data, int newPassCount, List<PlayerMilestoneWrite> lamps)
    {
        var size = data.FolderSizes.GetValueOrDefault(folder);
        var clears = data.FolderClears.GetValueOrDefault(folder);
        if (size == 0 || clears != size) return;
        var folderName = $"{folder.Type.GetShortHand()}{(int)folder.Level}";
        var newlyCompleted = clears - newPassCount < size;
        if (newlyCompleted)
            lamps.Add(new PlayerMilestoneWrite(MilestoneKind.FolderPassLamp, e.SessionId, e.OccurredAt,
                Detail: folderName));

        var folderBests = data.Charts.Values
            .Where(c => c.Type == folder.Type && c.Level == folder.Level)
            .Select(c => data.Bests.GetValueOrDefault(c.Id))
            .ToArray();
        if (folderBests.Any(b => b?.Score == null || b.IsBroken)) return;

        var minGrade = folderBests.Min(b => b!.Score!.Value.LetterGradeFor(e.Mix));
        var gradeFloorIsNew = newlyCompleted || folderChanges.Any(c =>
            data.Bests[c.ChartId].Score!.Value.LetterGradeFor(e.Mix) == minGrade
            && (c.IsNewPass || c.OldScore == null ||
                PhoenixScore.From(c.OldScore.Value).LetterGradeFor(e.Mix) < minGrade));
        if (gradeFloorIsNew)
            lamps.Add(new PlayerMilestoneWrite(MilestoneKind.FolderGradeLamp, e.SessionId, e.OccurredAt,
                Detail: $"{folderName}|{minGrade.GetName()}"));

        if (folderBests.Any(b => b!.Plate == null)) return;
        var minPlate = folderBests.Min(b => b!.Plate!.Value);
        var plateFloorIsNew = newlyCompleted ||
                              folderChanges.Any(c => data.Bests[c.ChartId].Plate == minPlate);
        if (plateFloorIsNew)
            lamps.Add(new PlayerMilestoneWrite(MilestoneKind.FolderPlateLamp, e.SessionId, e.OccurredAt,
                Detail: $"{folderName}|{minPlate}"));
    }

    private async Task<Dictionary<string, FolderLevelRecord>?> LoadPreviousFolderLevels(
        PlayerScoresUpdatedEvent e, CancellationToken cancellationToken)
    {
        try
        {
            return (await _folderLevels.GetFolderLevels(e.Mix, e.UserId, cancellationToken))
                .ToDictionary(l => l.Folder);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Folder level read failed for user {UserId} ({Mix}) — movements not announced",
                e.UserId, e.Mix);
            return null;
        }
    }

    private async Task SaveFolderLevels(PlayerScoresUpdatedEvent e, IReadOnlyCollection<FolderLevelRecord> levels,
        CancellationToken cancellationToken)
    {
        if (levels.Count == 0) return;
        try
        {
            await _folderLevels.Save(e.UserId, levels, e.OccurredAt, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Folder level write failed for user {UserId} ({Mix}) — {Count} folders skipped",
                e.UserId, e.Mix, levels.Count);
        }

    }

    private async Task<SeasonId?> RunningSeason(MixEnum mix, CancellationToken cancellationToken)
    {
        if (!mix.HasSeasons()) return null;
        var running = await _seasons.GetSeasonAt(_dateTime.Now, cancellationToken);
        return running is { IsSealed: false } ? running.Id : null;
    }

    private async Task SaveSeasonFolderLevels(PlayerScoresUpdatedEvent e,
        IReadOnlyCollection<FolderLevelRecord> touched, CaptureData data, CancellationToken cancellationToken)
    {
        if (touched.Count == 0) return;
        try
        {
            if (await RunningSeason(e.Mix, cancellationToken) is { } season)
            {
                var seasonBests = await _scores.GetBestScores(e.Mix, e.UserId, season, cancellationToken);
                var passed = FolderLevelCalculator.PassedScores(seasonBests);
                var levels = touched
                    .Select(f => FolderLevelCalculator.ComputeOne(e.Mix, f.Type, f.Level, data.Charts.Values, passed))
                    .Where(l => l != null)
                    .Select(l => l!)
                    .ToArray();
                if (levels.Length == 0) return;

                await _folderLevels.Save(e.UserId, levels, e.OccurredAt, season, cancellationToken);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Season folder write failed for user {UserId} ({Mix}) — {Count} folders skipped",
                e.UserId, e.Mix, touched.Count);
        }
    }

    private async Task<IReadOnlyDictionary<Guid, PhoenixScore[]>> GetCohortScores(MixEnum mix, Guid userId,
        ChartType type, DifficultyLevel level, double competitive, CancellationToken cancellationToken)
    {
        return await _cache.GetOrCreateAsync(
            CacheKeys.Viewer(nameof(HighlightCaptureSaga), mix, SeasonId.AllTime, "Cohort", userId, type, (int)level),
            async o =>
            {
                o.AbsoluteExpirationRelativeToNow = TimeSpan.FromHours(1);
                var players = await _playerStats.GetPlayersByCompetitiveRange(mix, type, competitive, .5,
                    cancellationToken);
                return (IReadOnlyDictionary<Guid, PhoenixScore[]>)(await _scores.GetPlayerScores(mix, players, type,
                        level, cancellationToken))
                    .Where(s => s.record.Score != null)
                    .GroupBy(s => s.record.ChartId)
                    .ToDictionary(g => g.Key,
                        g => g.OrderBy(s => s.record.Score).Select(s => s.record.Score!.Value).ToArray());
            }) ?? new Dictionary<Guid, PhoenixScore[]>();
    }
}
