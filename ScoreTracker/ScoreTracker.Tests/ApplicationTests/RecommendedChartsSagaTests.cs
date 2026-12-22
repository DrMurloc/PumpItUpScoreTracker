using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Moq;
using ScoreTracker.Catalog.Contracts.Commands;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.ChartIntelligence.Contracts;
using ScoreTracker.ChartIntelligence.Contracts.Commands;
using ScoreTracker.ChartIntelligence.Contracts.Queries;
using ScoreTracker.Application.Queries;
using ScoreTracker.Identity.Contracts.Queries;
using ScoreTracker.ScoreLedger.Contracts.Queries;
using ScoreTracker.PlayerProgress.Application;
using ScoreTracker.PlayerProgress.Domain;
using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.PlayerProgress.Contracts.Commands;
using ScoreTracker.PlayerProgress.Contracts.Queries;
using ScoreTracker.PlayerProgress.Contracts.Commands;
using ScoreTracker.PlayerProgress.Application;
using ScoreTracker.PlayerProgress.Domain;
using ScoreTracker.PlayerProgress.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Domain.Models.Titles;
using ScoreTracker.Domain.Models.Titles.Phoenix;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.PlayerProgress.Contracts.Queries;
using ScoreTracker.Tests.TestData;
using ScoreTracker.Tests.TestHelpers;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class RecommendedChartsSagaTests
{
    private static readonly DateTimeOffset Now = new(2026, 5, 1, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    [Trait("Verifies", "SUGGEST-021")]
    public async Task SubmitFeedbackPersistsFeedbackForCurrentUser()
    {
        var userId = Guid.NewGuid();
        var users = new Mock<IFeedbackRepository>();
        var saga = BuildSaga(currentUserId: userId, users: users);
        var feedback = new SuggestionFeedbackRecord(
            SuggestionCategory: Name.From("Push PGs"),
            FeedbackCategory: Name.From("NotInterested"),
            Notes: "Already cleared",
            ShouldHide: true,
            IsPositive: false,
            ChartId: Guid.NewGuid());

        await saga.Handle(new SubmitFeedbackCommand(feedback), CancellationToken.None);

        users.Verify(u => u.SaveFeedback(userId, feedback, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "SUGGEST-009")]
    public async Task GetRecommendedChartsIncludesSSSPlusButNotPGScoresUnderPushPGs()
    {
        var sssPlusChart = new ChartBuilder().WithType(ChartType.Single).WithLevel(20).Build();
        var pgChart = new ChartBuilder().WithType(ChartType.Single).WithLevel(20).Build();
        var ctx = new RecommendedChartsContext()
            .WithCharts(sssPlusChart, pgChart)
            .WithScores(
                Score(sssPlusChart.Id, 999500),
                Score(pgChart.Id, 1000000));

        var result = (await ctx.Saga.Handle(
            new GetRecommendedChartsQuery(ChartType: null, LevelOffset: 0),
            CancellationToken.None)).ToArray();

        Assert.Contains(result, r => (string)r.Category == "Push PGs" && r.ChartId == sssPlusChart.Id);
        Assert.DoesNotContain(result, r => r.ChartId == pgChart.Id);
    }

    [Theory]
    [InlineData(MixEnum.Phoenix, 995_000, 994_999)]
    [InlineData(MixEnum.Phoenix2, 995_000, 994_999)]
    [InlineData(MixEnum.Rise, 991_500, 989_900)]
    [InlineData(MixEnum.RiseArcade, 995_000, 994_999)]
    [Trait("Verifies", "SUGGEST-009")]
    public async Task PushPGsTakesScoresAtTheMixsHighestGrade(MixEnum mix, int highestGrade, int gradeBelow)
    {
        var close = new ChartBuilder().WithMix(mix).WithType(ChartType.Single).WithLevel(20).Build();
        var notYet = new ChartBuilder().WithMix(mix).WithType(ChartType.Single).WithLevel(20).Build();
        var ctx = new RecommendedChartsContext(mix: mix)
            .WithCharts(close, notYet)
            .WithScores(Score(close.Id, highestGrade), Score(notYet.Id, gradeBelow));

        var result = (await ctx.Saga.Handle(new GetRecommendedChartsQuery(ChartType: null, LevelOffset: 0, mix,
                Categories: new HashSet<RecommendationCategory> { RecommendationCategory.PushPGs }),
            CancellationToken.None)).ToArray();

        Assert.Equal(close.Id, Assert.Single(result).ChartId);
    }

    [Theory]
    [MemberData(nameof(OwnDoubles))]
    [Trait("Verifies", "SUGGEST-005")]
    [Trait("Verifies", "SUGGEST-011")]
    [Trait("Verifies", "SUGGEST-016")]
    public async Task DoublesAreTheMixsOwnDoublesInEveryCategory(MixEnum mix, ChartType doubles)
    {
        var ctx = PicksInEveryCategory(mix, doubles);

        var all = await ctx.Picks(chartType: null);
        var doublesOnly = await ctx.Picks(ChartType.Double);

        Assert.All(EveryCategory, category =>
        {
            Assert.Equal(new[] { ChartType.Single, doubles }, all[category].Distinct().Order());
            Assert.Equal(new[] { doubles }, doublesOnly[category].Distinct());
        });
    }

    [Theory]
    [MemberData(nameof(OwnDoubles))]
    [Trait("Verifies", "SUGGEST-010")]
    public async Task ImproveTop50DrawsThreeSinglesAndThreeOfTheMixsOwnDoubles(MixEnum mix, ChartType doubles)
    {
        var charts = Enumerable.Range(0, 5).SelectMany(_ => new[] { ChartType.Single, doubles })
            .Select(type => new ChartBuilder().WithMix(mix).WithType(type).WithLevel(20).Build()).ToArray();
        var ctx = new RecommendedChartsContext(mix: mix)
            .WithCharts(charts)
            .WithCompetitivePoolsOf(charts);

        var all = await ctx.Picks(chartType: null);
        var doublesOnly = await ctx.Picks(ChartType.Double);

        Assert.Equal(new[] { ChartType.Single, ChartType.Single, ChartType.Single, doubles, doubles, doubles },
            all[RecommendationCategories.ImproveTop50]);
        Assert.Equal(Enumerable.Repeat(doubles, 5), doublesOnly[RecommendationCategories.ImproveTop50]);
    }

    [Theory]
    [MemberData(nameof(OwnDoubles))]
    [Trait("Verifies", "SUGGEST-014")]
    public async Task HotStreakFallsBackToTheMixsOwnDoublesToo(MixEnum mix, ChartType doubles)
    {
        var seed = new ChartBuilder().WithMix(mix).WithType(doubles).WithLevel(20).Build();
        var match = new ChartBuilder().WithMix(mix).WithType(doubles).WithLevel(20).Build();
        var ctx = new RecommendedChartsContext(mix: mix)
            .WithCharts(seed, match)
            .WithCompetitivePoolsOf(seed)
            .WithSimilar(seed.Id, Edge(match.Id, 0.8));

        var result = (await ctx.Saga.Handle(new GetRecommendedChartsQuery(ChartType: null, LevelOffset: 0, mix,
                Categories: HotStreakOnly, HotStreak: new HotStreakOptions(PeerPercentile: 0)),
            CancellationToken.None)).ToArray();

        var rec = Assert.Single(result);
        Assert.Equal(match.Id, rec.ChartId);
        Assert.True(rec.SeedIsFallback);
    }

    public static TheoryData<MixEnum, ChartType> OwnDoubles => new()
    {
        { MixEnum.Phoenix, ChartType.Double },
        { MixEnum.Phoenix2, ChartType.Double },
        { MixEnum.Rise, ChartType.HalfDouble },
        { MixEnum.RiseArcade, ChartType.Double }
    };

    private static readonly string[] EveryCategory =
    {
        RecommendationCategories.PushPGs, RecommendationCategories.ImproveTop50,
        RecommendationCategories.RevisitOldScores, RecommendationCategories.FillScores,
        RecommendationCategories.PushPumbility, RecommendationCategories.HotStreak
    };

    private static RecommendedChartsContext PicksInEveryCategory(MixEnum mix, ChartType doubles)
    {
        var types = new[] { ChartType.Single, doubles };
        Chart[] OneOfEach(int level) => types
            .Select(type => new ChartBuilder().WithMix(mix).WithType(type).WithLevel(level).Build()).ToArray();
        var nearlyPerfect = OneOfEach(20);
        var weak = OneOfEach(18);
        var unpassed = OneOfEach(19);
        var ctx = new RecommendedChartsContext(mix: mix)
            .WithCompetitiveLevel(20)
            .WithCharts(nearlyPerfect.Concat(weak).Concat(unpassed).ToArray())
            .WithScores(nearlyPerfect.Select(c => Score(c.Id, 999_000))
                .Concat(weak.Select(c => Score(c.Id, 930_000))).ToArray())
            .WithCompetitivePoolsOf(nearlyPerfect.Concat(weak).ToArray())
            .WithPumbilityGains(unpassed.Select(c => (c.Id, 40.0)).ToArray())
            .WithHighlights(nearlyPerfect.Select(c => Improver(c.Id, daysAgo: 2)).ToArray());
        ctx.Mediator.Setup(m => m.Send(It.IsAny<GetTierListQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(unpassed.Select(c => new SongTierListEntry("Pass Count", c.Id, TierListCategory.Easy, 0)));
        for (var i = 0; i < types.Length; i++)
        {
            var type = types[i];
            ctx.WithSimilar(nearlyPerfect[i].Id, Edge(unpassed[i].Id, 0.8));
            ctx.Mediator.Setup(m => m.Send(It.Is<GetMyRelativeTierListQuery>(q =>
                        q.ChartType == type && (int)q.Level == 18 && q.Mix == mix), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new[]
                    { new SongTierListEntry("My Relative Scores", weak[i].Id, TierListCategory.Underrated, 0) });
        }

        return ctx;
    }

    [Fact]
    [Trait("Verifies", "SUGGEST-021")]
    public async Task GetRecommendedChartsExcludesPushPGsChartsThatHaveShouldHideFeedback()
    {
        var hiddenChart = new ChartBuilder().WithType(ChartType.Single).WithLevel(20).Build();
        var visibleChart = new ChartBuilder().WithType(ChartType.Single).WithLevel(20).Build();
        var userId = Guid.NewGuid();
        var ctx = new RecommendedChartsContext(currentUserId: userId)
            .WithCharts(hiddenChart, visibleChart)
            .WithScores(
                Score(hiddenChart.Id, 999500),
                Score(visibleChart.Id, 999500))
            .WithFeedback(
                new SuggestionFeedbackRecord(Name.From("Push PGs"), Name.From("NotInterested"),
                    Notes: "", ShouldHide: true, IsPositive: false, ChartId: hiddenChart.Id));

        var result = (await ctx.Saga.Handle(
            new GetRecommendedChartsQuery(ChartType: null, LevelOffset: 0),
            CancellationToken.None)).ToArray();

        Assert.DoesNotContain(result,
            r => (string)r.Category == "Push PGs" && r.ChartId == hiddenChart.Id);
        Assert.Contains(result,
            r => (string)r.Category == "Push PGs" && r.ChartId == visibleChart.Id);
    }

    [Fact]
    [Trait("Verifies", "SUGGEST-018")]
    public async Task HardmodeOnlyNarrowsWhicheverGoalWasPicked()
    {
        var qualifying = new ChartBuilder().WithType(ChartType.Single).WithLevel(21).Build();
        var ordinary = new ChartBuilder().WithType(ChartType.Single).WithLevel(21).Build();
        var ctx = new RecommendedChartsContext()
            .WithCharts(qualifying, ordinary)
            .WithScores(Score(qualifying.Id, 999500), Score(ordinary.Id, 999500))
            .WithHardmodeCharts(qualifying);

        var result = (await ctx.Saga.Handle(
            new GetRecommendedChartsQuery(ChartType: null, LevelOffset: 0, HardmodeOnly: true),
            CancellationToken.None)).ToArray();

        Assert.Contains(result, r => r.ChartId == qualifying.Id);
        Assert.DoesNotContain(result, r => r.ChartId == ordinary.Id);
    }

    [Fact]
    [Trait("Verifies", "SUGGEST-018")]
    public async Task HardmodeOnlyNarrowsTheLevelBandRatherThanReplacingIt()
    {
        var nearby = new ChartBuilder().WithType(ChartType.Single).WithLevel(16).Build();
        var farAbove = new ChartBuilder().WithType(ChartType.Single).WithLevel(26).Build();
        var ctx = new RecommendedChartsContext()
            .WithCompetitiveLevel(17)
            .WithCharts(nearby, farAbove)
            .WithHardmodeCharts(nearby, farAbove);

        await ctx.Saga.Handle(
            new GetRecommendedChartsQuery(ChartType: null, LevelOffset: 0, HardmodeOnly: true),
            CancellationToken.None);

        ctx.Mediator.Verify(m => m.Send(It.Is<GetMyRelativeTierListQuery>(q => (int)q.Level == 15),
            It.IsAny<CancellationToken>()), Times.AtLeastOnce);
        ctx.Mediator.Verify(m => m.Send(It.Is<GetMyRelativeTierListQuery>(q => (int)q.Level == 26),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "SUGGEST-018")]
    public async Task WithoutTheFilterEveryChartStaysEligible()
    {
        var qualifying = new ChartBuilder().WithType(ChartType.Single).WithLevel(21).Build();
        var ordinary = new ChartBuilder().WithType(ChartType.Single).WithLevel(21).Build();
        var ctx = new RecommendedChartsContext()
            .WithCharts(qualifying, ordinary)
            .WithScores(Score(qualifying.Id, 999500), Score(ordinary.Id, 999500))
            .WithHardmodeCharts(qualifying);

        var result = (await ctx.Saga.Handle(
            new GetRecommendedChartsQuery(ChartType: null, LevelOffset: 0),
            CancellationToken.None)).ToArray();

        Assert.Contains(result, r => r.ChartId == ordinary.Id);
    }

    [Fact]
    [Trait("Verifies", "SUGGEST-018")]
    public async Task HardmodeOnlyOnAMixWithNoCensusSuggestsNothingRatherThanEverything()
    {
        var chart = new ChartBuilder().WithType(ChartType.Single).WithLevel(21).Build();
        var ctx = new RecommendedChartsContext()
            .WithCharts(chart)
            .WithScores(Score(chart.Id, 999500));

        var result = (await ctx.Saga.Handle(
            new GetRecommendedChartsQuery(ChartType: null, LevelOffset: 0, HardmodeOnly: true),
            CancellationToken.None)).ToArray();

        Assert.Empty(result);
    }

    [Fact]
    [Trait("Verifies", "SUGGEST-006")]
    [Trait("Verifies", "SUGGEST-011")]
    public async Task GetRecommendedChartsClampsCompetitiveLevelToTenWhenStatsAreLower()
    {
        var ctx = new RecommendedChartsContext().WithCompetitiveLevel(5);

        await ctx.Saga.Handle(
            new GetRecommendedChartsQuery(ChartType: null, LevelOffset: 0),
            CancellationToken.None);

        ctx.Mediator.Verify(m => m.Send(
            It.Is<GetMyRelativeTierListQuery>(q => (int)q.Level == 8),
            It.IsAny<CancellationToken>()), Times.AtLeastOnce);
        ctx.Mediator.Verify(m => m.Send(
            It.Is<GetMyRelativeTierListQuery>(q => (int)q.Level == 9),
            It.IsAny<CancellationToken>()), Times.AtLeastOnce);
        ctx.Mediator.Verify(m => m.Send(
            It.Is<GetMyRelativeTierListQuery>(q => (int)q.Level == 3),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "SUGGEST-003")]
    public async Task CategoriesFilterOnlyRunsRequestedBuilders()
    {
        var ctx = new RecommendedChartsContext();

        await ctx.Saga.Handle(new GetRecommendedChartsQuery(ChartType: null, LevelOffset: 0,
                Categories: new HashSet<RecommendationCategory> { RecommendationCategory.FillScores }),
            CancellationToken.None);

        ctx.Mediator.Verify(m => m.Send(It.IsAny<GetTierListQuery>(), It.IsAny<CancellationToken>()),
            Times.AtLeastOnce);
        ctx.Mediator.Verify(m => m.Send(It.IsAny<GetTitleProgressQuery>(), It.IsAny<CancellationToken>()),
            Times.Never);
        ctx.Mediator.Verify(m => m.Send(It.IsAny<GetTop50CompetitiveQuery>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    [Trait("Verifies", "SUGGEST-006")]
    public async Task StaticLevelWindowFiltersPushPGsByChartLevel()
    {
        var inWindow = new ChartBuilder().WithType(ChartType.Single).WithLevel(20).Build();
        var below = new ChartBuilder().WithType(ChartType.Single).WithLevel(15).Build();
        var ctx = new RecommendedChartsContext()
            .WithCharts(inWindow, below)
            .WithScores(Score(inWindow.Id, 999500), Score(below.Id, 999500));

        var result = (await ctx.Saga.Handle(new GetRecommendedChartsQuery(ChartType: null, LevelOffset: 0,
                LevelWindow: RecommendationLevelWindow.Static(18, 22)),
            CancellationToken.None)).ToArray();

        Assert.Contains(result,
            r => (string)r.Category == RecommendationCategories.PushPGs && r.ChartId == inWindow.Id);
        Assert.DoesNotContain(result, r => r.ChartId == below.Id);
    }

    [Fact]
    [Trait("Verifies", "SUGGEST-006")]
    public async Task DynamicLevelWindowFollowsCompetitiveLevel()
    {
        var inWindow = new ChartBuilder().WithType(ChartType.Single).WithLevel(18).Build();
        var outside = new ChartBuilder().WithType(ChartType.Single).WithLevel(20).Build();
        var ctx = new RecommendedChartsContext()
            .WithCompetitiveLevel(18)
            .WithCharts(inWindow, outside)
            .WithScores(Score(inWindow.Id, 999500), Score(outside.Id, 999500));

        var result = (await ctx.Saga.Handle(new GetRecommendedChartsQuery(ChartType: null, LevelOffset: 0,
                LevelWindow: RecommendationLevelWindow.Dynamic(1, 1)),
            CancellationToken.None)).ToArray();

        Assert.Contains(result,
            r => (string)r.Category == RecommendationCategories.PushPGs && r.ChartId == inWindow.Id);
        Assert.DoesNotContain(result, r => r.ChartId == outside.Id);
    }

    [Fact]
    [Trait("Verifies", "SUGGEST-006")]
    public async Task DynamicLevelWindowSpreadsAreAsymmetric()
    {
        var below = new ChartBuilder().WithType(ChartType.Single).WithLevel(15).Build();
        var above = new ChartBuilder().WithType(ChartType.Single).WithLevel(19).Build();
        var ctx = new RecommendedChartsContext()
            .WithCompetitiveLevel(18)
            .WithCharts(below, above)
            .WithScores(Score(below.Id, 999500), Score(above.Id, 999500));

        var result = (await ctx.Saga.Handle(new GetRecommendedChartsQuery(ChartType: null, LevelOffset: 0,
                LevelWindow: RecommendationLevelWindow.Dynamic(3, 0)),
            CancellationToken.None)).ToArray();

        Assert.Contains(result,
            r => (string)r.Category == RecommendationCategories.PushPGs && r.ChartId == below.Id);
        Assert.DoesNotContain(result, r => r.ChartId == above.Id);
    }

    [Fact]
    [Trait("Verifies", "SUGGEST-006")]
    public async Task ScoringLevelBasisRatesChartsByCalibratedDifficulty()
    {
        var sandbagged = new ChartBuilder().WithType(ChartType.Single).WithLevel(15).Build();
        var inflated = new ChartBuilder().WithType(ChartType.Single).WithLevel(20).Build();
        var ctx = new RecommendedChartsContext()
            .WithCharts(sandbagged, inflated)
            .WithScores(Score(sandbagged.Id, 999500), Score(inflated.Id, 999500));
        ctx.Mediator.Setup(m => m.Send(It.IsAny<GetChartScoringLevelsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, double>
            {
                [sandbagged.Id] = 19.7,
                [inflated.Id] = 16.2
            });

        var result = (await ctx.Saga.Handle(new GetRecommendedChartsQuery(ChartType: null, LevelOffset: 0,
                LevelWindow: RecommendationLevelWindow.Static(18, 22, RecommendationLevelBasis.ScoringLevel)),
            CancellationToken.None)).ToArray();

        Assert.Contains(result,
            r => (string)r.Category == RecommendationCategories.PushPGs && r.ChartId == sandbagged.Id);
        Assert.DoesNotContain(result, r => r.ChartId == inflated.Id);
    }

    [Fact]
    [Trait("Verifies", "SUGGEST-006")]
    [Trait("Verifies", "SUGGEST-012")]
    public async Task StaticLevelWindowReplacesFillScoresLegacyBand()
    {
        var pinned = new ChartBuilder().WithType(ChartType.Single).WithLevel(16).Build();
        var legacy = new ChartBuilder().WithType(ChartType.Single).WithLevel(18).Build();
        var ctx = new RecommendedChartsContext()
            .WithCompetitiveLevel(20)
            .WithCharts(pinned, legacy);
        ctx.Mediator.Setup(m => m.Send(It.IsAny<GetTierListQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                new SongTierListEntry("Popularity", pinned.Id, TierListCategory.Easy, 0),
                new SongTierListEntry("Popularity", legacy.Id, TierListCategory.Easy, 0)
            });

        var result = (await ctx.Saga.Handle(new GetRecommendedChartsQuery(ChartType: null, LevelOffset: 0,
                LevelWindow: RecommendationLevelWindow.Static(15, 16)),
            CancellationToken.None)).ToArray();

        Assert.Contains(result,
            r => (string)r.Category == RecommendationCategories.FillScores && r.ChartId == pinned.Id);
        Assert.DoesNotContain(result,
            r => (string)r.Category == RecommendationCategories.FillScores && r.ChartId == legacy.Id);
    }

    [Fact]
    [Trait("Verifies", "SUGGEST-006")]
    [Trait("Verifies", "SUGGEST-011")]
    public async Task StaticLevelWindowReplacesRevisitOldScoresLegacyBand()
    {
        var chart = new ChartBuilder().WithType(ChartType.Single).WithLevel(16).Build();
        var ctx = new RecommendedChartsContext()
            .WithCompetitiveLevel(20)
            .WithCharts(chart)
            .WithScores(Score(chart.Id, 950000));
        ctx.Mediator.Setup(m => m.Send(It.IsAny<GetMyRelativeTierListQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { new SongTierListEntry("Relative", chart.Id, TierListCategory.Underrated, 0) });

        var result = (await ctx.Saga.Handle(new GetRecommendedChartsQuery(ChartType: null, LevelOffset: 0,
                LevelWindow: RecommendationLevelWindow.Static(15, 16)),
            CancellationToken.None)).ToArray();

        Assert.Contains(result,
            r => (string)r.Category == RecommendationCategories.RevisitOldScores && r.ChartId == chart.Id);
        ctx.Mediator.Verify(m => m.Send(It.Is<GetMyRelativeTierListQuery>(q => (int)q.Level == 16),
            It.IsAny<CancellationToken>()), Times.AtLeastOnce);
    }

    [Fact]
    [Trait("Verifies", "SUGGEST-006")]
    [Trait("Verifies", "SUGGEST-010")]
    public async Task StaticLevelWindowFiltersImproveTop50()
    {
        var inWindow = new ChartBuilder().WithType(ChartType.Single).WithLevel(20).Build();
        var outside = new ChartBuilder().WithType(ChartType.Single).WithLevel(15).Build();
        var ctx = new RecommendedChartsContext().WithCharts(inWindow, outside);
        ctx.Mediator.Setup(m => m.Send(It.IsAny<GetTop50CompetitiveQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { Score(inWindow.Id, 980000), Score(outside.Id, 980000) });

        var result = (await ctx.Saga.Handle(new GetRecommendedChartsQuery(ChartType: null, LevelOffset: 0,
                LevelWindow: RecommendationLevelWindow.Static(18, 22)),
            CancellationToken.None)).ToArray();

        Assert.Contains(result,
            r => (string)r.Category == RecommendationCategories.ImproveTop50 && r.ChartId == inWindow.Id);
        Assert.DoesNotContain(result,
            r => (string)r.Category == RecommendationCategories.ImproveTop50 && r.ChartId == outside.Id);
    }

    [Fact]
    [Trait("Verifies", "SUGGEST-013")]
    public async Task PumbilityPushRanksChartsByProjectedGainAndStampsTheGain()
    {
        var big = new ChartBuilder().WithType(ChartType.Single).WithLevel(21).Build();
        var small = new ChartBuilder().WithType(ChartType.Single).WithLevel(20).Build();
        var ctx = new RecommendedChartsContext()
            .WithCharts(big, small)
            .WithPumbilityGains((small.Id, 7), (big.Id, 42));

        var result = (await ctx.Saga.Handle(new GetRecommendedChartsQuery(ChartType: null, LevelOffset: 0,
                Categories: new HashSet<RecommendationCategory> { RecommendationCategory.PushPumbility }),
            CancellationToken.None)).ToArray();

        var pushes = result.Where(r => (string)r.Category == RecommendationCategories.PushPumbility).ToArray();
        Assert.Equal(new[] { big.Id, small.Id }, pushes.Select(p => p.ChartId).ToArray());
        Assert.Equal("+42", pushes[0].ChartDetails);
    }

    [Fact]
    [Trait("Verifies", "SUGGEST-013")]
    [Trait("Verifies", "SUGGEST-024")]
    public async Task PumbilityPushDealsAFreshHandFromTheTopPoolNotAlwaysTheSameTwelve()
    {
        var charts = Enumerable.Range(1, 13)
            .Select(i => (Chart: new ChartBuilder().WithType(ChartType.Single).WithLevel(20).Build(),
                Gain: (double)i))
            .ToArray();
        var ctx = new RecommendedChartsContext()
            .WithCharts(charts.Select(c => c.Chart).ToArray())
            .WithPumbilityGains(charts.Select(c => (c.Chart.Id, c.Gain)).ToArray());
        var key = 1000;
        ctx.Random.Setup(r => r.Next(It.IsAny<int>())).Returns(() => key--);

        var result = (await ctx.Saga.Handle(new GetRecommendedChartsQuery(ChartType: null, LevelOffset: 0,
                Categories: new HashSet<RecommendationCategory> { RecommendationCategory.PushPumbility }),
            CancellationToken.None)).ToArray();

        var topGainer = charts.Single(c => c.Gain == 13).Chart.Id;
        Assert.Equal(12, result.Length);
        Assert.DoesNotContain(result, r => r.ChartId == topGainer);
        Assert.Equal("+12", result[0].ChartDetails);
    }

    [Fact]
    [Trait("Verifies", "SUGGEST-013")]
    public async Task PumbilityPushTruncatesTheStampedGainSoItIsNeverOverstated()
    {
        var chart = new ChartBuilder().WithType(ChartType.Single).WithLevel(21).Build();
        var ctx = new RecommendedChartsContext()
            .WithCharts(chart)
            .WithPumbilityGains((chart.Id, 36.7));

        var result = (await ctx.Saga.Handle(new GetRecommendedChartsQuery(ChartType: null, LevelOffset: 0,
                Categories: new HashSet<RecommendationCategory> { RecommendationCategory.PushPumbility }),
            CancellationToken.None)).ToArray();

        Assert.Equal("+36", Assert.Single(result).ChartDetails);
    }

    [Fact]
    [Trait("Verifies", "SUGGEST-013")]
    public async Task PumbilityPushExcludesHiddenChartsAndNonPositiveGains()
    {
        var gainer = new ChartBuilder().WithType(ChartType.Single).WithLevel(21).Build();
        var hidden = new ChartBuilder().WithType(ChartType.Single).WithLevel(21).Build();
        var zeroGain = new ChartBuilder().WithType(ChartType.Single).WithLevel(21).Build();
        var ctx = new RecommendedChartsContext()
            .WithCharts(gainer, hidden, zeroGain)
            .WithPumbilityGains((gainer.Id, 30), (hidden.Id, 25), (zeroGain.Id, 0))
            .WithFeedback(new SuggestionFeedbackRecord(Name.From(RecommendationCategories.PushPumbility),
                Name.From("NotInterested"), Notes: "", ShouldHide: true, IsPositive: false, ChartId: hidden.Id));

        var result = (await ctx.Saga.Handle(new GetRecommendedChartsQuery(ChartType: null, LevelOffset: 0,
                Categories: new HashSet<RecommendationCategory> { RecommendationCategory.PushPumbility }),
            CancellationToken.None)).ToArray();

        Assert.Contains(result,
            r => (string)r.Category == RecommendationCategories.PushPumbility && r.ChartId == gainer.Id);
        Assert.DoesNotContain(result, r => r.ChartId == hidden.Id);
        Assert.DoesNotContain(result, r => r.ChartId == zeroGain.Id);
    }

    private static readonly HashSet<RecommendationCategory> HotStreakOnly = new() { RecommendationCategory.HotStreak };

    private static ScoreHighlightRecord Improver(Guid chartId, double daysAgo) =>
        new(chartId, Guid.NewGuid(), Now.AddDays(-daysAgo), HighlightFlags.CompetitiveImprover, 20, null);

    private static ChartSimilarityRecord Edge(Guid chartId, double score) =>
        new(chartId, score, score, score, Array.Empty<ChartSharedBadgeRecord>());

    [Fact]
    [Trait("Verifies", "SUGGEST-016")]
    public async Task HotStreakExpandsSeedsThroughSimilarityWithSeedProvenance()
    {
        var seed = new ChartBuilder().WithType(ChartType.Single).WithLevel(20).Build();
        var match = new ChartBuilder().WithType(ChartType.Single).WithLevel(20).Build();
        var nearMiss = new ChartBuilder().WithType(ChartType.Single).WithLevel(20).Build();
        var ctx = new RecommendedChartsContext()
            .WithCharts(seed, match, nearMiss)
            .WithHighlights(Improver(seed.Id, daysAgo: 2))
            .WithRankings((seed.Id, 0.94))
            .WithSimilar(seed.Id, Edge(match.Id, 0.8), Edge(nearMiss.Id, 0.4));

        var result = (await ctx.Saga.Handle(new GetRecommendedChartsQuery(ChartType: null, LevelOffset: 0,
                Categories: HotStreakOnly, HotStreak: new HotStreakOptions()),
            CancellationToken.None)).ToArray();

        var rec = Assert.Single(result);
        Assert.Equal(RecommendationCategories.HotStreak, (string)rec.Category);
        Assert.Equal(match.Id, rec.ChartId);
        Assert.Equal(seed.Id, rec.SeedChartId);
        Assert.Equal(0.94, rec.SeedPeerRanking);
    }

    [Fact]
    [Trait("Verifies", "SUGGEST-015")]
    public async Task HotStreakSeedsBelowThePeersBarAreDropped()
    {
        var seed = new ChartBuilder().WithType(ChartType.Single).WithLevel(20).Build();
        var match = new ChartBuilder().WithType(ChartType.Single).WithLevel(20).Build();
        var ctx = new RecommendedChartsContext()
            .WithCharts(seed, match)
            .WithHighlights(Improver(seed.Id, daysAgo: 2))
            .WithRankings((seed.Id, 0.5))
            .WithSimilar(seed.Id, Edge(match.Id, 0.8));

        var result = (await ctx.Saga.Handle(new GetRecommendedChartsQuery(ChartType: null, LevelOffset: 0,
                Categories: HotStreakOnly, HotStreak: new HotStreakOptions(PeerPercentile: 80)),
            CancellationToken.None)).ToArray();

        Assert.Empty(result);
    }

    [Fact]
    [Trait("Verifies", "SUGGEST-015")]
    public async Task HotStreakZeroBarSkipsCohortReadsAndCarriesNoRanking()
    {
        var seed = new ChartBuilder().WithType(ChartType.Single).WithLevel(20).Build();
        var match = new ChartBuilder().WithType(ChartType.Single).WithLevel(20).Build();
        var ctx = new RecommendedChartsContext()
            .WithCharts(seed, match)
            .WithHighlights(Improver(seed.Id, daysAgo: 2))
            .WithSimilar(seed.Id, Edge(match.Id, 0.8));

        var result = (await ctx.Saga.Handle(new GetRecommendedChartsQuery(ChartType: null, LevelOffset: 0,
                Categories: HotStreakOnly, HotStreak: new HotStreakOptions(PeerPercentile: 0)),
            CancellationToken.None)).ToArray();

        var rec = Assert.Single(result);
        Assert.Null(rec.SeedPeerRanking);
        ctx.Peers.Verify(p => p.GetStandings(It.IsAny<Guid>(), It.IsAny<MixEnum>(),
            It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<PeerSourceSelection?>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "SUGGEST-015")]
    public async Task HotStreakWithNoPeersAtAllAppliesNoBar()
    {
        var seed = new ChartBuilder().WithType(ChartType.Single).WithLevel(20).Build();
        var match = new ChartBuilder().WithType(ChartType.Single).WithLevel(20).Build();
        var ctx = new RecommendedChartsContext()
            .WithCharts(seed, match)
            .WithHighlights(Improver(seed.Id, daysAgo: 2))
            .WithSimilar(seed.Id, Edge(match.Id, 0.8));

        var result = (await ctx.Saga.Handle(new GetRecommendedChartsQuery(ChartType: null, LevelOffset: 0,
                Categories: HotStreakOnly, HotStreak: new HotStreakOptions(PeerPercentile: 80)),
            CancellationToken.None)).ToArray();

        var rec = Assert.Single(result);
        Assert.Equal(match.Id, rec.ChartId);
        Assert.Null(rec.SeedPeerRanking);
    }

    [Fact]
    [Trait("Verifies", "SUGGEST-016")]
    public async Task HotStreakPushFloorDropsTargetsBelowThePoolsTwentyFifthPercentile()
    {
        var seed = new ChartBuilder().WithType(ChartType.Single).WithLevel(21).Build();
        var atFloor = new ChartBuilder().WithType(ChartType.Single).WithLevel(20).Build();
        var belowFloor = new ChartBuilder().WithType(ChartType.Single).WithLevel(19).Build();
        var pool = new[]
        {
            new ChartBuilder().WithType(ChartType.Single).WithLevel(20).Build(),
            new ChartBuilder().WithType(ChartType.Single).WithLevel(20).Build(),
            new ChartBuilder().WithType(ChartType.Single).WithLevel(21).Build(),
            new ChartBuilder().WithType(ChartType.Single).WithLevel(22).Build()
        };
        var ctx = new RecommendedChartsContext()
            .WithCharts(pool.Concat(new[] { seed, atFloor, belowFloor }).ToArray())
            .WithHighlights(Improver(seed.Id, daysAgo: 2))
            .WithCompetitivePool(pool.Select(p => Score(p.Id, 980000)).ToArray())
            .WithSimilar(seed.Id, Edge(belowFloor.Id, 0.9), Edge(atFloor.Id, 0.8));

        var result = (await ctx.Saga.Handle(new GetRecommendedChartsQuery(ChartType: null, LevelOffset: 0,
                Categories: HotStreakOnly, HotStreak: new HotStreakOptions(PeerPercentile: 0)),
            CancellationToken.None)).ToArray();

        Assert.Equal(atFloor.Id, Assert.Single(result).ChartId);
    }

    [Fact]
    [Trait("Verifies", "SUGGEST-016")]
    public async Task HotStreakPassedTargetsOnlyReturnWhenTheOutdatedToggleAdmitsThem()
    {
        var seed = new ChartBuilder().WithType(ChartType.Single).WithLevel(20).Build();
        var oldScore = new ChartBuilder().WithType(ChartType.Single).WithLevel(20).Build();
        var freshScore = new ChartBuilder().WithType(ChartType.Single).WithLevel(20).Build();
        var padding = Enumerable.Range(0, 8)
            .Select(_ => new RecordedPhoenixScore(Guid.NewGuid(), 950000, PhoenixPlate.SuperbGame, false,
                Now.AddDays(-1)))
            .ToArray();
        var scores = padding.Concat(new[]
        {
            new RecordedPhoenixScore(oldScore.Id, 900000, PhoenixPlate.SuperbGame, false, Now.AddDays(-900)),
            new RecordedPhoenixScore(freshScore.Id, 900000, PhoenixPlate.SuperbGame, false, Now.AddDays(-1))
        }).ToArray();
        var ctx = new RecommendedChartsContext()
            .WithCharts(seed, oldScore, freshScore)
            .WithScores(scores)
            .WithHighlights(Improver(seed.Id, daysAgo: 2))
            .WithSimilar(seed.Id, Edge(oldScore.Id, 0.9), Edge(freshScore.Id, 0.8));

        var withToggle = (await ctx.Saga.Handle(new GetRecommendedChartsQuery(ChartType: null, LevelOffset: 0,
                Categories: HotStreakOnly,
                HotStreak: new HotStreakOptions(PeerPercentile: 0, IncludeOutdatedScores: true)),
            CancellationToken.None)).ToArray();
        var withoutToggle = (await ctx.Saga.Handle(new GetRecommendedChartsQuery(ChartType: null, LevelOffset: 0,
                Categories: HotStreakOnly,
                HotStreak: new HotStreakOptions(PeerPercentile: 0, IncludeOutdatedScores: false)),
            CancellationToken.None)).ToArray();

        Assert.Equal(oldScore.Id, Assert.Single(withToggle).ChartId);
        Assert.Empty(withoutToggle);
    }

    [Fact]
    [Trait("Verifies", "SUGGEST-016")]
    public async Task HotStreakAttributesASharedTargetToTheNewestSeedOnly()
    {
        var newerSeed = new ChartBuilder().WithType(ChartType.Single).WithLevel(20).Build();
        var olderSeed = new ChartBuilder().WithType(ChartType.Single).WithLevel(20).Build();
        var shared = new ChartBuilder().WithType(ChartType.Single).WithLevel(20).Build();
        var ctx = new RecommendedChartsContext()
            .WithCharts(newerSeed, olderSeed, shared)
            .WithHighlights(Improver(newerSeed.Id, daysAgo: 1), Improver(olderSeed.Id, daysAgo: 5))
            .WithSimilar(newerSeed.Id, Edge(shared.Id, 0.7))
            .WithSimilar(olderSeed.Id, Edge(shared.Id, 0.9));

        var result = (await ctx.Saga.Handle(new GetRecommendedChartsQuery(ChartType: null, LevelOffset: 0,
                Categories: HotStreakOnly, HotStreak: new HotStreakOptions(PeerPercentile: 0)),
            CancellationToken.None)).ToArray();

        var rec = Assert.Single(result);
        Assert.Equal(shared.Id, rec.ChartId);
        Assert.Equal(newerSeed.Id, rec.SeedChartId);
    }

    [Fact]
    [Trait("Verifies", "SUGGEST-016")]
    [Trait("Verifies", "SUGGEST-021")]
    public async Task HotStreakHonorsItsVetoCategoryAndPassesTheWindowThrough()
    {
        var seed = new ChartBuilder().WithType(ChartType.Single).WithLevel(20).Build();
        var vetoed = new ChartBuilder().WithType(ChartType.Single).WithLevel(20).Build();
        var ctx = new RecommendedChartsContext()
            .WithCharts(seed, vetoed)
            .WithHighlights(Improver(seed.Id, daysAgo: 2))
            .WithSimilar(seed.Id, Edge(vetoed.Id, 0.9))
            .WithFeedback(new SuggestionFeedbackRecord(Name.From(RecommendationCategories.HotStreak),
                Name.From("NotInterested"), Notes: "", ShouldHide: true, IsPositive: false, ChartId: vetoed.Id));

        var result = (await ctx.Saga.Handle(new GetRecommendedChartsQuery(ChartType: null, LevelOffset: 0,
                Categories: HotStreakOnly,
                HotStreak: new HotStreakOptions(PeerPercentile: 0, LookbackDays: null)),
            CancellationToken.None)).ToArray();

        Assert.Empty(result);
        ctx.Highlights.Verify(h => h.GetNewestHighlights(MixEnum.Phoenix, It.IsAny<Guid>(),
            HighlightFlags.CompetitiveImprover, null, It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "SUGGEST-014")]
    public async Task HotStreakFallsBackToTheCompetitivePoolWhenNoFlagSeedSurvives()
    {
        var newerSeed = new ChartBuilder().WithType(ChartType.Single).WithLevel(20).Build();
        var olderSeed = new ChartBuilder().WithType(ChartType.Single).WithLevel(20).Build();
        var match = new ChartBuilder().WithType(ChartType.Single).WithLevel(20).Build();
        var ctx = new RecommendedChartsContext()
            .WithCharts(newerSeed, olderSeed, match)
            .WithCompetitivePool(
                new RecordedPhoenixScore(olderSeed.Id, 990000, PhoenixPlate.SuperbGame, false, Now.AddDays(-300)),
                new RecordedPhoenixScore(newerSeed.Id, 985000, PhoenixPlate.SuperbGame, false, Now.AddDays(-100)))
            .WithSimilar(newerSeed.Id, Edge(match.Id, 0.8));

        var result = (await ctx.Saga.Handle(new GetRecommendedChartsQuery(ChartType: null, LevelOffset: 0,
                Categories: HotStreakOnly, HotStreak: new HotStreakOptions(PeerPercentile: 0, LookbackDays: 30)),
            CancellationToken.None)).ToArray();

        var rec = Assert.Single(result);
        Assert.Equal(match.Id, rec.ChartId);
        Assert.Equal(newerSeed.Id, rec.SeedChartId);
        Assert.True(rec.SeedIsFallback);
    }

    [Fact]
    [Trait("Verifies", "SUGGEST-015")]
    public async Task HotStreakFallbackStillRespectsThePeersBar()
    {
        var seed = new ChartBuilder().WithType(ChartType.Single).WithLevel(20).Build();
        var match = new ChartBuilder().WithType(ChartType.Single).WithLevel(20).Build();
        var ctx = new RecommendedChartsContext()
            .WithCharts(seed, match)
            .WithCompetitivePool(Score(seed.Id, 985000))
            .WithRankings((seed.Id, 0.5))
            .WithSimilar(seed.Id, Edge(match.Id, 0.8));

        var result = (await ctx.Saga.Handle(new GetRecommendedChartsQuery(ChartType: null, LevelOffset: 0,
                Categories: HotStreakOnly, HotStreak: new HotStreakOptions(PeerPercentile: 80)),
            CancellationToken.None)).ToArray();

        Assert.Empty(result);
    }

    [Fact]
    [Trait("Verifies", "SUGGEST-014")]
    public async Task HotStreakFlagSeedsSuppressTheFallback()
    {
        var flaggedSeed = new ChartBuilder().WithType(ChartType.Single).WithLevel(20).Build();
        var match = new ChartBuilder().WithType(ChartType.Single).WithLevel(20).Build();
        var ctx = new RecommendedChartsContext()
            .WithCharts(flaggedSeed, match)
            .WithHighlights(Improver(flaggedSeed.Id, daysAgo: 2))
            .WithCompetitivePool(Score(flaggedSeed.Id, 985000))
            .WithSimilar(flaggedSeed.Id, Edge(match.Id, 0.8));

        var result = (await ctx.Saga.Handle(new GetRecommendedChartsQuery(ChartType: null, LevelOffset: 0,
                Categories: HotStreakOnly, HotStreak: new HotStreakOptions(PeerPercentile: 0)),
            CancellationToken.None)).ToArray();

        Assert.False(Assert.Single(result).SeedIsFallback);
    }

    [Fact]
    [Trait("Verifies", "SUGGEST-016")]
    public async Task HotStreakSeedsNeverAppearAsAnotherSeedsTarget()
    {
        var newerSeed = new ChartBuilder().WithType(ChartType.Single).WithLevel(20).Build();
        var olderSeed = new ChartBuilder().WithType(ChartType.Single).WithLevel(20).Build();
        var fresh = Enumerable.Range(0, 8)
            .Select(_ => new RecordedPhoenixScore(Guid.NewGuid(), 950000, PhoenixPlate.SuperbGame, false,
                Now.AddDays(-1)))
            .ToArray();
        var poolScores = new[]
        {
            new RecordedPhoenixScore(newerSeed.Id, 985000, PhoenixPlate.SuperbGame, false, Now.AddDays(-1)),
            new RecordedPhoenixScore(olderSeed.Id, 990000, PhoenixPlate.SuperbGame, false, Now.AddDays(-900))
        };
        var ctx = new RecommendedChartsContext()
            .WithCharts(newerSeed, olderSeed)
            .WithScores(fresh.Concat(poolScores).ToArray())
            .WithCompetitivePool(poolScores)
            .WithSimilar(newerSeed.Id, Edge(olderSeed.Id, 0.9));

        var result = (await ctx.Saga.Handle(new GetRecommendedChartsQuery(ChartType: null, LevelOffset: 0,
                Categories: HotStreakOnly,
                HotStreak: new HotStreakOptions(PeerPercentile: 0, IncludeOutdatedScores: true)),
            CancellationToken.None)).ToArray();

        Assert.Empty(result);
    }

    [Fact]
    [Trait("Verifies", "SUGGEST-014")]
    public async Task HotStreakNeverRunsForNullCategoriesCallers()
    {
        var ctx = new RecommendedChartsContext();

        await ctx.Saga.Handle(new GetRecommendedChartsQuery(ChartType: null, LevelOffset: 0),
            CancellationToken.None);

        ctx.Highlights.Verify(h => h.GetNewestHighlights(It.IsAny<MixEnum>(), It.IsAny<Guid>(),
                It.IsAny<HighlightFlags>(), It.IsAny<DateTimeOffset?>(), It.IsAny<int>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    private static readonly HashSet<RecommendationCategory> ToDoOnly = new() { RecommendationCategory.ToDo };

    private static Chart Marked(string song, ChartType type, int level, MixEnum mix = MixEnum.Phoenix2) =>
        new ChartBuilder().WithMix(mix).WithSongName(song).WithType(type).WithLevel(level).Build();

    private static Chart[] ManyMarked(int count, string song = "Song") => Enumerable.Range(0, count)
        .Select(i => Marked($"{song} {i:00}", ChartType.Single, 20)).ToArray();

    [Fact]
    [Trait("Verifies", "SUGGEST-025")]
    public async Task ToDoListsTheMarkedChartsTheMixHoldsHighestLevelFirstThenByName()
    {
        var conflict = Marked("Conflict", ChartType.Single, 21);
        var altale = Marked("altale", ChartType.Double, 21);
        var kugutsu = Marked("Kugutsu", ChartType.Single, 25);
        var fourNtDouble = Marked("4NT", ChartType.Double, 19);
        var fourNtSingle = Marked("4NT", ChartType.Single, 19);
        var elsewhere = Marked("Uh-Heung", ChartType.Double, 22);
        var favorite = Marked("Halcyon", ChartType.Double, 20);
        var ctx = new RecommendedChartsContext(mix: MixEnum.Phoenix2)
            .WithCharts(favorite, conflict, altale, kugutsu, fourNtDouble, fourNtSingle)
            .WithToDo(conflict, elsewhere, fourNtDouble, altale, conflict, kugutsu, fourNtSingle)
            .WithFavorite(favorite);

        var result = await ctx.ToDo();

        Assert.Equal(new[] { kugutsu.Id, altale.Id, conflict.Id, fourNtSingle.Id, fourNtDouble.Id },
            result.Select(r => r.ChartId));
        Assert.All(result, r => Assert.Equal(RecommendationCategories.ToDo, (string)r.Category));
    }

    [Fact]
    [Trait("Verifies", "SUGGEST-025")]
    public async Task ToDoLeavesOutAPassedChartAndKeepsABrokenOne()
    {
        var passed = Marked("Halcyon", ChartType.Double, 20);
        var broken = Marked("Uh-Heung", ChartType.Double, 22);
        var unplayed = Marked("Altale", ChartType.Double, 21);
        var ctx = new RecommendedChartsContext(mix: MixEnum.Phoenix2)
            .WithCharts(passed, broken, unplayed)
            .WithToDo(passed, broken, unplayed)
            .WithScores(Score(passed.Id, 981_770), Score(broken.Id, 871_204) with { IsBroken = true });

        Assert.Equal(new[] { broken.Id, unplayed.Id }, (await ctx.ToDo()).Select(r => r.ChartId));
    }

    [Fact]
    [Trait("Verifies", "SUGGEST-025")]
    public async Task WithIncludePassedToDoListsThePassedOnesAfterTheOthers()
    {
        var single = Marked("Conflict", ChartType.Single, 21);
        var passed = Marked("Achluoias", ChartType.Single, 22);
        var passedLower = Marked("Baroque Virus", ChartType.Single, 21);
        var doubles = Marked("Wire Shock", ChartType.Double, 20);
        var ctx = new RecommendedChartsContext(mix: MixEnum.Phoenix2)
            .WithCharts(single, passed, passedLower, doubles)
            .WithToDo(passedLower, single, passed, doubles)
            .WithScores(Score(passed.Id, 981_770), Score(passedLower.Id, 941_112));

        Assert.Equal(new[] { single.Id, doubles.Id, passed.Id, passedLower.Id },
            (await ctx.ToDo(includePassed: true)).Select(r => r.ChartId));
    }

    [Theory]
    [InlineData(12, 12, false)]
    [InlineData(13, 12, true)]
    [InlineData(40, 12, true)]
    [Trait("Verifies", "SUGGEST-024")]
    [Trait("Verifies", "SUGGEST-025")]
    public async Task ToDoListsTwelveAndSaysWhenTheyWereDrawnFromMore(int marked, int listed, bool drawnFromMore)
    {
        var charts = ManyMarked(marked);
        var ctx = new RecommendedChartsContext(mix: MixEnum.Phoenix2).WithCharts(charts).WithToDo(charts);

        var result = await ctx.ToDo();

        Assert.Equal(listed, result.Length);
        Assert.All(result, r => Assert.Equal(drawnFromMore, r.DrawnFromMore));
    }

    [Fact]
    [Trait("Verifies", "SUGGEST-024")]
    [Trait("Verifies", "SUGGEST-025")]
    public async Task EachPickOfMoreThanTwelveDealsAFreshHandInTheSameOrder()
    {
        var charts = ManyMarked(40);
        var ctx = new RecommendedChartsContext(mix: MixEnum.Phoenix2).WithCharts(charts).WithToDo(charts);
        var (key, step) = (1000, 1);
        ctx.Random.Setup(r => r.Next(It.IsAny<int>())).Returns(() => key += step);

        var first = await ctx.ToDo();
        step = -1;
        var second = await ctx.ToDo();

        Assert.Equal(charts.Take(12).Select(c => c.Id), first.Select(r => r.ChartId));
        Assert.Equal(charts.TakeLast(12).Select(c => c.Id), second.Select(r => r.ChartId));
    }

    [Theory]
    [InlineData(30, 10, 12)]
    [InlineData(5, 20, 5)]
    [Trait("Verifies", "SUGGEST-025")]
    public async Task APassedChartOnlyTakesAPlaceTheOthersLeave(int unpassed, int passed, int unpassedListed)
    {
        var toPass = ManyMarked(unpassed, "To pass");
        var done = ManyMarked(passed, "Done");
        var ctx = new RecommendedChartsContext(mix: MixEnum.Phoenix2)
            .WithCharts(done.Concat(toPass).ToArray())
            .WithToDo(done.Concat(toPass).ToArray())
            .WithScores(done.Select(c => Score(c.Id, 981_770)).ToArray());

        var result = (await ctx.ToDo(includePassed: true)).Select(r => r.ChartId).ToArray();

        Assert.Equal(12, result.Length);
        Assert.All(result.Take(unpassedListed), id => Assert.Contains(toPass, c => c.Id == id));
        Assert.All(result.Skip(unpassedListed), id => Assert.Contains(done, c => c.Id == id));
    }

    [Theory]
    [MemberData(nameof(OwnDoubles))]
    [Trait("Verifies", "SUGGEST-005")]
    [Trait("Verifies", "SUGGEST-025")]
    public async Task ToDoOnDoublesListsTheMarksOnTheMixsOwnDoubles(MixEnum mix, ChartType doubles)
    {
        var single = Marked("Conflict", ChartType.Single, 21, mix);
        var ownDouble = Marked("Altale", doubles, 21, mix);
        var ctx = new RecommendedChartsContext(mix: mix).WithCharts(single, ownDouble).WithToDo(single, ownDouble);

        Assert.Equal(new[] { ownDouble.Id, single.Id }, (await ctx.ToDo()).Select(r => r.ChartId));
        Assert.Equal(ownDouble.Id, Assert.Single(await ctx.ToDo(chartType: ChartType.Double)).ChartId);
        Assert.Equal(single.Id, Assert.Single(await ctx.ToDo(chartType: ChartType.Single)).ChartId);
    }

    [Fact]
    [Trait("Verifies", "SUGGEST-006")]
    [Trait("Verifies", "SUGGEST-018")]
    [Trait("Verifies", "SUGGEST-025")]
    public async Task ToDoDrawsItsTwelveFromInsideTheLevelWindowAndTheHardmodeList()
    {
        var inside = ManyMarked(3);
        var ordinary = ManyMarked(20, "Ordinary");
        var tooHard = Enumerable.Range(0, 20).Select(i => Marked($"Too hard {i}", ChartType.Single, 24)).ToArray();
        var all = tooHard.Concat(ordinary).Concat(inside).ToArray();
        var ctx = new RecommendedChartsContext(mix: MixEnum.Phoenix2)
            .WithCharts(all)
            .WithToDo(all)
            .WithHardmodeCharts(tooHard.Concat(inside).ToArray());

        var result = await ctx.ToDo(window: RecommendationLevelWindow.Static(19, 21), hardmodeOnly: true);

        Assert.Equal(inside.Select(c => c.Id), result.Select(r => r.ChartId));
        Assert.All(result, r => Assert.False(r.DrawnFromMore));
    }

    [Fact]
    [Trait("Verifies", "GHOST-002")]
    [Trait("Verifies", "SUGGEST-025")]
    public async Task ToDoNeverAsksForAMarkedChartByItsIdWhichWouldBringAGhostBack()
    {
        var ordinary = Marked("Conflict", ChartType.Single, 21);
        Chart ghost = new ChartBuilder().WithMix(MixEnum.Phoenix2).WithLevel(23).AsGhost();
        var ctx = new RecommendedChartsContext(mix: MixEnum.Phoenix2).WithCharts(ordinary).WithToDo(ordinary, ghost);
        ctx.Mediator.Setup(m => m.Send(It.Is<GetChartsQuery>(q => q.ChartIds != null || q.IncludeGhosts),
            It.IsAny<CancellationToken>())).ReturnsAsync(new[] { ordinary, ghost });

        Assert.Equal(ordinary.Id, Assert.Single(await ctx.ToDo()).ChartId);
    }

    private static Chart NeedsTheLink(ChartType type, int level) => new ChartBuilder().WithMix(MixEnum.Phoenix2)
        .WithSongName("Skybound").WithChannel(Channel.RiseVol1).WithType(type).WithLevel(level);

    private static Chart[] OpenToAll(int count, int level) => Enumerable.Range(0, count)
        .Select(i => new ChartBuilder().WithMix(MixEnum.Phoenix2).WithSongName($"Song {i}")
            .WithChannel(Channel.Original).WithType(ChartType.Single).WithLevel(level).Build()).ToArray();

    private static RecommendedChartsContext FillGapsBesideAChartThatNeedsTheLink(Chart needsLink, Chart[] others)
    {
        var ctx = new RecommendedChartsContext(mix: MixEnum.Phoenix2)
            .WithCompetitiveLevel(20)
            .WithCharts(others.Prepend(needsLink).ToArray());
        ctx.Mediator.Setup(m => m.Send(It.IsAny<GetTierListQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(others.Select(c => new SongTierListEntry("Pass Count", c.Id, TierListCategory.Easy, 0))
                .Prepend(new SongTierListEntry("Pass Count", needsLink.Id, TierListCategory.Overrated, 0)));
        return ctx;
    }

    [Fact]
    [Trait("Verifies", "SUGGEST-027")]
    public async Task WithoutTheLinkFillScoresTakesTheNextMostApproachableChartInstead()
    {
        var needsLink = NeedsTheLink(ChartType.Single, 18);
        var others = OpenToAll(6, 18);
        var ctx = FillGapsBesideAChartThatNeedsTheLink(needsLink, others);
        var key = 1000;
        ctx.Random.Setup(r => r.Next(It.IsAny<int>())).Returns(() => key--);

        Assert.Equal(new[] { others[5].Id, others[4].Id }, await ctx.PicksOf(RecommendationCategory.FillScores));
    }

    [Fact]
    [Trait("Verifies", "SUGGEST-027")]
    public async Task WithoutTheLinkPumbilityPushDrawsItsTwelveFromTheOthers()
    {
        var needsLink = NeedsTheLink(ChartType.Single, 20);
        var others = OpenToAll(12, 20);
        var ctx = new RecommendedChartsContext(mix: MixEnum.Phoenix2)
            .WithCharts(others.Prepend(needsLink).ToArray())
            .WithPumbilityGains(others.Select((c, i) => (c.Id, 12.0 - i)).Prepend((needsLink.Id, 100)).ToArray());

        Assert.Equal(others.Select(c => c.Id), await ctx.PicksOf(RecommendationCategory.PushPumbility));
    }

    [Fact]
    [Trait("Verifies", "SUGGEST-027")]
    public async Task WithoutTheLinkHotStreaksTargetsAreTheSeedsOtherMatches()
    {
        var needsLink = NeedsTheLink(ChartType.Single, 20);
        var charts = OpenToAll(5, 20);
        var ctx = new RecommendedChartsContext(mix: MixEnum.Phoenix2)
            .WithCharts(charts.Prepend(needsLink).ToArray())
            .WithHighlights(Improver(charts[0].Id, daysAgo: 2))
            .WithSimilar(charts[0].Id, charts.Skip(1).Select(c => Edge(c.Id, 0.8))
                .Prepend(Edge(needsLink.Id, 0.95)).ToArray());

        Assert.Equal(charts.Skip(1).Select(c => c.Id), await ctx.PicksOf(RecommendationCategory.HotStreak));
    }

    [Fact]
    [Trait("Verifies", "SUGGEST-027")]
    public async Task WithoutTheLinkPushingTitleChartsPicksTheOthersAtTheTitlesLevel()
    {
        var needsLink = NeedsTheLink(ChartType.Single, 28);
        var others = OpenToAll(6, 28);
        var ctx = FillGapsBesideAChartThatNeedsTheLink(needsLink, others);

        Assert.Equal(others.Select(c => c.Id), await ctx.PicksOf(RecommendationCategory.PushLevel));
    }

    [Fact]
    [Trait("Verifies", "SUGGEST-027")]
    public async Task WithoutTheLinkAnSssPlusOnOneOfThoseChartsIsStillAPushAndNothingFails()
    {
        var needsLink = NeedsTheLink(ChartType.Single, 18);
        var ctx = FillGapsBesideAChartThatNeedsTheLink(needsLink, OpenToAll(6, 18))
            .WithScores(Score(needsLink.Id, 997_000));

        var picks = await ctx.PicksOf(RecommendationCategory.PushPGs, RecommendationCategory.FillScores);

        Assert.Contains(needsLink.Id, picks);
        Assert.Equal(3, picks.Length);
    }

    [Theory]
    [InlineData("True", false, true)]
    [InlineData(null, true, true)]
    [InlineData("False", true, false)]
    [InlineData(null, false, false)]
    [Trait("Verifies", "SUGGEST-027")]
    [Trait("Verifies", "CHANNEL-015")]
    public async Task TheSwitchThenADoubleInTheirScoresDecidesWhetherThoseChartsAreSuggested(string? saved,
        bool playedADouble, bool suggested)
    {
        var needsLink = NeedsTheLink(ChartType.Single, 18);
        var playedDouble = NeedsTheLink(ChartType.Double, 20);
        var ctx = FillGapsBesideAChartThatNeedsTheLink(needsLink, OpenToAll(6, 18).Append(playedDouble).ToArray());
        if (saved != null) ctx.WithSetting(RiseLink.SettingKey, saved);
        if (playedADouble) ctx.WithScores(Score(playedDouble.Id, 702_000) with { IsBroken = true });

        var picks = await ctx.PicksOf(RecommendationCategory.FillScores);

        Assert.Equal(suggested, picks.Contains(needsLink.Id));
        Assert.Equal(2, picks.Length);
    }

    [Fact]
    [Trait("Verifies", "SUGGEST-027")]
    public async Task ToDoKeepsAChartThatNeedsTheLinkBecauseThePlayerMarkedIt()
    {
        var needsLink = NeedsTheLink(ChartType.Double, 22);
        var other = OpenToAll(1, 20)[0];
        var ctx = new RecommendedChartsContext(mix: MixEnum.Phoenix2)
            .WithCharts(needsLink, other)
            .WithToDo(needsLink, other);

        Assert.Equal(new[] { needsLink.Id, other.Id }, await ctx.PicksOf(RecommendationCategory.ToDo));
        Assert.Equal(new[] { needsLink.Id, other.Id },
            await ctx.PicksOf(RecommendationCategory.ToDo, RecommendationCategory.FillScores));
    }

    [Fact]
    [Trait("Verifies", "SUGGEST-027")]
    public async Task TheSwitchIsOnlyReadWhereItCouldLeaveAChartOut()
    {
        var onPhoenix = new RecommendedChartsContext()
            .WithCharts(new ChartBuilder().WithChannel(Channel.KPop).WithType(ChartType.Single).WithLevel(18));
        await onPhoenix.PicksOf(RecommendationCategory.FillScores);
        var ownScores = FillGapsBesideAChartThatNeedsTheLink(NeedsTheLink(ChartType.Single, 18), OpenToAll(6, 18));
        await ownScores.PicksOf(RecommendationCategory.PushPGs, RecommendationCategory.ImproveTop50,
            RecommendationCategory.RevisitOldScores);
        await ownScores.PicksOf(RecommendationCategory.ToDo);

        foreach (var ctx in new[] { onPhoenix, ownScores })
            ctx.Mediator.Verify(m => m.Send(It.IsAny<GetUserUiSettingsQuery>(), It.IsAny<CancellationToken>()),
                Times.Never);
    }

    private sealed class RecommendedChartsContext
    {
        public Mock<IMediator> Mediator { get; } = new();
        public Mock<ICurrentUserAccessor> CurrentUser { get; } = new();
        public Mock<IFeedbackRepository> Users { get; } = new();
        public Mock<IPlayerStatsReader> Stats { get; } = new();
        public Mock<IScoreReader> Scores { get; } = new();
        public Mock<IWeeklyTournamentRepository> Weekly { get; } = new();
        public Mock<IChartListRepository> ChartList { get; } = new();
        public Mock<IRandomNumberGenerator> Random { get; } = new();
        public Mock<IScoreHighlightRepository> Highlights { get; } = new();
        public Mock<IPeerStandingReader> Peers { get; } = new();
        public Mock<IHardmodeChartReader> HardmodeCharts { get; } = new();
        public RecommendedChartsSaga Saga { get; }

        private readonly MixEnum _mix;
        private readonly List<SavedChartRecord> _marks = new();
        private Chart[] _charts = Array.Empty<Chart>();

        public RecommendedChartsContext(Guid? currentUserId = null, MixEnum mix = MixEnum.Phoenix)
        {
            _mix = mix;
            var userId = currentUserId ?? Guid.NewGuid();
            CurrentUser.SetupGet(u => u.User).Returns(new UserBuilder().WithId(userId).Build());
            Stats.Setup(s => s.GetStats(mix, userId, It.IsAny<CancellationToken>())).ReturnsAsync(ZeroStats(userId));
            Random.Setup(r => r.Next(It.IsAny<int>())).Returns(0);
            Mediator.Setup(m => m.Send(It.IsAny<GetTitleProgressQuery>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new[] { OneTitle() });
            Scores.Setup(s => s.GetBestScores(mix, It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(Array.Empty<RecordedPhoenixScore>());
            Mediator.Setup(m => m.Send(It.IsAny<GetChartsQuery>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(Array.Empty<Chart>());
            Mediator.Setup(m => m.Send(It.IsAny<GetUserUiSettingsQuery>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new Dictionary<string, string>());
            Mediator.Setup(m => m.Send(It.IsAny<GetMyRelativeTierListQuery>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(Array.Empty<SongTierListEntry>());
            Mediator.Setup(m => m.Send(It.IsAny<GetTierListQuery>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(Array.Empty<SongTierListEntry>());
            Mediator.Setup(m => m.Send(It.IsAny<GetTop50CompetitiveQuery>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(Array.Empty<RecordedPhoenixScore>());
            Mediator.Setup(m => m.Send(It.IsAny<ProjectPumbilityGainsQuery>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(EmptyProjection());
            Users.Setup(u => u.GetFeedback(userId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(Array.Empty<SuggestionFeedbackRecord>());
            Weekly.Setup(w => w.GetWeeklyCharts(mix, It.IsAny<CancellationToken>()))
                .ReturnsAsync(Array.Empty<WeeklyTournamentChart>());
            Highlights.Setup(h => h.GetNewestHighlights(It.IsAny<MixEnum>(), It.IsAny<Guid>(),
                    It.IsAny<HighlightFlags>(), It.IsAny<DateTimeOffset?>(), It.IsAny<int>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(Array.Empty<ScoreHighlightRecord>());
            Mediator.Setup(m => m.Send(It.IsAny<GetTop50ForPlayerQuery>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(Array.Empty<RecordedPhoenixScore>());
            Mediator.Setup(m => m.Send(It.IsAny<GetSimilarChartsQuery>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(Array.Empty<ChartSimilarityRecord>());
            Peers.Setup(p => p.GetStandings(It.IsAny<Guid>(), It.IsAny<MixEnum>(),
                    It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<PeerSourceSelection?>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(new Dictionary<Guid, PeerStanding>());

            HardmodeCharts.Setup(h => h.GetQualifyingCharts(It.IsAny<MixEnum>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(Array.Empty<HardmodeChartEntry>());
            Saga = new RecommendedChartsSaga(Mediator.Object, CurrentUser.Object, Users.Object, Stats.Object,
                Scores.Object, Weekly.Object, ChartList.Object,
                FakeDateTime.At(Now).Object, Random.Object, Highlights.Object, Peers.Object,
                HardmodeCharts.Object);
        }

        public RecommendedChartsContext WithHardmodeCharts(params Chart[] charts)
        {
            HardmodeCharts.Setup(h => h.GetQualifyingCharts(It.IsAny<MixEnum>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(charts.Select(c => new HardmodeChartEntry(c.Id, c.Type, (int)c.Level, 0, 0, 40, 10))
                    .ToArray());
            return this;
        }

        public async Task<ILookup<string, ChartType>> Picks(ChartType? chartType)
        {
            var typeOf = _charts.ToDictionary(c => c.Id, c => c.Type);
            var categories = Enum.GetValues<RecommendationCategory>().ToHashSet();
            return (await Saga.Handle(new GetRecommendedChartsQuery(chartType, LevelOffset: 0, _mix, categories,
                    HotStreak: new HotStreakOptions(PeerPercentile: 0)), CancellationToken.None))
                .ToLookup(r => (string)r.Category, r => typeOf[r.ChartId]);
        }

        public async Task<Guid[]> PicksOf(params RecommendationCategory[] categories)
        {
            return (await Saga.Handle(new GetRecommendedChartsQuery(ChartType: null, LevelOffset: 0, _mix,
                    categories.ToHashSet(), HotStreak: new HotStreakOptions(PeerPercentile: 0)), CancellationToken.None))
                .Select(r => r.ChartId).ToArray();
        }

        public RecommendedChartsContext WithSetting(string key, string value)
        {
            Mediator.Setup(m => m.Send(new GetUserUiSettingsQuery(CurrentUser.Object.User.Id),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(new Dictionary<string, string> { [key] = value });
            return this;
        }

        public RecommendedChartsContext WithCharts(params Chart[] charts)
        {
            _charts = charts;
            Mediator.Setup(m => m.Send(It.IsAny<GetChartsQuery>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(charts);
            return this;
        }

        public RecommendedChartsContext WithScores(params RecordedPhoenixScore[] scores)
        {
            Scores.Setup(s => s.GetBestScores(_mix, It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(scores);
            return this;
        }

        public RecommendedChartsContext WithToDo(params Chart[] charts) => WithMarks(ChartListType.ToDo, charts);

        public RecommendedChartsContext WithFavorite(params Chart[] charts) =>
            WithMarks(ChartListType.Favorite, charts);

        private RecommendedChartsContext WithMarks(ChartListType list, Chart[] charts)
        {
            _marks.AddRange(charts.Select(c => new SavedChartRecord(list, c.Id)));
            ChartList.Setup(l => l.GetSavedChartsByUser(CurrentUser.Object.User.Id, It.IsAny<CancellationToken>()))
                .ReturnsAsync(_marks);
            return this;
        }

        public async Task<ChartRecommendation[]> ToDo(bool includePassed = false, ChartType? chartType = null,
            RecommendationLevelWindow? window = null, bool hardmodeOnly = false) =>
            (await Saga.Handle(new GetRecommendedChartsQuery(chartType, LevelOffset: 0, _mix, ToDoOnly, window,
                HardmodeOnly: hardmodeOnly, IncludePassed: includePassed), CancellationToken.None)).ToArray();

        public RecommendedChartsContext WithFeedback(params SuggestionFeedbackRecord[] feedback)
        {
            Users.Setup(u => u.GetFeedback(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(feedback);
            return this;
        }

        public RecommendedChartsContext WithPumbilityGains(params (Guid ChartId, double Gain)[] gains)
        {
            Mediator.Setup(m => m.Send(It.IsAny<ProjectPumbilityGainsQuery>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new PumbilityProjection(
                    new Dictionary<Guid, PhoenixScore>(),
                    gains.ToDictionary(g => g.ChartId, g => g.Gain),
                    new Dictionary<Guid, TierListCategory>()));
            return this;
        }

        public RecommendedChartsContext WithHighlights(params ScoreHighlightRecord[] rows)
        {
            Highlights.Setup(h => h.GetNewestHighlights(It.IsAny<MixEnum>(), It.IsAny<Guid>(),
                    It.IsAny<HighlightFlags>(), It.IsAny<DateTimeOffset?>(), It.IsAny<int>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(rows);
            return this;
        }

        public RecommendedChartsContext WithSimilar(Guid anchorChartId, params ChartSimilarityRecord[] edges)
        {
            Mediator.Setup(m => m.Send(It.Is<GetSimilarChartsQuery>(q => q.ChartId == anchorChartId),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(edges);
            return this;
        }

        private static PeerStanding StandingAt(double ranking) =>
            new(99, 99, (int)Math.Round((1 - ranking) * 100), 0, 0, Array.Empty<PeerStandingSource>(), null);

        public RecommendedChartsContext WithRankings(params (Guid ChartId, double Ranking)[] rankings)
        {
            Peers.Setup(p => p.GetStandings(It.IsAny<Guid>(), It.IsAny<MixEnum>(),
                    It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<PeerSourceSelection?>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(rankings.ToDictionary(r => r.ChartId, r => StandingAt(r.Ranking)));
            return this;
        }

        public RecommendedChartsContext WithCompetitivePool(params RecordedPhoenixScore[] pool)
        {
            Mediator.Setup(m => m.Send(It.IsAny<GetTop50CompetitiveQuery>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(pool);
            return this;
        }

        public RecommendedChartsContext WithCompetitivePoolsOf(params Chart[] charts)
        {
            foreach (var pool in charts.GroupBy(c => c.Type))
                Mediator.Setup(m => m.Send(It.Is<GetTop50CompetitiveQuery>(q => q.ChartType == pool.Key),
                        It.IsAny<CancellationToken>()))
                    .ReturnsAsync(pool.Select(c => Score(c.Id, 960_000)).ToArray());
            return this;
        }

        public RecommendedChartsContext WithCompetitiveLevel(double level)
        {
            Stats.Setup(s => s.GetStats(_mix, It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new PlayerStatsRecord(Guid.NewGuid(), TotalRating: 0, HighestLevel: 1,
                    ClearCount: 0, CoOpRating: 0, CoOpScore: 0, SkillRating: 0, SkillScore: 0,
                    SkillLevel: 0, SinglesRating: 0, SinglesScore: 0, SinglesLevel: 0,
                    DoublesRating: 0, DoublesScore: 0, DoublesLevel: 0,
                    CompetitiveLevel: level, SinglesCompetitiveLevel: level,
                    DoublesCompetitiveLevel: level));
            return this;
        }
    }

    private static TitleProgress OneTitle() =>
        new PhoenixTitleProgress(new PhoenixDifficultyTitle(Name.From("Lvl 28 Title"),
            DifficultyLevel.From(28), ratingRequired: 1));

    private static RecordedPhoenixScore Score(Guid chartId, int score) =>
        new(chartId, score, PhoenixPlate.SuperbGame, IsBroken: false,
            new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero));

    private static PumbilityProjection EmptyProjection() =>
        new(new Dictionary<Guid, PhoenixScore>(), new Dictionary<Guid, double>(),
            new Dictionary<Guid, TierListCategory>());

    private static PlayerStatsRecord ZeroStats(Guid userId) =>
        new(userId, TotalRating: 0, HighestLevel: 1, ClearCount: 0, CoOpRating: 0, CoOpScore: 0,
            SkillRating: 0, SkillScore: 0, SkillLevel: 0, SinglesRating: 0, SinglesScore: 0,
            SinglesLevel: 0, DoublesRating: 0, DoublesScore: 0, DoublesLevel: 0,
            CompetitiveLevel: 0, SinglesCompetitiveLevel: 0, DoublesCompetitiveLevel: 0);

    private static RecommendedChartsSaga BuildSaga(
        Guid? currentUserId = null,
        Mock<IMediator>? mediator = null,
        Mock<ICurrentUserAccessor>? currentUser = null,
        Mock<IFeedbackRepository>? users = null,
        Mock<IPlayerStatsReader>? stats = null,
        Mock<IScoreReader>? scores = null,
        Mock<IWeeklyTournamentRepository>? weeklyTournament = null,
        Mock<IChartListRepository>? chartList = null,
        Mock<IDateTimeOffsetAccessor>? dateTime = null,
        Mock<IRandomNumberGenerator>? random = null,
        Mock<IScoreHighlightRepository>? highlights = null)
    {
        currentUser ??= new Mock<ICurrentUserAccessor>();
        var id = currentUserId ?? Guid.NewGuid();
        currentUser.SetupGet(u => u.User).Returns(new UserBuilder().WithId(id).Build());
        mediator ??= new Mock<IMediator>();
        users ??= new Mock<IFeedbackRepository>();
        stats ??= new Mock<IPlayerStatsReader>();
        scores ??= new Mock<IScoreReader>();
        weeklyTournament ??= new Mock<IWeeklyTournamentRepository>();
        chartList ??= new Mock<IChartListRepository>();
        dateTime ??= FakeDateTime.At(Now);
        random ??= new Mock<IRandomNumberGenerator>();
        highlights ??= new Mock<IScoreHighlightRepository>();
        var hardmodeCharts = new Mock<IHardmodeChartReader>();
        hardmodeCharts.Setup(h => h.GetQualifyingCharts(It.IsAny<MixEnum>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<HardmodeChartEntry>());
        return new RecommendedChartsSaga(mediator.Object, currentUser.Object, users.Object, stats.Object,
            scores.Object, weeklyTournament.Object, chartList.Object, dateTime.Object,
            random.Object, highlights.Object, Mock.Of<IPeerStandingReader>(), hardmodeCharts.Object);
    }
}
