using MassTransit;
using MediatR;
using Microsoft.Extensions.Logging;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Domain.Events;
using ScoreTracker.Identity.Contracts.Events;
using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.PlayerProgress.Contracts.Queries;
using ScoreTracker.PlayerProgress.Contracts.Commands;
using ScoreTracker.PlayerProgress.Contracts.Messages;
using ScoreTracker.PlayerProgress.Domain;

namespace ScoreTracker.PlayerProgress.Application;

internal sealed class PlayerRatingSaga :
    IRequestHandler<GetTop50ForPlayerQuery, IEnumerable<RecordedPhoenixScore>>,
    IRequestHandler<GetTop50CompetitiveQuery, IEnumerable<RecordedPhoenixScore>>,
    IRequestHandler<RecalculateStatsCommand>,
    IRequestHandler<RecalculatePumbilityCommand>,
    IRequestHandler<PlayerRatingSaga.CaptureSessionStats, PlayerRatingSaga.SessionStatsResult>,
    IConsumer<UserCreatedEvent>,
    IConsumer<RecalculateMixRatingsCommand>,
    IConsumer<RollupSeasonStatsCommand>
{
    public sealed record CaptureSessionStats(
        Guid UserId, MixEnum Mix, IReadOnlyList<Guid> ChangedChartIds, Guid? SessionId,
        IReadOnlyList<PlayerScoresUpdatedEvent.ScoreChange>? Changes = null,
        SeasonId Season = default)
        : IRequest<SessionStatsResult>;

    public sealed record SessionStatsResult(
        IReadOnlyList<PlayerMilestoneRecord> Milestones, IReadOnlyList<Guid> ImproverChartIds);

    private sealed record ChartRating(Guid ChartId, ChartType Type, double Rating, PhoenixScore Score, bool IsBroken)
    {
    }

    private sealed record ChartCompetitive(Guid ChartId, ChartType Type, double CompetitiveLevel, PhoenixScore Score)
    {
    }

    private readonly IScoreReader _scores;
    private readonly IPhoenixRecordStatsRepository _recordStats;
    private readonly IChartRepository _charts;
    private readonly IPlayerStatsRepository _stats;
    private readonly IScoreHighlightRepository _highlights;
    private readonly IPlayerMilestoneRepository _milestones;
    private readonly IDateTimeOffsetAccessor _dateTime;
    private readonly IBus _bus;
    private readonly IMediator _mediator;
    private readonly IOfficialPlacementReader _officialBoards;
    private readonly ISeasonReader _seasons;
    private readonly ILogger<PlayerRatingSaga> _logger;

    public PlayerRatingSaga(IScoreReader scores, IPhoenixRecordStatsRepository recordStats,
        IChartRepository charts, IPlayerStatsRepository stats, IScoreHighlightRepository highlights,
        IPlayerMilestoneRepository milestones, IDateTimeOffsetAccessor dateTime, IBus bus, IMediator mediator,
        IOfficialPlacementReader officialBoards, ISeasonReader seasons, ILogger<PlayerRatingSaga> logger)
    {
        _seasons = seasons;
        _officialBoards = officialBoards;
        _logger = logger;
        _scores = scores;
        _recordStats = recordStats;
        _charts = charts;
        _stats = stats;
        _highlights = highlights;
        _milestones = milestones;
        _dateTime = dateTime;
        _bus = bus;
        _mediator = mediator;
    }

    public async Task<SessionStatsResult> Handle(CaptureSessionStats request,
        CancellationToken cancellationToken)
    {
        var result = await RecalculateCore(new RecalculateStatsCommand(request.UserId, request.Mix,
                request.ChangedChartIds, request.SessionId), request.Changes, cancellationToken,
            quiet: !request.Season.IsAllTime, request.Season);
        if (request.Season.IsAllTime)
            await Handle(new RecalculatePumbilityCommand(request.UserId, request.ChangedChartIds.ToArray(),
                request.Mix), cancellationToken);
        return result;
    }

    public async Task<IEnumerable<RecordedPhoenixScore>> Handle(GetTop50ForPlayerQuery request,
        CancellationToken cancellationToken)
    {
        var charts =
            (await _charts.GetCharts(request.Mix, cancellationToken: cancellationToken))
            .ToDictionary(c => c.Id);
        var scoring = ScoringConfiguration.PumbilityScoring(request.Mix, false);

        double Rank(RecordedPhoenixScore s)
        {
            return request.Mix.UsesPhoenix2Pumbility()
                ? scoring.GetScore(charts[s.ChartId].Type, charts[s.ChartId].Level, s.Score!.Value,
                    s.Plate ?? PhoenixPlate.RoughGame, s.IsBroken)
                : scoring.GetScore(charts[s.ChartId].Type, charts[s.ChartId].Level, s.Score!.Value);
        }

        return (await _scores.GetBestScores(request.Mix, request.UserId, cancellationToken))
            .Where(s => charts[s.ChartId].Type != ChartType.CoOp)
            .Where(s => s.Score != null && !s.IsBroken && (request.ChartType == null ||
                                                           charts[s.ChartId].Type == request.ChartType))
            .Select(s => (Score: s, Rank: Rank(s)))
            .Where(x => x.Rank > 0)
            .OrderByDescending(x => x.Rank)
            .Take(request.Count)
            .Select(x => x.Score)
            .ToArray();
    }

    public async Task Handle(RecalculateStatsCommand request, CancellationToken cancellationToken)
    {
        if (request.Mix.UsesLegacyScoring()) return;
        await RecalculateCore(request, null, cancellationToken);
    }

    public async Task<IEnumerable<RecordedPhoenixScore>> Handle(GetTop50CompetitiveQuery request,
        CancellationToken cancellationToken)
    {
        var charts =
            (await _charts.GetCharts(request.Mix, cancellationToken: cancellationToken))
            .ToDictionary(c => c.Id);
        var count = request.ChartType == null ? 100 : 50;
        return (await _scores.GetBestScores(request.Mix, request.UserId, cancellationToken))
            .Where(s => charts[s.ChartId].Type != ChartType.CoOp)
            .Where(s => s.Score != null && !s.IsBroken && (request.ChartType == null ||
                                                           charts[s.ChartId].Type == request.ChartType))
            .OrderByDescending(s =>
                ScoringConfiguration.CalculateFungScore(charts[s.ChartId].Level, s.Score!.Value,
                    charts[s.ChartId].Type))
            .Take(count).ToArray();
    }

    public async Task Handle(RecalculatePumbilityCommand request, CancellationToken cancellationToken)
    {
        var mix = request.Mix;
        if (!mix.HasPumbility()) return;
        var scores = (await _scores.GetPlayerScores(mix, new[] { request.UserId },
            request.chartIds,
            cancellationToken)).ToArray();
        var pumbility = ScoringConfiguration.PumbilityScoring(mix, true);
        var pumbilityPlus = ScoringConfiguration.PumbilityPlus;

        var charts = (await _charts.GetCharts(mix,
                chartIds: request.chartIds,
                cancellationToken: cancellationToken))
            .Where(c => !c.IsGhost)
            .ToDictionary(c => c.Id);

        var ratings = scores.Where(s => charts.ContainsKey(s.ChartId)).Select(s => new PhoenixRecordStats(s.ChartId,
            pumbility.GetScore(charts[s.ChartId], s.Score, s.Plate ?? PhoenixPlate.RoughGame, s.IsBroken),
            pumbilityPlus.GetScore(charts[s.ChartId], s.Score, s.Plate ?? PhoenixPlate.RoughGame, s.IsBroken)));
        await _recordStats.UpdateScoreStats(mix, request.UserId, ratings, cancellationToken);
    }

    public async Task Consume(ConsumeContext<RecalculateMixRatingsCommand> context)
    {
        var mix = context.Message.Mix;
        var userIds = (await _stats.GetUserIdsWithStats(mix, context.CancellationToken)).ToArray();
        var chartIds = (await _charts.GetCharts(mix, cancellationToken: context.CancellationToken))
            .Select(c => c.Id).ToArray();

        var repriced = 0;
        foreach (var userId in userIds)
            try
            {
                await RecalculateCore(new RecalculateStatsCommand(userId, mix), null,
                    context.CancellationToken, quiet: true);
                await Handle(new RecalculatePumbilityCommand(userId, chartIds, mix), context.CancellationToken);
                repriced++;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Re-pricing failed for user {UserId} ({Mix})", userId, mix);
            }

        _logger.LogInformation("Re-priced {Count} of {Total} players on {Mix}", repriced, userIds.Length, mix);
    }

    public async Task Consume(ConsumeContext<RollupSeasonStatsCommand> context)
    {
        var requested = context.Message.Season;
        var open = (await _seasons.GetSeasons(context.CancellationToken))
            .Where(s => !s.IsSealed && (requested == null || s.Id == requested))
            .ToArray();

        foreach (var season in open)
        foreach (var mix in Enum.GetValues<MixEnum>().Where(MixCapabilities.HasSeasons))
        {
            var userIds = await _scores.GetUsersWithRecords(mix, season.Id, context.CancellationToken);
            var rolled = 0;
            foreach (var userId in userIds)
                try
                {
                    await RecalculateCore(new RecalculateStatsCommand(userId, mix), null,
                        context.CancellationToken, quiet: true, season.Id);
                    rolled++;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Season rollup failed for user {UserId} ({Mix}, {Season})", userId, mix,
                        season.Id);
                }

            if (userIds.Count > 0)
                _logger.LogInformation("Rolled up {Count} of {Total} players on {Mix} for {Season}", rolled,
                    userIds.Count, mix, season.Id);
        }
    }

    public async Task Consume(ConsumeContext<UserCreatedEvent> context)
    {
        await _stats.SaveStats(MixEnum.Phoenix, context.Message.UserId,
            new PlayerStatsRecord(context.Message.UserId, 0, 1, 0, 0, 0, 0, 0, 1, 0, 0, 1, 0, 0, 1, 1, 1, 1),
            context.CancellationToken);
    }

    private async Task<SessionStatsResult> RecalculateCore(RecalculateStatsCommand request,
        IReadOnlyList<PlayerScoresUpdatedEvent.ScoreChange>? changes,
        CancellationToken cancellationToken, bool quiet = false, SeasonId season = default)
    {
        var mix = request.Mix;
        var oldStats = season.IsAllTime
            ? await _stats.GetStats(mix, request.UserId, cancellationToken)
            : await _stats.GetStats(mix, request.UserId, season, cancellationToken);
        var hasPumbility = mix.HasPumbility();
        var scoring = hasPumbility ? ScoringConfiguration.PumbilityScoring(mix, true) : null;
        var charts = (season.IsAllTime
                ? await _charts.GetCharts(mix, cancellationToken: cancellationToken)
                : await _charts.GetCharts(mix, season, cancellationToken: cancellationToken))
            .ToDictionary(c => c.Id);
        var recorded = (season.IsAllTime
            ? await _scores.GetBestScores(mix, request.UserId, cancellationToken)
            : await _scores.GetBestScores(mix, request.UserId, season, cancellationToken)).ToArray();

        double Rate(RecordedPhoenixScore s)
        {
            if (scoring == null) return 0;
            return mix.UsesPhoenix2Pumbility()
                ? scoring.GetScore(charts[s.ChartId].Type, charts[s.ChartId].Level, s.Score!.Value,
                    s.Plate ?? PhoenixPlate.RoughGame, s.IsBroken)
                : scoring.GetScore(charts[s.ChartId].Type, charts[s.ChartId].Level, s.Score!.Value);
        }

        var scores = recorded
            .Where(s => s.Score != null)
            .Select(s => new ChartRating(s.ChartId, charts[s.ChartId].Type, Rate(s), s.Score!.Value, s.IsBroken))
            .ToArray();
        var competitiveScores = recorded.Where(s => s.Score != null && !s.IsBroken)
            .Select(s => new ChartCompetitive(s.ChartId, charts[s.ChartId].Type,
                ScoringConfiguration.CalculateFungScore(charts[s.ChartId].Level, s.Score!.Value,
                    charts[s.ChartId].Type),
                s.Score!.Value)).ToArray();

        var pooled = hasPumbility ? scores : Array.Empty<ChartRating>();
        var top50 = pooled
            .Where(s => !s.IsBroken && s.Type != ChartType.CoOp)
            .OrderByDescending(s => s.Rating)
            .Take(50).ToArray();

        var top50Singles = pooled.Where(s => !s.IsBroken && s.Type == PumbilityPools.SinglesOn(mix))
            .OrderByDescending(s => s.Rating)
            .Take(50).ToArray();

        var top50Doubles = pooled.Where(s => !s.IsBroken && s.Type == PumbilityPools.DoublesOn(mix))
            .OrderByDescending(s => s.Rating)
            .Take(50).ToArray();

        var coOps = scores.Where(s => !s.IsBroken && s.Type == ChartType.CoOp)
            .ToArray();
        var competitive =
            AvgOr0(competitiveScores.OrderByDescending(e => e.CompetitiveLevel).Take(100)
                .Select(s => s.CompetitiveLevel).ToArray());
        var singlesType = ChartTypeCategory.Single.TypeOn(mix);
        var doublesType = ChartTypeCategory.Double.TypeOn(mix);
        var competitiveSingles =
            AvgOr0(competitiveScores.Where(s => s.Type == singlesType)
                .OrderByDescending(s => s.CompetitiveLevel)
                .Take(50).Select(s => ScoringConfiguration.CalculateFungScore(charts[s.ChartId].Level, s.Score))
                .ToArray());
        var competitiveDoubles =
            AvgOr0(competitiveScores.Where(s => s.Type == doublesType).OrderByDescending(s => s.CompetitiveLevel)
                .Take(50).Select(s => ScoringConfiguration.CalculateFungScore(charts[s.ChartId].Level, s.Score))
                .ToArray());

        var skillPool = top50;
        var skillRating = top50.Sum(s => s.Rating);

        var newStats = new PlayerStatsRecord(request.UserId,
            (int)scores.Where(s => !s.IsBroken).Sum(s => s.Rating),
            recorded.Any(r => !r.IsBroken) ? recorded.Where(r => !r.IsBroken).Max(r => charts[r.ChartId].Level) : 1,
            recorded.Count(r => !r.IsBroken),
            coOps.Sum(s => s.Rating),
            (int)AverageOrDefault(coOps.Select(s => (int)s.Score), 0),
            skillRating,
            (int)AverageOrDefault(skillPool.Select(s => (int)s.Score), 0),
            AverageOrDefault(skillPool.Select(s => (int)charts[s.ChartId].Level), 1),
            top50Singles.Sum(s => s.Rating),
            (int)AverageOrDefault(top50Singles.Select(s => (int)s.Score), 0),
            AverageOrDefault(top50Singles.Select(s => (int)charts[s.ChartId].Level), 1),
            top50Doubles.Sum(s => s.Rating),
            (int)AverageOrDefault(top50Doubles.Select(s => (int)s.Score), 0),
            AverageOrDefault(top50Doubles.Select(s => (int)charts[s.ChartId].Level), 1),
            competitive,
            competitiveSingles,
            competitiveDoubles,
            TotalPumbility: season.IsAllTime ? 0 : scores.Where(s => !s.IsBroken).Sum(s => s.Rating)
        );

        if (season.IsAllTime)
        {
            if (mix.HasOfficialBoards())
                newStats = await EstimateOfficialRanks(mix, newStats, cancellationToken);
            await _stats.SaveStats(mix, request.UserId, newStats, cancellationToken);
        }
        else
        {
            await _stats.SaveStats(mix, request.UserId, newStats, season, cancellationToken);
        }

        if (quiet) return new SessionStatsResult(Array.Empty<PlayerMilestoneRecord>(), Array.Empty<Guid>());

        var gains = scoring == null
            ? new Dictionary<Guid, double>()
            : PumbilityGains(request, changes, scores, recorded, charts, mix, scoring);
        var improvers = await FlagCompetitiveImprovers(request, oldStats, newStats, competitiveScores, charts,
            gains, cancellationToken);
        var milestones = await CaptureRatingMilestones(request, oldStats, newStats, cancellationToken);
        if (newStats.SkillRating > oldStats.SkillRating || newStats.SinglesRating > oldStats.SinglesRating ||
            newStats.DoublesRating > oldStats.DoublesRating || newStats.ClearCount > oldStats.ClearCount ||
            newStats.CoOpRating > oldStats.CoOpRating)
            await _bus.Publish(new PlayerRatingsImprovedEvent(request.UserId, oldStats.SkillRating,
                    oldStats.SinglesRating, oldStats.DoublesRating, newStats.SkillRating, newStats.SinglesRating,
                    newStats.DoublesRating, oldStats.CompetitiveLevel, newStats.CompetitiveLevel,
                    oldStats.SinglesCompetitiveLevel, newStats.SinglesCompetitiveLevel,
                    oldStats.DoublesCompetitiveLevel,
                    newStats.DoublesCompetitiveLevel, coOps.Sum(s => s.Rating), recorded.Count(r => !r.IsBroken),
                    mix, request.SessionId),
                cancellationToken);
        await _bus.Publish(new PlayerStatsUpdatedEvent(request.UserId, newStats, mix),
            cancellationToken);
        await _mediator.Publish(new PlayerStatsUpdatedEvent(request.UserId, newStats, mix),
            cancellationToken);
        return new SessionStatsResult(milestones, improvers);
    }

    private void AddRankGain(List<PlayerMilestoneWrite> milestones, RecalculateStatsCommand request,
        MilestoneKind kind, int? oldRank, int? newRank, string boardName)
    {
        if (newRank == null) return;
        if (oldRank != null && newRank >= oldRank) return;
        milestones.Add(new PlayerMilestoneWrite(kind, request.SessionId, _dateTime.Now,
            oldRank, newRank.Value, Detail: boardName));
    }

    private async Task<PlayerStatsRecord> EstimateOfficialRanks(MixEnum mix, PlayerStatsRecord stats,
        CancellationToken cancellationToken)
    {
        try
        {
            var combined = await _officialBoards.GetPumbilityBoard(mix, OfficialPumbilityBoardNames.Combined,
                cancellationToken);
            if (combined == null) return stats;

            int? RankOn(OfficialBoardReading? board, double pool)
            {
                if (board == null) return null;
                var value = (decimal)pool;
                return board.IsRanked(value) ? board.PlaceFor(value) : null;
            }

            var singles = mix == MixEnum.Phoenix2
                ? await _officialBoards.GetPumbilityBoard(mix, OfficialPumbilityBoardNames.Singles, cancellationToken)
                : null;
            var doubles = mix == MixEnum.Phoenix2
                ? await _officialBoards.GetPumbilityBoard(mix, OfficialPumbilityBoardNames.Doubles, cancellationToken)
                : null;

            return stats with
            {
                EstimatedPumbilityRank = RankOn(combined, stats.SkillRating),
                EstimatedSinglesPumbilityRank = RankOn(singles, stats.SinglesRating),
                EstimatedDoublesPumbilityRank = RankOn(doubles, stats.DoublesRating),
                PumbilityBoardAsOf = combined.AsOf
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Official PUMBILITY board read failed ({Mix}) — ranks left unchanged", mix);
            return stats;
        }
    }

    private double AverageOrDefault(IEnumerable<int> values, double def)
    {
        var enumerable = values as int[] ?? values.ToArray();
        return enumerable.Length > 0 ? enumerable.Average() : def;
    }

    private static double AvgOr0(double[] charts)
    {
        return charts.Length > 0 ? charts.Average() : 0;
    }

    private async Task<IReadOnlyList<PlayerMilestoneRecord>> CaptureRatingMilestones(
        RecalculateStatsCommand request, PlayerStatsRecord oldStats, PlayerStatsRecord newStats,
        CancellationToken cancellationToken)
    {
        var milestones = new List<PlayerMilestoneWrite>();
        var pumbilityBefore = await IsPumbilityDebut(request, cancellationToken)
            ? oldStats with { SkillRating = 0, SinglesRating = 0, DoublesRating = 0 }
            : oldStats;
        if (newStats.SkillRating > pumbilityBefore.SkillRating)
            milestones.Add(new PlayerMilestoneWrite(MilestoneKind.PumbilityGain, request.SessionId, _dateTime.Now,
                pumbilityBefore.SkillRating, newStats.SkillRating));
        if (request.Mix.UsesPhoenix2Pumbility())
        {
            if (newStats.SinglesRating > pumbilityBefore.SinglesRating)
                milestones.Add(new PlayerMilestoneWrite(MilestoneKind.SinglesPumbilityGain, request.SessionId,
                    _dateTime.Now, pumbilityBefore.SinglesRating, newStats.SinglesRating));
            if (newStats.DoublesRating > pumbilityBefore.DoublesRating)
                milestones.Add(new PlayerMilestoneWrite(MilestoneKind.DoublesPumbilityGain, request.SessionId,
                    _dateTime.Now, pumbilityBefore.DoublesRating, newStats.DoublesRating));
        }

        AddRankGain(milestones, request, MilestoneKind.OfficialPumbilityRank,
            oldStats.EstimatedPumbilityRank, newStats.EstimatedPumbilityRank,
            OfficialPumbilityBoardNames.Combined);
        if (request.Mix == MixEnum.Phoenix2)
        {
            AddRankGain(milestones, request, MilestoneKind.OfficialPumbilityRank,
                oldStats.EstimatedSinglesPumbilityRank, newStats.EstimatedSinglesPumbilityRank,
                OfficialPumbilityBoardNames.Singles);
            AddRankGain(milestones, request, MilestoneKind.OfficialPumbilityRank,
                oldStats.EstimatedDoublesPumbilityRank, newStats.EstimatedDoublesPumbilityRank,
                OfficialPumbilityBoardNames.Doubles);
        }

        if (CompetitiveGained(oldStats.SinglesCompetitiveLevel, newStats.SinglesCompetitiveLevel))
            milestones.Add(new PlayerMilestoneWrite(MilestoneKind.SinglesCompetitiveGain, request.SessionId,
                _dateTime.Now, oldStats.SinglesCompetitiveLevel, newStats.SinglesCompetitiveLevel));
        if (CompetitiveGained(oldStats.DoublesCompetitiveLevel, newStats.DoublesCompetitiveLevel))
            milestones.Add(new PlayerMilestoneWrite(MilestoneKind.DoublesCompetitiveGain, request.SessionId,
                _dateTime.Now, oldStats.DoublesCompetitiveLevel, newStats.DoublesCompetitiveLevel));

        if (milestones.Count > 0)
            await _milestones.Append(request.Mix, request.UserId, milestones, cancellationToken);
        return milestones
            .Select(m => new PlayerMilestoneRecord(m.Kind, m.SessionId, m.OccurredAt, m.OldValue, m.NewValue,
                m.Title, m.Detail))
            .ToArray();
    }

    private async Task<bool> IsPumbilityDebut(RecalculateStatsCommand request, CancellationToken cancellationToken)
    {
        return request.Mix.HasPumbility() && !request.Mix.HasOfficialSite() &&
               !await _milestones.HasMilestone(request.Mix, request.UserId, MilestoneKind.PumbilityGain,
                   cancellationToken);
    }

    private static bool CompetitiveGained(double oldLevel, double newLevel)
    {
        return newLevel - oldLevel >= 0.01;
    }

    private async Task<IReadOnlyList<Guid>> FlagCompetitiveImprovers(RecalculateStatsCommand request,
        PlayerStatsRecord oldStats, PlayerStatsRecord newStats, ChartCompetitive[] competitiveScores,
        Dictionary<Guid, Chart> charts, IReadOnlyDictionary<Guid, double> gains,
        CancellationToken cancellationToken)
    {
        if (request.ChangedChartIds == null || request.SessionId == null) return Array.Empty<Guid>();
        var changed = request.ChangedChartIds.ToHashSet();
        var improvers = new HashSet<Guid>();
        var baselines = new Dictionary<Guid, double>();
        foreach (var (type, oldLevel, improved) in new[]
                 {
                     (ChartTypeCategory.Single.TypeOn(request.Mix), oldStats.SinglesCompetitiveLevel,
                         newStats.SinglesCompetitiveLevel > oldStats.SinglesCompetitiveLevel),
                     (ChartTypeCategory.Double.TypeOn(request.Mix), oldStats.DoublesCompetitiveLevel,
                         newStats.DoublesCompetitiveLevel > oldStats.DoublesCompetitiveLevel)
                 })
        {
            if (!improved) continue;
            foreach (var s in competitiveScores.Where(s =>
                         s.Type == type && changed.Contains(s.ChartId) && s.CompetitiveLevel >= oldLevel))
            {
                improvers.Add(s.ChartId);
                baselines[s.ChartId] = oldLevel;
            }
        }

        var writes = improvers.Select(chartId => new ScoreHighlightWrite(chartId, request.SessionId,
                _dateTime.Now, HighlightFlags.CompetitiveImprover, charts[chartId].Level, null,
                new HighlightDetail(CompetitiveBaseline: baselines[chartId],
                    PumbilityGain: gains.GetValueOrDefault(chartId) is var g && g > 0 ? g : null)))
            .Concat(gains.Where(g => !improvers.Contains(g.Key))
                .Select(g => new ScoreHighlightWrite(g.Key, request.SessionId, _dateTime.Now,
                    HighlightFlags.None, charts[g.Key].Level, null,
                    new HighlightDetail(PumbilityGain: g.Value))))
            .ToArray();

        if (writes.Length > 0)
            await _highlights.UpsertFlags(request.Mix, request.UserId, writes, cancellationToken);
        return improvers.ToArray();
    }

    private static IReadOnlyDictionary<Guid, double> PumbilityGains(RecalculateStatsCommand request,
        IReadOnlyList<PlayerScoresUpdatedEvent.ScoreChange>? changes, ChartRating[] scores,
        RecordedPhoenixScore[] recorded, Dictionary<Guid, Chart> charts, MixEnum mix,
        ScoringConfiguration scoring)
    {
        if (changes == null || changes.Count == 0 || request.SessionId == null)
            return new Dictionary<Guid, double>();

        var prior = changes.GroupBy(c => c.ChartId)
            .ToDictionary(g => g.Key, g => g.Any(c => c.IsNewPass)
                ? null
                : g.Select(c => c.OldScore).Max());
        var bests = recorded.ToDictionary(r => r.ChartId);

        double PriceAt(Guid chartId, int score)
        {
            var chart = charts[chartId];
            if (!mix.UsesPhoenix2Pumbility())
                return scoring.GetScore(chart.Type, chart.Level, PhoenixScore.From(score));

            var plate = bests.TryGetValue(chartId, out var best) ? best.Plate : null;
            return scoring.GetScore(chart.Type, chart.Level, PhoenixScore.From(score),
                plate ?? PhoenixPlate.RoughGame, false);
        }

        var priced = scores
            .Where(s => !s.IsBroken && s.Type != ChartType.CoOp)
            .Select(s => new PumbilityAttribution.Priced(s.ChartId,
                !prior.TryGetValue(s.ChartId, out var old) ? s.Rating
                : old == null ? null
                : PriceAt(s.ChartId, old.Value),
                s.Rating))
            .ToArray();

        return PumbilityAttribution.GainsPerChart(priced, 50);
    }
}
