using ScoreTracker.Domain.Services;
using MediatR;
using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.PlayerProgress.Contracts.Commands;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.ChartIntelligence.Contracts;
using ScoreTracker.ChartIntelligence.Contracts.Queries;
using ScoreTracker.PlayerProgress.Contracts.Queries;
using ScoreTracker.Identity.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Domain.Models.Titles;
using ScoreTracker.Domain.Models.Titles.Phoenix;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.PlayerProgress.Domain;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.PlayerProgress.Contracts.Queries;

namespace ScoreTracker.PlayerProgress.Application
{
    internal sealed class
        RecommendedChartsSaga : IRequestHandler<GetRecommendedChartsQuery, IEnumerable<ChartRecommendation>>,
            IRequestHandler<SubmitFeedbackCommand>
    {
        private readonly IMediator _mediator;
        private readonly ICurrentUserAccessor _currentUser;
        private readonly IFeedbackRepository _feedback;
        private readonly IPlayerStatsReader _stats;
        private readonly IScoreReader _scores;
        private readonly IWeeklyTournamentRepository _weeklyTournament;
        private readonly IChartListRepository _chartList;
        private readonly IDateTimeOffsetAccessor _dateTime;
        private readonly IRandomNumberGenerator _random;
        private readonly IScoreHighlightRepository _highlights;
        private readonly IPeerStandingReader _peers;
        private readonly IHardmodeChartReader _hardmodeCharts;

        public RecommendedChartsSaga(IMediator mediator, ICurrentUserAccessor currentUser, IFeedbackRepository feedback,
            IPlayerStatsReader stats, IScoreReader scores,
            IWeeklyTournamentRepository weeklyTournament, IChartListRepository chartList,
            IDateTimeOffsetAccessor dateTime, IRandomNumberGenerator random, IScoreHighlightRepository highlights,
            IPeerStandingReader peers, IHardmodeChartReader hardmodeCharts)
        {
            _peers = peers;
            _hardmodeCharts = hardmodeCharts;
            _mediator = mediator;
            _currentUser = currentUser;
            _feedback = feedback;
            _stats = stats;
            _scores = scores;
            _weeklyTournament = weeklyTournament;
            _chartList = chartList;
            _dateTime = dateTime;
            _random = random;
            _highlights = highlights;
        }

        public async Task<IEnumerable<ChartRecommendation>> Handle(GetRecommendedChartsQuery request,
            CancellationToken cancellationToken)
        {
            var mix = request.Mix;
            var chartType = request.ChartType?.Category().TypeOn(mix);

            bool Include(RecommendationCategory category)
            {
                return request.Categories == null || request.Categories.Contains(category);
            }

            var playerStats = await _stats.GetStats(mix, _currentUser.User.Id, cancellationToken);
            var competitiveLevel = (int)Math.Round(playerStats
                .CompetitiveLevel);
            if (!DifficultyLevel.IsValid(competitiveLevel) || competitiveLevel < 10) competitiveLevel = 10;
            var titles = Include(RecommendationCategory.PushLevel) || Include(RecommendationCategory.SkillTitles)
                ? (await _mediator.Send(new GetTitleProgressQuery(mix), cancellationToken)).ToArray()
                : Array.Empty<TitleProgress>();
            var scores = (await _scores.GetBestScores(mix, _currentUser.User.Id, cancellationToken))
                .ToArray();
            var feedback = (await _feedback.GetFeedback(_currentUser.User.Id, cancellationToken))
                .Where(f => f.ShouldHide)
                .GroupBy(u => u.SuggestionCategory.ToString()).ToDictionary(g => g.Key,
                    g => (ISet<Guid>)g.Select(i => i.ChartId).Distinct().ToHashSet());
            var charts =
                (await _mediator.Send(new GetChartsQuery(mix), cancellationToken)).ToDictionary(c => c.Id);
            var window = request.LevelWindow == null
                ? null
                : await BuildLevelWindow(mix, request.LevelWindow, competitiveLevel, cancellationToken);

            var hardmodeOnly = request.HardmodeOnly
                ? (await _hardmodeCharts.GetQualifyingCharts(mix, cancellationToken))
                    .Select(c => c.ChartId).ToHashSet()
                : null;
            Func<Chart, bool>? onHardmodeList = hardmodeOnly == null ? null : c => hardmodeOnly.Contains(c.Id);

            var hotStreak = request.Categories?.Contains(RecommendationCategory.HotStreak) == true;
            var picksUnplayedCharts = hotStreak || Include(RecommendationCategory.PushLevel) ||
                                      Include(RecommendationCategory.FillScores) ||
                                      Include(RecommendationCategory.PushPumbility);
            var closed = picksUnplayedCharts
                ? await GetChartsClosedWithoutRiseLink(scores, charts, cancellationToken)
                : new HashSet<Guid>();
            Func<Chart, bool>? eligible = closed.Count == 0
                ? onHardmodeList
                : c => !closed.Contains(c.Id) && (onHardmodeList == null || onHardmodeList(c));

            var result = Enumerable.Empty<ChartRecommendation>();
            if (Include(RecommendationCategory.PushLevel))
                result = result.Concat(await GetPushLevels(mix, feedback, cancellationToken, titles, scores,
                    chartType, charts, closed));
            if (Include(RecommendationCategory.WeeklyCharts))
                result = result.Concat(await GetWeeklyCharts(mix, cancellationToken,
                    playerStats.SinglesCompetitiveLevel,
                    playerStats.DoublesCompetitiveLevel, request.LevelOffset, feedback, chartType, charts));
            if (Include(RecommendationCategory.FillScores))
                result = result.Concat(await GetPassFills(mix, feedback, cancellationToken, competitiveLevel, scores,
                    chartType, request.LevelOffset, charts, window, eligible));
            if (Include(RecommendationCategory.SkillTitles))
                result = result.Concat(
                    await GetSkillTitleCharts(mix, feedback, cancellationToken, titles, chartType, charts));
            if (Include(RecommendationCategory.RevisitOldScores))
                result = result.Concat(await GetOldScores(mix, cancellationToken, competitiveLevel, scores, feedback,
                    chartType, request.LevelOffset, charts, window, eligible));
            if (Include(RecommendationCategory.PushPGs))
                result = result.Concat(
                    await GetPGPushes(mix, feedback, cancellationToken, scores, chartType, charts, window,
                        eligible));
            if (Include(RecommendationCategory.ImproveTop50))
                result = result.Concat(
                    await GetRandomFromTop50Charts(mix, feedback, chartType, cancellationToken, charts,
                        window, eligible));
            if (Include(RecommendationCategory.PushPumbility))
                result = result.Concat(
                    await GetPumbilityPushes(mix, feedback, chartType, cancellationToken, charts, window,
                        eligible));
            if (hotStreak)
                result = result.Concat(await GetHotStreakCharts(mix, feedback, chartType, charts,
                    request.HotStreak ?? new HotStreakOptions(), scores, closed, cancellationToken));
            if (request.Categories?.Contains(RecommendationCategory.ToDo) == true)
                result = result.Concat(await GetToDoCharts(chartType, scores, charts, window, onHardmodeList,
                    request.IncludePassed, cancellationToken));
            if (hardmodeOnly != null) result = result.Where(r => hardmodeOnly.Contains(r.ChartId));
            return result.ToArray();
        }

        private async Task<IReadOnlySet<Guid>> GetChartsClosedWithoutRiseLink(RecordedPhoenixScore[] scores,
            IDictionary<Guid, Chart> charts, CancellationToken cancellationToken)
        {
            var scored = scores.Select(s => s.ChartId).ToHashSet();
            var closed = charts.Values.Where(c => RiseLink.LeavesOut(c, scored.Contains(c.Id)))
                .Select(c => c.Id).ToHashSet();
            if (closed.Count == 0) return closed;

            var settings = await _mediator.Send(new GetUserUiSettingsQuery(_currentUser.User.Id), cancellationToken);
            settings.TryGetValue(RiseLink.SettingKey, out var saved);
            return RiseLink.IsLinked(RiseLink.Choice(saved), scores, charts) ? new HashSet<Guid>() : closed;
        }

        private const int ToDoShown = 12;

        private async Task<IEnumerable<ChartRecommendation>> GetToDoCharts(ChartType? chartType,
            RecordedPhoenixScore[] scores, IDictionary<Guid, Chart> charts, Func<Chart, bool>? window,
            Func<Chart, bool>? eligible, bool includePassed, CancellationToken cancellationToken)
        {
            var passed = scores.Where(s => !s.IsBroken).Select(s => s.ChartId).ToHashSet();
            var pool = (await _chartList.GetSavedChartsByUser(_currentUser.User.Id, cancellationToken))
                .Where(s => s.ListType == ChartListType.ToDo)
                .Select(s => s.ChartId)
                .Distinct()
                .Where(charts.ContainsKey)
                .Select(id => charts[id])
                .Where(c => includePassed || !passed.Contains(c.Id))
                .Where(c => chartType == null || c.Type == chartType)
                .Where(c => window == null || window(c))
                .Where(c => eligible == null || eligible(c))
                .ToArray();
            return pool
                .OrderBy(c => passed.Contains(c.Id))
                .ThenBy(_ => _random.Next(int.MaxValue))
                .Take(ToDoShown)
                .OrderBy(c => passed.Contains(c.Id))
                .ThenByDescending(c => (int)c.Level)
                .ThenBy(c => c.Song.Name.ToString(), StringComparer.OrdinalIgnoreCase)
                .ThenBy(c => c.Type)
                .Select(c => new ChartRecommendation(RecommendationCategories.ToDo, c.Id,
                    "Charts from your To Do list.", DrawnFromMore: pool.Length > ToDoShown));
        }

        private async Task<IEnumerable<ChartRecommendation>> GetHotStreakCharts(MixEnum mix,
            IDictionary<string, ISet<Guid>> ignoredChartIds, ChartType? chartType,
            IDictionary<Guid, Chart> charts, HotStreakOptions options, RecordedPhoenixScore[] scores,
            IReadOnlySet<Guid> closed, CancellationToken cancellationToken)
        {
            var skipped = ignoredChartIds.TryGetValue(RecommendationCategories.HotStreak, out var s)
                ? s
                : new HashSet<Guid>();

            async Task<(Guid ChartId, DateTimeOffset OccurredAt, double? Ranking)[]> ApplyBar(
                IReadOnlyList<(Guid ChartId, DateTimeOffset OccurredAt)> candidates)
            {
                if (!candidates.Any())
                    return Array.Empty<(Guid, DateTimeOffset, double?)>();
                var standings = options.PeerPercentile > 0
                    ? await _peers.GetStandings(_currentUser.User.Id, mix,
                        candidates.Select(c => c.ChartId).Distinct().ToArray(),
                        cancellationToken: cancellationToken)
                    : null;
                if (standings is { Count: 0 }) standings = null;
                var bar = options.PeerPercentile / 100.0;
                return candidates
                    .Select(c => (c.ChartId, c.OccurredAt,
                        Ranking: standings != null && standings.TryGetValue(c.ChartId, out var s)
                            ? s.HasCohort ? s.Percentile : 1.0
                            : (double?)null))
                    .Where(t => standings == null || (t.Ranking != null && t.Ranking >= bar))
                    .OrderByDescending(t => t.OccurredAt)
                    .ThenByDescending(t => t.Ranking ?? 0)
                    .ToArray();
            }

            var since = options.LookbackDays == null
                ? (DateTimeOffset?)null
                : _dateTime.Now.AddDays(-options.LookbackDays.Value);
            var flagged = await _highlights.GetNewestHighlights(mix, _currentUser.User.Id,
                HighlightFlags.CompetitiveImprover, since, HotStreakPolicy.SeedScanCap, cancellationToken);

            var seeds = await ApplyBar(flagged
                .Where(h => charts.TryGetValue(h.ChartId, out var chart)
                            && (chartType == null || chart.Type == chartType))
                .GroupBy(h => h.ChartId)
                .Select(g => (g.First().ChartId, g.First().OccurredAt))
                .ToArray());

            var usedFallback = false;
            if (!seeds.Any())
            {
                usedFallback = true;
                var pool = new List<RecordedPhoenixScore>();
                foreach (var type in PumbilityPools.TypesOn(mix))
                {
                    if (chartType != null && chartType != type) continue;
                    pool.AddRange((await _mediator.Send(
                            new GetTop50CompetitiveQuery(_currentUser.User.Id, type, mix), cancellationToken))
                        .Where(p => charts.ContainsKey(p.ChartId)));
                }

                seeds = await ApplyBar(pool
                    .GroupBy(p => p.ChartId)
                    .Select(g => g.First())
                    .OrderByDescending(p => p.RecordedDate)
                    .Take(HotStreakPolicy.SeedScanCap)
                    .Select(p => (p.ChartId, p.RecordedDate))
                    .ToArray());
            }

            if (!seeds.Any()) return Array.Empty<ChartRecommendation>();

            var floors = await GetPushFloors(mix, chartType, charts, cancellationToken);

            var outdated = options.IncludeOutdatedScores
                ? ScoreAgePolicy.AgeOutlierWeights(
                        scores.Where(r => r is { Score: not null, IsBroken: false })
                            .Select(r => (r.ChartId, r.RecordedDate)), _dateTime.Now)
                    .Where(kv => kv.Value < 1.0).Select(kv => kv.Key).ToHashSet()
                : new HashSet<Guid>();
            var myScores = scores.ToDictionary(r => r.ChartId);

            bool Unexplored(Guid id)
            {
                return !myScores.TryGetValue(id, out var score) || score.Score == null || score.IsBroken ||
                       outdated.Contains(id);
            }

            var claimed = new HashSet<Guid>(seeds.Select(s => s.ChartId));
            var result = new List<ChartRecommendation>();
            var seedsUsed = 0;
            foreach (var seed in seeds)
            {
                if (seedsUsed >= HotStreakPolicy.MaxSeeds) break;
                var similar = await _mediator.Send(new GetSimilarChartsQuery(seed.ChartId, mix), cancellationToken);
                var targets = similar
                    .Where(e => e.Score >= ChartSimilarityRecord.MatchFloor)
                    .Where(e => charts.TryGetValue(e.ChartId, out var chart)
                                && (chartType == null || chart.Type == chartType)
                                && floors.TryGetValue(chart.Type, out var floor) && (int)chart.Level >= floor)
                    .Where(e => !skipped.Contains(e.ChartId) && !claimed.Contains(e.ChartId) &&
                                !closed.Contains(e.ChartId) && Unexplored(e.ChartId))
                    .Take(HotStreakPolicy.TargetsPerSeed)
                    .ToArray();
                if (!targets.Any()) continue;
                seedsUsed++;
                foreach (var target in targets)
                {
                    claimed.Add(target.ChartId);
                    result.Add(new ChartRecommendation(RecommendationCategories.HotStreak, target.ChartId,
                        "More charts like your recent standout plays",
                        SeedChartId: seed.ChartId, SeedPeerRanking: seed.Ranking,
                        SeedIsFallback: usedFallback));
                }
            }

            return result;
        }

        private async Task<IReadOnlyDictionary<ChartType, int>> GetPushFloors(MixEnum mix, ChartType? chartType,
            IDictionary<Guid, Chart> charts, CancellationToken cancellationToken)
        {
            var pumbilityPool = (await _mediator.Send(
                    new GetTop50ForPlayerQuery(_currentUser.User.Id, null, 50, mix), cancellationToken))
                .Where(p => charts.ContainsKey(p.ChartId))
                .ToArray();

            var floors = new Dictionary<ChartType, int>();
            foreach (var type in PumbilityPools.TypesOn(mix))
            {
                if (chartType != null && chartType != type) continue;
                var competitive = (await _mediator.Send(
                        new GetTop50CompetitiveQuery(_currentUser.User.Id, type, mix), cancellationToken))
                    .Where(p => charts.ContainsKey(p.ChartId));
                var poolLevels = competitive
                    .Concat(pumbilityPool.Where(p => charts[p.ChartId].Type == type))
                    .Select(p => p.ChartId).Distinct()
                    .Select(id => (int)charts[id].Level)
                    .ToArray();
                floors[type] = HotStreakPolicy.PushFloor(poolLevels);
            }

            return floors;
        }

        private async Task<Func<Chart, bool>> BuildLevelWindow(MixEnum mix, RecommendationLevelWindow window,
            int competitiveLevel, CancellationToken cancellationToken)
        {
            var (min, max) = window.Mode == RecommendationLevelMode.Dynamic
                ? (competitiveLevel - window.SpreadBelow, competitiveLevel + window.SpreadAbove)
                : (window.MinLevel, window.MaxLevel);
            if (window.Basis != RecommendationLevelBasis.ScoringLevel)
                return c => (int)c.Level >= min && (int)c.Level <= max;

            var scoringLevels = await _mediator.Send(new GetChartScoringLevelsQuery(mix), cancellationToken);
            return c =>
            {
                var level = scoringLevels.TryGetValue(c.Id, out var scoring)
                    ? (int)Math.Round(scoring)
                    : (int)c.Level;
                return level >= min && level <= max;
            };
        }

        private sealed record OrderedTitle(TitleProgress t, int i)
        {
        }

        private ISet<DifficultyLevel> BuildRange(int min, int max, int offset)
        {
            var result = new List<DifficultyLevel>();
            for (var i = min; i < max; i++)
                if (DifficultyLevel.IsValid(i + offset))
                    result.Add(i + offset);

            return result.ToHashSet();
        }

        private async Task<IEnumerable<ChartRecommendation>> GetWeeklyCharts(MixEnum mix,
            CancellationToken cancellationToken,
            double singlesCompetitive, double doublesCompetitive, int levelOffset,
            IDictionary<string, ISet<Guid>> ignoredChartIds,
            ChartType? chartType, IDictionary<Guid, Chart> charts)
        {
            var skipped = ignoredChartIds.TryGetValue(RecommendationCategories.WeeklyCharts, out var r)
                ? r
                : new HashSet<Guid>();
            var allCharts = await _weeklyTournament.GetWeeklyCharts(mix, cancellationToken);
            var weeklyCharts = WeeklyChartSuggestionPolicy.GetSuggestedCharts(allCharts
                    .Where(c => !skipped.Contains(c.ChartId) && charts.ContainsKey(c.ChartId))
                    .Select(c => charts[c.ChartId]), doublesCompetitive,
                singlesCompetitive).ToArray();
            if (chartType != null)
                weeklyCharts = weeklyCharts.Where(w => w.Type == chartType).Distinct().ToArray();

            return weeklyCharts.OrderByDescending(c => c.Level)
                .Select(c =>
                    new ChartRecommendation(RecommendationCategories.WeeklyCharts, c.Id,
                        "Randomized Rotating Weekly Charts With Leaderboards!"));
        }

        private async Task<IEnumerable<ChartRecommendation>> GetOldScores(MixEnum mix,
            CancellationToken cancellationToken,
            DifficultyLevel competitiveLevel, RecordedPhoenixScore[] scores,
            IDictionary<string, ISet<Guid>> ignoredChartIds, ChartType? chartType, int levelOffset,
            IDictionary<Guid, Chart> charts, Func<Chart, bool>? window, Func<Chart, bool>? eligible)
        {
            var toFind = window == null
                ? BuildRange(competitiveLevel - 2, competitiveLevel, levelOffset)
                : charts.Values.Where(window).Select(c => (int)c.Level).Distinct()
                    .Where(DifficultyLevel.IsValid).Select(DifficultyLevel.From).ToHashSet();

            var doubles = ChartTypeCategory.Double.TypeOn(mix);
            var tierLists = new Dictionary<Guid, TierListCategory>();
            foreach (var level in toFind)
            {
                if (chartType is null or ChartType.Single)
                {
                    var mySinglesRating = await _mediator.Send(
                        new GetMyRelativeTierListQuery(ChartType.Single, level, Mix: mix),
                        cancellationToken);
                    foreach (var rating in mySinglesRating) tierLists[rating.ChartId] = rating.Category;
                }

                if (chartType == null || chartType == doubles)
                {
                    var myDoublesRating = await _mediator.Send(
                        new GetMyRelativeTierListQuery(doubles, level, Mix: mix),
                        cancellationToken);
                    foreach (var rating in myDoublesRating) tierLists[rating.ChartId] = rating.Category;
                }
            }

            var chartIds =
                charts.Values
                    .Where(c => window?.Invoke(c) ?? (c.Level >= competitiveLevel - 2 && c.Level <= competitiveLevel))
                    .Where(c => eligible == null || eligible(c))
                    .Select(c => c.Id)
                    .Distinct()
                    .ToHashSet();

            var cutoff = _dateTime.Now - TimeSpan.FromDays(30);
            var random = _random;
            var now = _dateTime.Now;

            var skipped = ignoredChartIds.TryGetValue(RecommendationCategories.RevisitOldScores, out var r)
                ? r
                : new HashSet<Guid>();
            return scores.Where(r => tierLists.ContainsKey(r.ChartId) &&
                                     tierLists[r.ChartId] is TierListCategory.Underrated or TierListCategory.VeryHard &&
                                     chartIds.Contains(r.ChartId) && !skipped.Contains(r.ChartId) &&
                                     r.RecordedDate <= cutoff)
                .OrderBy(r => r.RecordedDate)
                .Take(30)
                .OrderBy(r => random.Next(100))
                .Take(6)
                .Select(r => new ChartRecommendation(RecommendationCategories.RevisitOldScores, r.ChartId,
                    "Your oldest scores that appear to be needing an update",
                    (now - r.RecordedDate).TotalDays.ToString("0") + " Days Old"));
        }


        private async Task<IEnumerable<ChartRecommendation>> GetRandomFromTop50Charts(MixEnum mix,
            IDictionary<string, ISet<Guid>> ignoredChartIds, ChartType? chartType,
            CancellationToken cancellationToken, IDictionary<Guid, Chart> charts, Func<Chart, bool>? window,
            Func<Chart, bool>? eligible)
        {
            var skipped = ignoredChartIds.TryGetValue(RecommendationCategories.ImproveTop50, out var r)
                ? r
                : new HashSet<Guid>();
            var random = _random;
            var doubles = ChartTypeCategory.Double.TypeOn(mix);
            var result = Array.Empty<RecordedPhoenixScore>().AsEnumerable();

            if (chartType is null or ChartType.Single)
                result = result.Concat((await _mediator.Send(
                        new GetTop50CompetitiveQuery(_currentUser.User.Id, ChartType.Single, mix),
                        cancellationToken)).Where(c => c.Score != null && c.Score < 1000000)
                    .Where(c => !skipped.Contains(c.ChartId))
                    .Where(c => window == null || (charts.TryGetValue(c.ChartId, out var chart) && window(chart)))
                    .Where(c => eligible == null || (charts.TryGetValue(c.ChartId, out var e) && eligible(e)))
                    .OrderBy(c => random.Next(int.MaxValue))
                    .Take(chartType == ChartType.Single ? 6 : 3));

            if (chartType == null || chartType == doubles)
                result = result.Concat((await _mediator.Send(
                        new GetTop50CompetitiveQuery(_currentUser.User.Id, doubles, mix),
                        cancellationToken)).Where(c => c.Score != null && c.Score < 1000000)
                    .Where(c => !skipped.Contains(c.ChartId))
                    .Where(c => window == null || (charts.TryGetValue(c.ChartId, out var chart) && window(chart)))
                    .Where(c => eligible == null || (charts.TryGetValue(c.ChartId, out var e) && eligible(e)))
                    .OrderBy(c => random.Next(int.MaxValue))
                    .Take(chartType == doubles ? 6 : 3));
            return result
                .Select(c => new ChartRecommendation(RecommendationCategories.ImproveTop50, c.ChartId,
                    "These are randomly pulled from your best 100 charts based on competitive score. Push that score!"));
        }

        private const int PumbilityPushDrawPool = 50;

        private const int PumbilityPushShown = 12;

        private async Task<IEnumerable<ChartRecommendation>> GetPumbilityPushes(MixEnum mix,
            IDictionary<string, ISet<Guid>> ignoredChartIds, ChartType? chartType,
            CancellationToken cancellationToken, IDictionary<Guid, Chart> charts, Func<Chart, bool>? window,
            Func<Chart, bool>? eligible)
        {
            var skipped = ignoredChartIds.TryGetValue(RecommendationCategories.PushPumbility, out var s)
                ? s
                : new HashSet<Guid>();

            var projection =
                await _mediator.Send(new ProjectPumbilityGainsQuery(_currentUser.User.Id, mix), cancellationToken);

            var pool = projection.ProjectedGains
                .Where(kv => kv.Value > 0 && charts.ContainsKey(kv.Key) && !skipped.Contains(kv.Key))
                .Where(kv => chartType == null || charts[kv.Key].Type == chartType)
                .Where(kv => window == null || window(charts[kv.Key]))
                .Where(kv => eligible == null || eligible(charts[kv.Key]))
                .OrderByDescending(kv => kv.Value)
                .Take(PumbilityPushDrawPool)
                .ToArray();
            var random = _random;
            return pool
                .OrderBy(_ => random.Next(int.MaxValue))
                .Take(PumbilityPushShown)
                .OrderByDescending(kv => kv.Value)
                .Select(kv => new ChartRecommendation(RecommendationCategories.PushPumbility, kv.Key,
                    "The biggest Pumbility gains available to you right now",
                    "+" + Math.Floor(kv.Value).ToString("N0")));
        }

        private async Task<IEnumerable<ChartRecommendation>> GetSkillTitleCharts(MixEnum mix,
            IDictionary<string, ISet<Guid>> ignoredChartIds, CancellationToken cancellationToken,
            TitleProgress[] allTitles, ChartType? chartType, IDictionary<Guid, Chart> charts)
        {
            var skipped = ignoredChartIds.TryGetValue(RecommendationCategories.SkillTitles, out var c)
                ? c
                : new HashSet<Guid>();
            return allTitles.Where(t =>
                    t.Title is PhoenixSkillTitle && t.CompletionCount >= (int)PhoenixLetterGrade.S.GetMinimumScoreFor(mix) &&
                    t.CompletionCount < t.Title.CompletionRequired)
                .Select(t => new ChartRecommendation(RecommendationCategories.SkillTitles,
                    charts.Values.First(c => (t.Title as PhoenixSkillTitle)!.AppliesToChart(c)).Id,
                    "Charts you are close to achieving a Skill title (SSS) on"))
                .Where(s => !skipped.Contains(s.ChartId) && (chartType == null || charts[s.ChartId].Type == chartType));
        }

        private async Task<IEnumerable<ChartRecommendation>> GetPGPushes(MixEnum mix,
            IDictionary<string, ISet<Guid>> ignoredChartIds, CancellationToken cancellationToken,
            RecordedPhoenixScore[] scores, ChartType? chartType, IDictionary<Guid, Chart> charts,
            Func<Chart, bool>? window, Func<Chart, bool>? eligible)
        {
            var skipped = ignoredChartIds.TryGetValue(RecommendationCategories.PushPGs, out var c)
                ? c
                : new HashSet<Guid>();
            var highestGrade = PhoenixLetterGradeHelperMethods.LadderFor(mix)[^1];

            return scores.Where(s =>
                    s.Score != null && s.Score != 1000000 &&
                    s.Score.Value.LetterGradeFor(mix) == highestGrade &&
                    (chartType == null || charts[s.ChartId].Type == chartType))
                .Where(s => !skipped.Contains(s.ChartId))
                .Where(s => window == null || (charts.TryGetValue(s.ChartId, out var chart) && window(chart)))
                .Where(s => eligible == null || (charts.TryGetValue(s.ChartId, out var c) && eligible(c)))
                .OrderByDescending(s => charts[s.ChartId].Level)
                .ThenBy(s => 1000000 - s.Score)
                .Take(6)
                .Select(s =>
                    new ChartRecommendation(RecommendationCategories.PushPGs, s.ChartId,
                        "These are your closest charts to a PG score wise"));
        }

        private async Task<IEnumerable<ChartRecommendation>> GetPassFills(MixEnum mix,
            IDictionary<string, ISet<Guid>> ignoredChartIds, CancellationToken cancellationToken,
            DifficultyLevel competitiveLevel, RecordedPhoenixScore[] scores, ChartType? chartType, int levelOffset,
            IDictionary<Guid, Chart> charts, Func<Chart, bool>? window, Func<Chart, bool>? eligible)
        {
            var skipped = ignoredChartIds.TryGetValue(RecommendationCategories.FillScores, out var c)
                ? c
                : new HashSet<Guid>();

            var includedLevels = BuildRange(competitiveLevel - 3, competitiveLevel, levelOffset);

            var chartsResults = charts.Values
                .Where(c => window?.Invoke(c) ?? includedLevels.Contains(c.Level))
                .Where(c => eligible == null || eligible(c))
                .Where(c => chartType == null || c.Type == chartType)
                .ToDictionary(c => c.Id);

            var myScores = scores
                .ToDictionary(s => s.ChartId);
            var random = _random;
            var chartOrder = (await GetApproachableCharts(mix, cancellationToken, charts)).Where(id =>
                    chartsResults.ContainsKey(id)
                    && (!myScores.TryGetValue(id, out var score) || score.IsBroken))
                .GroupBy(c => charts[c].Level)
                .SelectMany(g => g.GroupBy(id => charts[id].Type)
                    .SelectMany(t =>
                        t.Take(chartType == null ? 6 : 12).OrderBy(_ => random.Next(1000))
                            .Where(id => !skipped.Contains(id)).Take(chartType == null ? 2 : 4)));

            return chartOrder.Select(id =>
                new ChartRecommendation(RecommendationCategories.FillScores, id,
                    "Easier Charts From Lower Levels You Can Fill"));
        }

        private async Task<IEnumerable<ChartRecommendation>> GetPushLevels(MixEnum mix,
            IDictionary<string, ISet<Guid>> ignoredChartIds, CancellationToken cancellationToken,
            TitleProgress[] allTitles, RecordedPhoenixScore[] scores, ChartType? chartType,
            IDictionary<Guid, Chart> chartDict, IReadOnlySet<Guid> closed)
        {
            var titles = allTitles
                .Where(title => title.Title is PhoenixDifficultyTitle)
                .OrderBy(title => (title.Title as PhoenixDifficultyTitle)!.Level)
                .ThenBy(title => title.Title.CompletionRequired)
                .ToArray();

            if (!titles.Any()) return Array.Empty<ChartRecommendation>();

            var firstAchieved = titles.Count() - (titles.Reverse().Select((t, i) => new OrderedTitle(t, i))
                .FirstOrDefault(t => t.t.CompletionCount >= t.t.Title.CompletionRequired)?.i ?? titles.Count());

            var pushLevel = titles[firstAchieved];
            var charts =
                chartDict.Values.Where(c => c.Level == (pushLevel.Title as PhoenixDifficultyTitle)!.Level)
                    .ToDictionary(c => c.Id);
            var myScores = scores
                .ToDictionary(s => s.ChartId);
            var chartOrder = (await GetApproachableCharts(mix, cancellationToken, chartDict))
                .Where(id => charts.ContainsKey(id))
                .ToArray();
            var skippedCharts = ignoredChartIds.TryGetValue($"{pushLevel.Title.Name}", out var cs)
                ? cs
                : new HashSet<Guid>();
            var result = new List<Guid>();
            var random = _random;
            var reduction = chartOrder.Where(c => !myScores.TryGetValue(c, out var score) || score.IsBroken)
                .Where(c => !skippedCharts.Contains(c) && !closed.Contains(c) && charts.ContainsKey(c))
                .ToArray();
            var missingSingles = 3 - reduction.Where(c => charts[c].Type == ChartType.Single).Take(3).Count();
            var missingDoubles = 3 - reduction.Where(c => charts[c].Type == ChartType.Double).Take(3).Count();
            if (chartType is null or ChartType.Single)
                result.AddRange(reduction
                    .Where(c => charts[c].Type == ChartType.Single)
                    .Take(chartType == ChartType.Single ? 12 : 6)
                    .OrderBy(_ => random.Next(int.MaxValue))
                    .Take(chartType == ChartType.Single ? 6 : 3 + missingDoubles));

            if (chartType is null or ChartType.Double)
                result.AddRange(reduction
                    .Where(c => charts[c].Type == ChartType.Double)
                    .Take(chartType == ChartType.Double ? 12 : 6)
                    .OrderBy(_ => random.Next(int.MaxValue))
                    .Take(chartType == ChartType.Double ? 6 : 3 + missingSingles));
            return result.Select(s => new ChartRecommendation($"{pushLevel.Title.Name}", s,
                "Recommended Charts for achieving your next title"));
        }

        private async Task<IEnumerable<Guid>> GetApproachableCharts(MixEnum mix, CancellationToken cancellationToken,
            IDictionary<Guid, Chart> charts)
        {
            var popularity = (await _mediator.Send(new GetTierListQuery("Popularity", mix), cancellationToken))
                .Where(r => charts.ContainsKey(r.ChartId));
            var difficulty = (await _mediator.Send(new GetTierListQuery("Pass Count", mix), cancellationToken))
                .Where(r => charts.ContainsKey(r.ChartId));
            var score = (await _mediator.Send(new GetTierListQuery("Scores", mix), cancellationToken))
                .Where(r => charts.ContainsKey(r.ChartId) && charts[r.ChartId].Level < 20);
            return popularity.Concat(difficulty).Concat(score).GroupBy(s => s.ChartId)
                .OrderByDescending(g => g.Sum(s =>
                    (s.TierListName == "Popularity" ? .5 : 1.0) *
                    s.Category switch

                    {
                        TierListCategory.Overrated => 7.0,
                        TierListCategory.Easy => 6.0,
                        TierListCategory.VeryEasy => 5.0,
                        TierListCategory.Medium => 4.0,
                        TierListCategory.Hard => 3.0,
                        TierListCategory.VeryHard => 2.0,
                        TierListCategory.Underrated => 1.0,
                        _ => 0
                    })).Select(g => g.Key).ToArray();
        }

        public async Task Handle(SubmitFeedbackCommand request, CancellationToken cancellationToken)
        {
            await _feedback.SaveFeedback(_currentUser.User.Id, request.Feedback, cancellationToken);
        }
    }
}
