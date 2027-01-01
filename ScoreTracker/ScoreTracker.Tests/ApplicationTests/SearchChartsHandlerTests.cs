using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Caching.Memory;
using Moq;
using ScoreTracker.Catalog.Application;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.SharedKernel.Caching;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Tests.TestHelpers;
using Xunit;
using ChartSkillMetric = ScoreTracker.Catalog.Domain.ChartSkillMetric;
using ChartType = ScoreTracker.SharedKernel.Enums.ChartType;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class SearchChartsHandlerTests
{
    private readonly Mock<IChartRepository> _charts = new();
    private readonly Mock<ScoreTracker.Catalog.Domain.IChartSkillMetricRepository> _metrics = new();
    private readonly Mock<ITierListRepository> _tierLists = new();
    private readonly Mock<IChartScoringLevelRepository> _scoringLevels = new();
    private readonly Mock<IChartDifficultyRatingRepository> _ratings = new();
    private readonly Mock<IScoreReader> _scores = new();

    public SearchChartsHandlerTests()
    {
        _charts.Setup(c => c.GetCharts(It.IsAny<MixEnum>(), null, null, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<Chart>());
        _metrics.Setup(m => m.GetMetricsByChart(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, IReadOnlyList<ChartSkillMetric>>());
        _tierLists.Setup(t => t.GetAllEntries(It.IsAny<MixEnum>(), It.IsAny<Name>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<SongTierListEntry>());
        _scoringLevels.Setup(s => s.GetScoringLevels(It.IsAny<MixEnum>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, double>());
        _ratings.Setup(r => r.GetAllChartRatedDifficulties(It.IsAny<MixEnum>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<ChartDifficultyRatingRecord>());
        _scores.Setup(s => s.GetChartScoreAggregates(It.IsAny<MixEnum>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<ChartScoreAggregate>());
        _scores.Setup(s => s.GetBestScores(It.IsAny<MixEnum>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<RecordedPhoenixScore>());
        _scores.Setup(s => s.GetLegacyBests(It.IsAny<IReadOnlyCollection<MixEnum>>(), It.IsAny<Guid>(),
            It.IsAny<CancellationToken>())).ReturnsAsync((IReadOnlyCollection<MixEnum> mixes, Guid _, CancellationToken _) =>
            mixes.ToDictionary(mix => mix, _ => (IReadOnlyDictionary<Guid, XXChartAttempt>)new Dictionary<Guid, XXChartAttempt>()));
    }

    private SearchChartsHandler BuildHandler(IMemoryCache? cache = null)
    {
        return new SearchChartsHandler(_charts.Object, new ChartFactReader(_metrics.Object, _tierLists.Object,
            _scoringLevels.Object, _ratings.Object, _scores.Object, cache ?? new MemoryCache(new MemoryCacheOptions()),
            FakeDateTime.At(2026, 7, 19, 9).Object));
    }

    private void SeedScores(MixEnum mix, Func<Chart, int> kept, Func<Chart, int> now, params Chart[] charts)
    {
        SeedMix(mix, charts);
        _scores.Setup(s => s.GetChartScoreAggregates(mix, It.IsAny<CancellationToken>()))
            .ReturnsAsync(charts.Select(c => new ChartScoreAggregate(c.Id, kept(c), 0, 1)).ToArray());
        _scores.Setup(s => s.GetChartScoreAggregates(mix, It.IsAny<IReadOnlyCollection<Guid>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((MixEnum _, IReadOnlyCollection<Guid> asked, CancellationToken _) => charts
                .Where(c => asked.Contains(c.Id)).Select(c => new ChartScoreAggregate(c.Id, now(c), 0, 2)).ToArray());
    }

    private Guid[][] CountsAskedFor()
    {
        return _scores.Invocations.Where(i => i.Method.Name == nameof(IScoreReader.GetChartScoreAggregates))
            .Select(i => (i.Arguments[1] as IReadOnlyCollection<Guid>)?.ToArray() ?? []).ToArray();
    }

    private void SeedMix(MixEnum mix, params Chart[] charts)
    {
        _charts.Setup(c => c.GetCharts(mix, null, null, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(charts);
    }

    private static Chart MakeChart(Guid id, MixEnum mix, string song, int level,
        ChartType type = ChartType.Double, MixEnum? originalMix = null, LegacySlot? slot = null,
        string artist = "BanYa", SongType songType = SongType.Arcade, decimal bpm = 150,
        int? noteCount = null, int? seconds = null)
    {
        return new Chart(id, originalMix ?? mix,
            new Song(song, songType, new Uri("https://images.example/" + id + ".png"),
                TimeSpan.FromSeconds(seconds ?? 125), artist, Bpm.From(bpm, bpm)),
            type, level, mix, null, noteCount, slot);
    }

    [Fact]
    [Trait("Verifies", "CHARTS-013")]
    public async Task DefaultSortIsLevelDescendingWithScoringLevelTiebreak()
    {
        var easy21 = Guid.NewGuid();
        var hard21 = Guid.NewGuid();
        var lone20 = Guid.NewGuid();
        SeedMix(MixEnum.Phoenix,
            MakeChart(easy21, MixEnum.Phoenix, "Easy One", 21),
            MakeChart(hard21, MixEnum.Phoenix, "Hard One", 21),
            MakeChart(lone20, MixEnum.Phoenix, "Lower", 20));
        _scoringLevels.Setup(s => s.GetScoringLevels(MixEnum.Phoenix, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, double> { [easy21] = 20.7, [hard21] = 21.9 });

        var result = await BuildHandler().Handle(new SearchChartsQuery { Mix = MixEnum.Phoenix },
            CancellationToken.None);

        Assert.Equal(new[] { hard21, easy21, lone20 }, result.Results.Select(r => r.Chart.Id));
    }

    [Fact]
    [Trait("Verifies", "CHARTS-013")]
    public async Task ScoringLevelSortUsesCommunityVoteForLegacyResults()
    {
        var mild = Guid.NewGuid();
        var brutal = Guid.NewGuid();
        SeedMix(MixEnum.XX,
            MakeChart(brutal, MixEnum.XX, "Brutal", 16),
            MakeChart(mild, MixEnum.XX, "Mild", 16));
        _ratings.Setup(r => r.GetAllChartRatedDifficulties(MixEnum.XX, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                new ChartDifficultyRatingRecord(mild, 15.4, 12, 0),
                new ChartDifficultyRatingRecord(brutal, 16.9, 12, 0)
            });

        var result = await BuildHandler().Handle(new SearchChartsQuery
        {
            Mix = MixEnum.XX,
            Sort = ChartSearchSort.ScoringLevel,
            SortDescending = false
        }, CancellationToken.None);

        Assert.Equal(new[] { mild, brutal }, result.Results.Select(r => r.Chart.Id));
        Assert.Equal(15.4, result.Results[0].CommunityVoteRating);
        Assert.Null(result.Results[0].ScoringLevel);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    [Trait("Verifies", "CHARTS-013")]
    public async Task AChartWithNoScoringLevelComesLastByScoringLevelInEitherDirection(bool descending)
    {
        var unmeasured = Guid.NewGuid();
        var lower = Guid.NewGuid();
        var higher = Guid.NewGuid();
        SeedMix(MixEnum.Phoenix,
            MakeChart(unmeasured, MixEnum.Phoenix, "Nobody Near", 17),
            MakeChart(lower, MixEnum.Phoenix, "Lower", 17),
            MakeChart(higher, MixEnum.Phoenix, "Higher", 17));
        _scoringLevels.Setup(s => s.GetScoringLevels(MixEnum.Phoenix, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, double> { [lower] = 16.4, [higher] = 17.9 });

        var result = await BuildHandler().Handle(new SearchChartsQuery
        {
            Mix = MixEnum.Phoenix,
            Sort = ChartSearchSort.ScoringLevel,
            SortDescending = descending
        }, CancellationToken.None);

        Assert.Equal(descending ? new[] { higher, lower, unmeasured } : new[] { lower, higher, unmeasured },
            result.Results.Select(r => r.Chart.Id));
    }

    [Fact]
    [Trait("Verifies", "CHARTS-010")]
    public async Task TierSourceSplitsByScoringFamily()
    {
        var phoenixChart = Guid.NewGuid();
        var legacyChart = Guid.NewGuid();
        SeedMix(MixEnum.Phoenix, MakeChart(phoenixChart, MixEnum.Phoenix, "Modern", 20));
        SeedMix(MixEnum.XX, MakeChart(legacyChart, MixEnum.XX, "Old", 20));
        _tierLists.Setup(t => t.GetAllEntries(MixEnum.Phoenix, It.Is<Name>(n => n == "Pass Count"),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { new SongTierListEntry("Pass Count", phoenixChart, TierListCategory.Hard, 1) });
        _tierLists.Setup(t => t.GetAllEntries(MixEnum.Phoenix, It.Is<Name>(n => n == "Scores"),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { new SongTierListEntry("Scores", phoenixChart, TierListCategory.Easy, 1) });
        _tierLists.Setup(t => t.GetAllEntries(MixEnum.XX, It.Is<Name>(n => n == "Difficulty"),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { new SongTierListEntry("Difficulty", legacyChart, TierListCategory.VeryHard, 1) });

        var handler = BuildHandler();
        var modern = Assert.Single((await handler.Handle(new SearchChartsQuery { Mix = MixEnum.Phoenix },
            CancellationToken.None)).Results);
        var legacy = Assert.Single((await handler.Handle(new SearchChartsQuery { Mix = MixEnum.XX },
            CancellationToken.None)).Results);

        Assert.Equal(TierListCategory.Hard, modern.PassDifficulty);
        Assert.Equal(TierListCategory.Easy, modern.ScoreDifficulty);
        Assert.Null(modern.CommunityVote);
        Assert.Equal(TierListCategory.VeryHard, legacy.CommunityVote);
        Assert.Null(legacy.PassDifficulty);
        _tierLists.Verify(t => t.GetAllEntries(MixEnum.Phoenix, It.Is<Name>(n => n == "Difficulty"),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "CHARTS-008")]
    public async Task LevelRangeMatchesTheChartsLevelInThisMix()
    {
        var inRange = Guid.NewGuid();
        var tooHigh = Guid.NewGuid();
        SeedMix(MixEnum.Phoenix,
            MakeChart(inRange, MixEnum.Phoenix, "Moved", 18),
            MakeChart(tooHigh, MixEnum.Phoenix, "High", 20));

        var result = await BuildHandler().Handle(new SearchChartsQuery
        {
            Mix = MixEnum.Phoenix,
            LevelMin = 18,
            LevelMax = 18
        }, CancellationToken.None);

        Assert.Equal(inRange, Assert.Single(result.Results).Chart.Id);
    }

    [Fact]
    [Trait("Verifies", "CHARTS-008")]
    public async Task BadgeFilterMatchesHighlightedTopThreeOnly()
    {
        var dominant = Guid.NewGuid();
        var containsOnly = Guid.NewGuid();
        SeedMix(MixEnum.Phoenix,
            MakeChart(dominant, MixEnum.Phoenix, "Dominant", 20),
            MakeChart(containsOnly, MixEnum.Phoenix, "Contains", 20));
        _metrics.Setup(m => m.GetMetricsByChart("PiuCenter", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, IReadOnlyList<ChartSkillMetric>>
            {
                [dominant] = new[] { new ChartSkillMetric(dominant, "top3:drill", 1m, null) },
                [containsOnly] = new[] { new ChartSkillMetric(containsOnly, "badge_fraction:drill", 0.9m, null) }
            });

        var result = await BuildHandler().Handle(new SearchChartsQuery
        {
            Mix = MixEnum.Phoenix,
            Badges = new[] { "drill" }
        }, CancellationToken.None);

        var row = Assert.Single(result.Results);
        Assert.Equal(dominant, row.Chart.Id);
        Assert.Equal("Drills", Assert.Single(row.Badges).DisplayName);
    }

    [Fact]
    [Trait("Verifies", "CHARTS-008")]
    public async Task NpsFilterSilentlyExcludesUnmatchedCharts()
    {
        var matched = Guid.NewGuid();
        var unmatched = Guid.NewGuid();
        SeedMix(MixEnum.Phoenix,
            MakeChart(matched, MixEnum.Phoenix, "Matched", 20),
            MakeChart(unmatched, MixEnum.Phoenix, "Legacy Import", 20));
        _metrics.Setup(m => m.GetMetricsByChart("PiuCenter", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, IReadOnlyList<ChartSkillMetric>>
            {
                [matched] = new[] { new ChartSkillMetric(matched, "nps", 12.5m, null) }
            });

        var result = await BuildHandler().Handle(new SearchChartsQuery
        {
            Mix = MixEnum.Phoenix,
            NpsMin = 10
        }, CancellationToken.None);

        Assert.Equal(matched, Assert.Single(result.Results).Chart.Id);
    }

    [Fact]
    [Trait("Verifies", "CHARTS-001")]
    public async Task PagingSlicesAfterTheTotalIsCounted()
    {
        SeedMix(MixEnum.Phoenix,
            MakeChart(Guid.NewGuid(), MixEnum.Phoenix, "Alpha", 20),
            MakeChart(Guid.NewGuid(), MixEnum.Phoenix, "Beta", 20),
            MakeChart(Guid.NewGuid(), MixEnum.Phoenix, "Gamma", 20));
        var handler = BuildHandler();

        var firstPage = await handler.Handle(new SearchChartsQuery { Mix = MixEnum.Phoenix, PageSize = 2 },
            CancellationToken.None);
        var unpaged = await handler.Handle(new SearchChartsQuery { Mix = MixEnum.Phoenix, Page = null },
            CancellationToken.None);

        Assert.Equal(3, firstPage.TotalCount);
        Assert.Equal(2, firstPage.Results.Count);
        Assert.Equal(3, unpaged.Results.Count);
    }

    [Fact]
    [Trait("Verifies", "CHARTS-008")]
    public async Task SongNameContainsIsACaseInsensitiveSubstringMatch()
    {
        SeedMix(MixEnum.Phoenix,
            MakeChart(Guid.NewGuid(), MixEnum.Phoenix, "District 1", 20),
            MakeChart(Guid.NewGuid(), MixEnum.Phoenix, "Bee", 20));

        var result = await BuildHandler().Handle(new SearchChartsQuery
        {
            Mix = MixEnum.Phoenix,
            SongNameContains = "istri"
        }, CancellationToken.None);

        Assert.Equal("District 1", Assert.Single(result.Results).Chart.Song.Name.ToString());
    }

    [Fact]
    public async Task JudgementsRideTheRecordIntoMyState()
    {
        var observed = Guid.NewGuid();
        var unobserved = Guid.NewGuid();
        SeedMix(MixEnum.Phoenix,
            MakeChart(observed, MixEnum.Phoenix, "Observed", 20),
            MakeChart(unobserved, MixEnum.Phoenix, "Unobserved", 20));
        SeedPhoenixRecords(MixEnum.Phoenix,
            new RecordedPhoenixScore(observed, 985000, PhoenixPlate.MarvelousGame, false,
                DateTimeOffset.Parse("2026-08-01T00:00:00Z"), "officialImport",
                new JudgementCounts(900, 40, 5, 2, 3)),
            new RecordedPhoenixScore(unobserved, 970000, PhoenixPlate.FairGame, false,
                DateTimeOffset.Parse("2026-08-01T00:00:00Z"), "manual"));

        var result = await BuildHandler().Handle(new SearchChartsQuery
        {
            Mix = MixEnum.Phoenix,
            UserId = User
        }, CancellationToken.None);

        var rows = result.Results.ToDictionary(r => r.Chart.Id);
        Assert.Equal(900, rows[observed].My!.Judgements!.Perfects);
        Assert.Equal(3, rows[observed].My!.Judgements!.Misses);
        Assert.Null(rows[unobserved].My!.Judgements);
    }

    private static readonly Guid User = Guid.NewGuid();

    private void SeedPhoenixRecords(MixEnum mix, params RecordedPhoenixScore[] records)
    {
        _scores.Setup(s => s.GetBestScores(mix, User, It.IsAny<CancellationToken>()))
            .ReturnsAsync(records);
    }

    private void SeedLegacyRecords(MixEnum mix, params BestXXChartAttempt[] attempts)
    {
        _scores.Setup(s => s.GetLegacyBests(new[] { mix }, User, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<MixEnum, IReadOnlyDictionary<Guid, XXChartAttempt>>
            {
                [mix] = attempts.ToDictionary(a => a.Chart.Id, a => a.BestAttempt!)
            });
    }

    [Fact]
    [Trait("Verifies", "CHARTS-011")]
    public async Task ScoreStateFiltersJudgeTheRecordInThisMix()
    {
        var played = Guid.NewGuid();
        var untouched = Guid.NewGuid();
        SeedMix(MixEnum.Phoenix,
            MakeChart(played, MixEnum.Phoenix, "Played", 19),
            MakeChart(untouched, MixEnum.Phoenix, "Untouched", 19));
        SeedPhoenixRecords(MixEnum.Phoenix,
            new RecordedPhoenixScore(played, PhoenixScore.From(912000), null, true,
                new DateTimeOffset(2026, 6, 1, 0, 0, 0, TimeSpan.Zero)));
        var handler = BuildHandler();
        var query = new SearchChartsQuery { Mix = MixEnum.Phoenix, UserId = User };

        var unplayed = await handler.Handle(query with { ScoreStates = new[] { ChartScoreStateFilter.Unplayed } },
            CancellationToken.None);
        var failed = await handler.Handle(query with { ScoreStates = new[] { ChartScoreStateFilter.Failed } },
            CancellationToken.None);
        var passed = await handler.Handle(query with { ScoreStates = new[] { ChartScoreStateFilter.Passed } },
            CancellationToken.None);

        Assert.Equal(untouched, Assert.Single(unplayed.Results).Chart.Id);
        Assert.Equal(played, Assert.Single(failed.Results).Chart.Id);
        Assert.Empty(passed.Results);
    }

    [Fact]
    [Trait("Verifies", "CHARTS-011")]
    public async Task FamilyScoreFiltersJudgeEachRowByItsOwnFamilyOnly()
    {
        var modern = Guid.NewGuid();
        var legacy = Guid.NewGuid();
        SeedMix(MixEnum.Phoenix, MakeChart(modern, MixEnum.Phoenix, "Modern", 19));
        SeedMix(MixEnum.XX, MakeChart(legacy, MixEnum.XX, "Old", 19));
        var may = new DateTimeOffset(2026, 5, 1, 0, 0, 0, TimeSpan.Zero);
        SeedPhoenixRecords(MixEnum.Phoenix,
            new RecordedPhoenixScore(modern, PhoenixScore.From(996000), null, false, may));
        SeedLegacyRecords(MixEnum.XX,
            new BestXXChartAttempt(MakeChart(legacy, MixEnum.XX, "Old", 19),
                new XXChartAttempt(XXLetterGrade.S, false, 92410, may)));
        var handler = BuildHandler();
        var phoenixQuery = new SearchChartsQuery { Mix = MixEnum.Phoenix, UserId = User };
        var legacyQuery = new SearchChartsQuery { Mix = MixEnum.XX, UserId = User };

        var phoenixKept = await handler.Handle(phoenixQuery with { PhoenixGradeMin = PhoenixLetterGrade.SSS },
            CancellationToken.None);
        var legacyVsPhoenixFloor = await handler.Handle(legacyQuery with
        {
            PhoenixGradeMin = PhoenixLetterGrade.SSS
        }, CancellationToken.None);
        var legacyKept = await handler.Handle(legacyQuery with { LegacyGradeMin = XXLetterGrade.S },
            CancellationToken.None);
        var legacyTooHigh = await handler.Handle(legacyQuery with { LegacyGradeMin = XXLetterGrade.SSS },
            CancellationToken.None);

        Assert.Equal(modern, Assert.Single(phoenixKept.Results).Chart.Id);
        Assert.Empty(legacyVsPhoenixFloor.Results);
        Assert.Equal(legacy, Assert.Single(legacyKept.Results).Chart.Id);
        Assert.Empty(legacyTooHigh.Results);
    }

    [Fact]
    [Trait("Verifies", "CHARTS-011")]
    public async Task RecordedDateRangeReadsTheLinkedRecord()
    {
        var recent = Guid.NewGuid();
        var stale = Guid.NewGuid();
        SeedMix(MixEnum.Phoenix,
            MakeChart(recent, MixEnum.Phoenix, "Recent", 19),
            MakeChart(stale, MixEnum.Phoenix, "Stale", 19));
        SeedPhoenixRecords(MixEnum.Phoenix,
            new RecordedPhoenixScore(recent, PhoenixScore.From(950000), null, false,
                new DateTimeOffset(2026, 7, 10, 0, 0, 0, TimeSpan.Zero)),
            new RecordedPhoenixScore(stale, PhoenixScore.From(950000), null, false,
                new DateTimeOffset(2026, 1, 10, 0, 0, 0, TimeSpan.Zero)));

        var result = await BuildHandler().Handle(new SearchChartsQuery
        {
            Mix = MixEnum.Phoenix,
            UserId = User,
            RecordedFrom = new DateTimeOffset(2026, 7, 1, 0, 0, 0, TimeSpan.Zero)
        }, CancellationToken.None);

        Assert.Equal(recent, Assert.Single(result.Results).Chart.Id);
    }

    [Fact]
    [Trait("Verifies", "CHARTS-007")]
    public async Task FacetCountsDescribeTheFilteredSetForEnumFacets()
    {
        var single = Guid.NewGuid();
        var doubles = Guid.NewGuid();
        var excluded = Guid.NewGuid();
        SeedMix(MixEnum.Phoenix,
            MakeChart(single, MixEnum.Phoenix, "S Chart", 20, ChartType.Single),
            MakeChart(doubles, MixEnum.Phoenix, "D Chart", 20),
            MakeChart(excluded, MixEnum.Phoenix, "Low", 12));
        _metrics.Setup(m => m.GetMetricsByChart("PiuCenter", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, IReadOnlyList<ChartSkillMetric>>
            {
                [single] = new[] { new ChartSkillMetric(single, "top3:drill", 1m, null) }
            });

        var result = await BuildHandler().Handle(new SearchChartsQuery
        {
            Mix = MixEnum.Phoenix,
            LevelMin = 20,
            IncludeFacetCounts = true
        }, CancellationToken.None);

        Assert.NotNull(result.FacetCounts);
        Assert.Equal(1, result.FacetCounts!.Types[ChartType.Single]);
        Assert.Equal(1, result.FacetCounts.Types[ChartType.Double]);
        Assert.Equal(1, result.FacetCounts.Badges["drill"]);
        Assert.Equal(2, result.FacetCounts.SongTypes[SongType.Arcade]);
    }

    [Fact]
    public async Task FacetCountsAreSkippedUnlessAskedFor()
    {
        SeedMix(MixEnum.Phoenix, MakeChart(Guid.NewGuid(), MixEnum.Phoenix, "Any", 20));

        var result = await BuildHandler().Handle(new SearchChartsQuery { Mix = MixEnum.Phoenix },
            CancellationToken.None);

        Assert.Null(result.FacetCounts);
    }

    [Fact]
    [Trait("Verifies", "CHARTS-024")]
    public async Task CommunityBundlesAreCachedBetweenSearches()
    {
        SeedMix(MixEnum.Phoenix, MakeChart(Guid.NewGuid(), MixEnum.Phoenix, "Cached", 20));
        var handler = BuildHandler();

        await handler.Handle(new SearchChartsQuery { Mix = MixEnum.Phoenix }, CancellationToken.None);
        await handler.Handle(new SearchChartsQuery { Mix = MixEnum.Phoenix }, CancellationToken.None);

        _tierLists.Verify(t => t.GetAllEntries(MixEnum.Phoenix, It.Is<Name>(n => n == "Pass Count"),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "CHARTS-024")]
    public async Task APageCountsTheScoresOfItsOwnChartsAndOfNoOthers()
    {
        SeedScores(MixEnum.Phoenix, _ => 1, c => c.Level * 2, Enumerable.Range(1, 9)
            .Select(level => MakeChart(Guid.NewGuid(), MixEnum.Phoenix, $"Song {level}", level)).ToArray());

        var page = await BuildHandler().Handle(new SearchChartsQuery
        {
            Mix = MixEnum.Phoenix, LevelMax = 8, Page = 2, PageSize = 3, IncludeScoreCounts = true
        }, CancellationToken.None);

        Assert.Equal(new[] { (5, 10, 2), (4, 8, 2), (3, 6, 2) },
            page.Results.Select(r => ((int)r.Chart.Level, r.ScoreCount, r.PgCount)));
        Assert.Equal(page.Results.Select(r => r.Chart.Id), Assert.Single(CountsAskedFor()));
    }

    [Fact]
    [Trait("Verifies", "CHARTS-024")]
    public async Task ByPopularityTheOrderGoesByTheCountOfEveryChartReadOnceAndACardPrintsItsOwn()
    {
        SeedScores(MixEnum.Phoenix, c => c.Level == 20 ? 40 : 50, c => c.Level == 20 ? 90 : 51,
            MakeChart(Guid.NewGuid(), MixEnum.Phoenix, "Conflict", 20),
            MakeChart(Guid.NewGuid(), MixEnum.Phoenix, "Conflict", 21));
        var handler = BuildHandler();
        var query = new SearchChartsQuery
        {
            Mix = MixEnum.Phoenix, Sort = ChartSearchSort.Popularity, IncludeScoreCounts = true
        };

        await handler.Handle(query, CancellationToken.None);
        var page = await handler.Handle(query, CancellationToken.None);

        Assert.Equal(new[] { (21, 51), (20, 90) }, page.Results.Select(r => ((int)r.Chart.Level, r.ScoreCount)));
        _scores.Verify(s => s.GetChartScoreAggregates(MixEnum.Phoenix, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "CHARTS-024")]
    public async Task EveryChartAtOnceTakesTheCountsThatAreKeptUntilThirteenUtc()
    {
        SeedScores(MixEnum.Phoenix, _ => 40, _ => 90, MakeChart(Guid.NewGuid(), MixEnum.Phoenix, "Conflict", 20));
        var entry = new Mock<ICacheEntry>();
        entry.SetupAllProperties();
        var cache = new Mock<IMemoryCache>();
        cache.Setup(c => c.CreateEntry(It.IsAny<object>())).Returns(() => Mock.Of<ICacheEntry>());
        cache.Setup(c => c.CreateEntry(CacheKeys.Mix("ChartSearch", MixEnum.Phoenix, "ScoreCounts")))
            .Returns(entry.Object);

        var every = await BuildHandler(cache.Object).Handle(new SearchChartsQuery
        {
            Mix = MixEnum.Phoenix, Page = null, IncludeScoreCounts = true
        }, CancellationToken.None);

        Assert.Equal((40, 1), (every.Results[0].ScoreCount, every.Results[0].PgCount));
        Assert.Empty(Assert.Single(CountsAskedFor()));
        Assert.Equal(TimeSpan.FromHours(4), entry.Object.AbsoluteExpirationRelativeToNow);
    }

    [Theory]
    [InlineData(MixEnum.Phoenix, false, null)]
    [InlineData(MixEnum.Phoenix, false, 1)]
    [InlineData(MixEnum.XX, true, 1)]
    [Trait("Verifies", "CHARTS-024")]
    public async Task NothingIsCountedForAFolderThatDoesNotAskNorOnAMixWithLegacyScoring(MixEnum mix, bool wanted,
        int? page)
    {
        SeedMix(mix, MakeChart(Guid.NewGuid(), mix, "Conflict", 20));

        var found = await BuildHandler().Handle(new SearchChartsQuery
        {
            Mix = mix, LevelMin = 20, LevelMax = 20, Page = page, IncludeScoreCounts = wanted
        }, CancellationToken.None);

        Assert.Equal(0, Assert.Single(found.Results).ScoreCount);
        Assert.Empty(CountsAskedFor());
    }

    [Theory]
    [InlineData(MixEnum.Phoenix2)]
    [InlineData(MixEnum.XX)]
    [Trait("Verifies", "CHARTS-025")]
    [Trait("Verifies", "CHARTS-013")]
    public async Task TheFirstPageIsTheOneTheSearchOpensWithReadFromTheChartsAndTheirOrderAlone(MixEnum mix)
    {
        var charts = Enumerable.Range(0, 40)
            .Select(i => MakeChart(Guid.NewGuid(), mix, $"Song {i * 7 % 40:00}", 20 + i % 3)).ToArray();
        SeedMix(mix, charts);
        var measured = charts.Where((_, i) => i % 4 != 0).ToDictionary(c => c.Id, c => c.Level + c.Song.Name.ToString()[^1] % 10 * .1);
        _scoringLevels.Setup(s => s.GetScoringLevels(MixEnum.Phoenix2, It.IsAny<CancellationToken>()))
            .ReturnsAsync(measured);
        _ratings.Setup(r => r.GetAllChartRatedDifficulties(MixEnum.XX, It.IsAny<CancellationToken>()))
            .ReturnsAsync(measured.Select(m => new ChartDifficultyRatingRecord(m.Key, m.Value, 3, 0)).ToArray());
        var handler = BuildHandler();

        var first = await handler.Handle(new GetChartListFirstPageQuery(mix), CancellationToken.None);

        _scores.VerifyNoOtherCalls();
        _metrics.VerifyNoOtherCalls();
        _tierLists.VerifyNoOtherCalls();
        var search = await handler.Handle(new SearchChartsQuery { Mix = mix }, CancellationToken.None);
        Assert.Equal(24, first.Charts.Count);
        Assert.Equal(search.Results.Select(r => r.Chart.Id), first.Charts.Select(c => c.Id));
        Assert.Equal(search.TotalCount, first.TotalCount);
    }

    [Theory]
    [InlineData(MixEnum.Phoenix2)]
    [InlineData(MixEnum.XX)]
    [Trait("Verifies", "CHARTS-024")]
    public async Task TheFirstPageAndTheSearchReadTheirOrderOnceSoItNeverDiffers(MixEnum mix)
    {
        SeedMix(mix, MakeChart(Guid.NewGuid(), mix, "Cached", 20));
        var handler = BuildHandler();

        await handler.Handle(new GetChartListFirstPageQuery(mix), CancellationToken.None);
        await handler.Handle(new SearchChartsQuery { Mix = mix }, CancellationToken.None);
        await handler.Handle(new GetChartListFirstPageQuery(mix), CancellationToken.None);

        Assert.Equal(1, _scoringLevels.Invocations.Count + _ratings.Invocations.Count);
    }

    private static Chart Stamped(Chart chart, string version, int order, DateOnly? date = null)
    {
        var added = new VersionStamp(chart.Mix, version, date, order);
        return chart with { AddedIn = added, Debut = chart.IsDebut ? added : chart.Debut };
    }

    [Fact]
    [Trait("Verifies", "VERSION-008")]
    [Trait("Verifies", "CHARTS-008")]
    public async Task VersionFilterKeepsThePickedPatchesAndDropsChartsWithNoKnownPatch()
    {
        var launch = Guid.NewGuid();
        var patch = Guid.NewGuid();
        var unknown = Guid.NewGuid();
        SeedMix(MixEnum.Phoenix2,
            Stamped(MakeChart(launch, MixEnum.Phoenix2, "Conflict", 20), "1.00.0", 10),
            Stamped(MakeChart(patch, MixEnum.Phoenix2, "Ghost Bloody Train", 23), "1.01.0", 20),
            MakeChart(unknown, MixEnum.Phoenix2, "Mystery", 18));

        var page = await BuildHandler().Handle(new SearchChartsQuery
        {
            Mix = MixEnum.Phoenix2, Versions = new[] { "1.01.0" }
        }, CancellationToken.None);

        Assert.Equal(new[] { patch }, page.Results.Select(r => r.Chart.Id));
    }

    [Fact]
    [Trait("Verifies", "VERSION-009")]
    [Trait("Verifies", "CHARTS-007")]
    public async Task VersionFacetCountsWithItsOwnFilterLiftedAndNeverCountsAnUnknownPatch()
    {
        SeedMix(MixEnum.Phoenix2,
            Stamped(MakeChart(Guid.NewGuid(), MixEnum.Phoenix2, "A", 20), "1.00.0", 10),
            Stamped(MakeChart(Guid.NewGuid(), MixEnum.Phoenix2, "B", 21), "1.00.0", 10),
            Stamped(MakeChart(Guid.NewGuid(), MixEnum.Phoenix2, "C", 22), "1.01.0", 20),
            MakeChart(Guid.NewGuid(), MixEnum.Phoenix2, "D", 18));

        var page = await BuildHandler().Handle(new SearchChartsQuery
        {
            Mix = MixEnum.Phoenix2, Versions = new[] { "1.01.0" }, IncludeFacetCounts = true
        }, CancellationToken.None);

        Assert.Single(page.Results);
        Assert.Equal(2, page.FacetCounts!.Versions!["1.00.0"]);
        Assert.Equal(1, page.FacetCounts.Versions["1.01.0"]);
        Assert.Equal(2, page.FacetCounts.Versions.Count);
    }

    [Fact]
    [Trait("Verifies", "VERSION-009")]
    [Trait("Verifies", "CHARTS-008")]
    public async Task DebutsOnlyKeepsChartsThatFirstAppearedInTheMixInViewAndCountsChipsTheSameWay()
    {
        var native = Guid.NewGuid();
        var carried = Guid.NewGuid();
        SeedMix(MixEnum.Phoenix2,
            Stamped(MakeChart(native, MixEnum.Phoenix2, "Native", 20), "1.00.0", 10),
            Stamped(MakeChart(carried, MixEnum.Phoenix2, "Carried", 20, originalMix: MixEnum.XX), "1.00.0", 10));

        var page = await BuildHandler().Handle(new SearchChartsQuery
        {
            Mix = MixEnum.Phoenix2, DebutsOnly = true, IncludeFacetCounts = true
        }, CancellationToken.None);

        Assert.Equal(new[] { native }, page.Results.Select(r => r.Chart.Id));
        Assert.Equal(1, page.FacetCounts!.Versions!["1.00.0"]);
    }

    [Fact]
    [Trait("Verifies", "CHARTS-008")]
    [Trait("Verifies", "CHARTS-009")]
    public async Task ADebutMixPickedOnRiseKeepsTheChartsThatFirstAppearedThere()
    {
        var debuted = Guid.NewGuid();
        SeedMix(MixEnum.Rise,
            MakeChart(debuted, MixEnum.Rise, "Ugly Dee", 21, ChartType.HalfDouble),
            MakeChart(Guid.NewGuid(), MixEnum.Rise, "Ugly Dee", 17, ChartType.Single, originalMix: MixEnum.XX),
            MakeChart(Guid.NewGuid(), MixEnum.Rise, "Ugly Dee", 10, ChartType.Single, originalMix: MixEnum.FiestaEx));

        var page = await BuildHandler().Handle(new SearchChartsQuery
        {
            Mix = MixEnum.Rise, DebutMixes = new[] { MixEnum.Rise }, IncludeFacetCounts = true
        }, CancellationToken.None);

        Assert.Equal(debuted, Assert.Single(page.Results).Chart.Id);
        Assert.Equal(1, page.FacetCounts!.DebutMixes[MixEnum.Rise]);
        Assert.Equal(1, page.FacetCounts.DebutMixes[MixEnum.XX]);
    }

    [Fact]
    [Trait("Verifies", "CHARTS-013")]
    public async Task NewestContentSortsByDebutMixEraThenDebutPatchWithAnUnknownPatchAtItsMixTail()
    {
        var launchNative = Guid.NewGuid();
        var launchCarryOver = Guid.NewGuid();
        var patch = Guid.NewGuid();
        var unknown = Guid.NewGuid();
        SeedMix(MixEnum.Phoenix2,
            Stamped(MakeChart(launchCarryOver, MixEnum.Phoenix2, "Carried", 20, originalMix: MixEnum.XX), "1.00.0", 10),
            Stamped(MakeChart(launchNative, MixEnum.Phoenix2, "Native", 20), "1.00.0", 10),
            MakeChart(unknown, MixEnum.Phoenix2, "Mystery", 20),
            Stamped(MakeChart(patch, MixEnum.Phoenix2, "Patched", 20), "1.01.0", 20));

        var newestFirst = await BuildHandler().Handle(new SearchChartsQuery
        {
            Mix = MixEnum.Phoenix2, Sort = ChartSearchSort.DebutEra, SortDescending = true
        }, CancellationToken.None);
        var oldestFirst = await BuildHandler().Handle(new SearchChartsQuery
        {
            Mix = MixEnum.Phoenix2, Sort = ChartSearchSort.DebutEra, SortDescending = false
        }, CancellationToken.None);

        Assert.Equal(new[] { patch, launchNative, unknown, launchCarryOver }, newestFirst.Results.Select(r => r.Chart.Id));
        Assert.Equal(new[] { launchCarryOver, launchNative, patch, unknown }, oldestFirst.Results.Select(r => r.Chart.Id));
    }

    private static Chart InChannel(Chart chart, Channel channel)
    {
        return chart with { Song = chart.Song with { Channel = channel } };
    }

    [Fact]
    [Trait("Verifies", "CHANNEL-010")]
    [Trait("Verifies", "CHARTS-008")]
    public async Task ChannelFilterKeepsThePickedChannelsAndDropsSongsWithNoneOnThisMix()
    {
        var kpop = Guid.NewGuid();
        var xross = Guid.NewGuid();
        var original = Guid.NewGuid();
        var unknown = Guid.NewGuid();
        SeedMix(MixEnum.Phoenix2,
            InChannel(MakeChart(kpop, MixEnum.Phoenix2, "Nostalgia", 21), Channel.KPop),
            InChannel(MakeChart(xross, MixEnum.Phoenix2, "Dreamchasers", 22), Channel.Xross),
            InChannel(MakeChart(original, MixEnum.Phoenix2, "Ghroth", 24), Channel.Original),
            MakeChart(unknown, MixEnum.Phoenix2, "Mystery", 18));

        var page = await BuildHandler().Handle(new SearchChartsQuery
        {
            Mix = MixEnum.Phoenix2, Channels = new[] { Channel.KPop, Channel.Xross }
        }, CancellationToken.None);

        Assert.Equal(new[] { kpop, xross }, page.Results.Select(r => r.Chart.Id).OrderBy(id => id == xross));
    }

    [Fact]
    [Trait("Verifies", "CHANNEL-010")]
    [Trait("Verifies", "CHARTS-007")]
    public async Task ChannelFacetCountsWithItsOwnFilterLiftedAndNeverCountsASongWithNoChannel()
    {
        SeedMix(MixEnum.Phoenix2,
            InChannel(MakeChart(Guid.NewGuid(), MixEnum.Phoenix2, "A", 20), Channel.Original),
            InChannel(MakeChart(Guid.NewGuid(), MixEnum.Phoenix2, "B", 21), Channel.Original),
            InChannel(MakeChart(Guid.NewGuid(), MixEnum.Phoenix2, "C", 22), Channel.WorldMusic),
            MakeChart(Guid.NewGuid(), MixEnum.Phoenix2, "D", 18));

        var page = await BuildHandler().Handle(new SearchChartsQuery
        {
            Mix = MixEnum.Phoenix2, Channels = new[] { Channel.WorldMusic }, IncludeFacetCounts = true
        }, CancellationToken.None);

        Assert.Single(page.Results);
        Assert.Equal(2, page.FacetCounts!.Channels![Channel.Original]);
        Assert.Equal(1, page.FacetCounts.Channels[Channel.WorldMusic]);
        Assert.Equal(2, page.FacetCounts.Channels.Count);
    }
}
