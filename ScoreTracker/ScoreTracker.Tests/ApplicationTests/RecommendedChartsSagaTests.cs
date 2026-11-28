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
        // GetPGPushes selects scores where score is non-null, != 1,000,000 (PG),
        // and LetterGrade == SSSPlus (>= 995,000). This is the only sub-method that
        // is fully deterministic; the rest are guarded by random or empty data.
        var sssPlusChart = new ChartBuilder().WithType(ChartType.Single).WithLevel(20).Build();
        var pgChart = new ChartBuilder().WithType(ChartType.Single).WithLevel(20).Build();
        var ctx = new RecommendedChartsContext()
            .WithCharts(sssPlusChart, pgChart)
            .WithScores(
                Score(sssPlusChart.Id, 999500),     // SSSPlus, not PG → eligible
                Score(pgChart.Id, 1000000));         // PG → excluded

        var result = (await ctx.Saga.Handle(
            new GetRecommendedChartsQuery(ChartType: null, LevelOffset: 0),
            CancellationToken.None)).ToArray();

        Assert.Contains(result, r => (string)r.Category == "Push PGs" && r.ChartId == sssPlusChart.Id);
        Assert.DoesNotContain(result, r => r.ChartId == pgChart.Id);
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
        // A filter, not a sixth goal (D23): Score Push still runs Score Push, over the week's
        // qualifying charts alone.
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
        // ⚠ The regression this pins: `window` is a SENTINEL in Revisit Old Scores and Fill Gaps
        // - null means "use my own default band". Composing the Hardmode filter into it turned
        // null into non-null and deleted those bands, so a competitive-17 player who ticked
        // "Hardmode charts only" was offered charts from every level in the game.
        //
        // Observed through the tier-list reads, which are what the band drives: the legacy
        // CL-2..CL range asks for 15, 16 and 17. Under the bug the range became "every level
        // present in the Hardmode list", so it asked for 26 and never for 15. Bug check,
        // 2026-09-15.
        var nearby = new ChartBuilder().WithType(ChartType.Single).WithLevel(16).Build();
        var farAbove = new ChartBuilder().WithType(ChartType.Single).WithLevel(26).Build();
        var ctx = new RecommendedChartsContext()
            .WithCompetitiveLevel(17)
            .WithCharts(nearby, farAbove)
            // Both qualify, so only the LEVEL band can tell them apart.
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
        // The failure mode worth pinning: an empty list must narrow to nothing, not fall open.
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
        // PlayerStats.CompetitiveLevel = 5 → clamped to 10. GetOldScores then iterates
        // BuildRange(competitive - 2, competitive, 0) = levels 8 and 9. We pin that
        // GetMyRelativeTierListQuery is dispatched for those clamped levels and not
        // for level 3 (which would be 5 - 2 = 3 without the clamp).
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

        // Fill Scores runs (it ranks by the approachable-chart tier lists)…
        ctx.Mediator.Verify(m => m.Send(It.IsAny<GetTierListQuery>(), It.IsAny<CancellationToken>()),
            Times.AtLeastOnce);
        // …while the title- and top-50-backed categories never even fetch their data.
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
        // CL 18, 1 below / 1 above → window 17–19; the level-20 SSS+ falls outside it.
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
        // 3 below / 0 above at CL 18 → 15–18: relaxed picks below, nothing above.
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
        // A printed 15 that scores like a 19.7 belongs in an 18–22 window; a printed 20
        // that scores like a 16.2 does not. Uncalibrated charts fall back to printed level.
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
        // Legacy fills = CL−3..CL−1 (17–19 at CL 20). A pinned 15–16 window replaces
        // that band outright rather than intersecting it.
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
        // CL 20 legacy band = CL−2..CL (18–20); a 15–16 window pulls the old level-16
        // score in and drives which relative tier lists get fetched.
        var chart = new ChartBuilder().WithType(ChartType.Single).WithLevel(16).Build();
        var ctx = new RecommendedChartsContext()
            .WithCompetitiveLevel(20)
            .WithCharts(chart)
            .WithScores(Score(chart.Id, 950000)); // recorded 2026-01-01 → older than 30 days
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
        // Thirteen candidates; the mocked RNG hands out descending keys, so the ascending
        // sample enumerates the pool back-to-front — the top gainer is left out of the hand.
        // Only possible if the shown dozen samples from a wider pool (owner, field test).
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
        // The hand still reads best-first.
        Assert.Equal("+12", result[0].ChartDetails);
    }

    [Fact]
    [Trait("Verifies", "SUGGEST-013")]
    public async Task PumbilityPushTruncatesTheStampedGainSoItIsNeverOverstated()
    {
        // The PUMBILITY precision rule: a gain truncates — 36.7 stamps +36, never +37.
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

    /// <summary>
    ///     Nothing ticked on /Account is no bar at all — the reading a ticked source with nobody
    ///     in it already gets — rather than a bar every seed falls under, which handed the player
    ///     the fallback pool for no reason.
    /// </summary>
    [Fact]
    [Trait("Verifies", "SUGGEST-015")]
    public async Task HotStreakWithNoPeersAtAllAppliesNoBar()
    {
        var seed = new ChartBuilder().WithType(ChartType.Single).WithLevel(20).Build();
        var match = new ChartBuilder().WithType(ChartType.Single).WithLevel(20).Build();
        // The context's reader stub answers with an empty dictionary: the reader's answer for a
        // player who un-ticked every source.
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
        // Competitive pool folders 20/20/21/22 → nearest-rank 25th percentile = 20.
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
        // Eight day-old scores make the 900-day score an age outlier; the fresh one is not.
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
        // All time = a null since bound on the capped read.
        ctx.Highlights.Verify(h => h.GetNewestHighlights(MixEnum.Phoenix, It.IsAny<Guid>(),
            HighlightFlags.CompetitiveImprover, null, It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "SUGGEST-014")]
    public async Task HotStreakFallsBackToTheCompetitivePoolWhenNoFlagSeedSurvives()
    {
        // No highlights at all: the standing competitive top-50 seeds instead, newest
        // score first, and the recommendations wear the fallback mark.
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
        // Both pool charts seed; the older one's stale score would qualify it as a
        // target under the outdated toggle, but a seed never suggests another seed.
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

        public RecommendedChartsContext(Guid? currentUserId = null)
        {
            var userId = currentUserId ?? Guid.NewGuid();
            CurrentUser.SetupGet(u => u.User).Returns(new UserBuilder().WithId(userId).Build());
            Stats.Setup(s => s.GetStats(MixEnum.Phoenix, userId, It.IsAny<CancellationToken>())).ReturnsAsync(ZeroStats(userId));
            // Random.Next(...) returns 0 by default → OrderBy keys are uniform → input order preserved.
            Random.Setup(r => r.Next(It.IsAny<int>())).Returns(0);
            // Default empty for all the mediator queries that random-using sub-methods rely on.
            Mediator.Setup(m => m.Send(It.IsAny<GetTitleProgressQuery>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new[] { OneTitle() });
            Scores.Setup(s => s.GetBestScores(MixEnum.Phoenix, It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(Array.Empty<RecordedPhoenixScore>());
            Mediator.Setup(m => m.Send(It.IsAny<GetChartsQuery>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(Array.Empty<Chart>());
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
            Weekly.Setup(w => w.GetWeeklyCharts(MixEnum.Phoenix, It.IsAny<CancellationToken>()))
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

        /// <summary>The week's Hardmode list, for the goal-narrowing filter (D23).</summary>
        public RecommendedChartsContext WithHardmodeCharts(params Chart[] charts)
        {
            HardmodeCharts.Setup(h => h.GetQualifyingCharts(It.IsAny<MixEnum>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(charts.Select(c => new HardmodeChartEntry(c.Id, c.Type, (int)c.Level, 0, 0, 40, 10))
                    .ToArray());
            return this;
        }

        public RecommendedChartsContext WithCharts(params Chart[] charts)
        {
            Mediator.Setup(m => m.Send(It.IsAny<GetChartsQuery>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(charts);
            return this;
        }

        public RecommendedChartsContext WithScores(params RecordedPhoenixScore[] scores)
        {
            Scores.Setup(s => s.GetBestScores(MixEnum.Phoenix, It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(scores);
            return this;
        }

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

        /// <summary>A standing whose percentile is the given share: a hundred-strong cohort with the rest above you.</summary>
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

        public RecommendedChartsContext WithCompetitiveLevel(double level)
        {
            Stats.Setup(s => s.GetStats(MixEnum.Phoenix, It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new PlayerStatsRecord(Guid.NewGuid(), TotalRating: 0, HighestLevel: 1,
                    ClearCount: 0, CoOpRating: 0, CoOpScore: 0, SkillRating: 0, SkillScore: 0,
                    SkillLevel: 0, SinglesRating: 0, SinglesScore: 0, SinglesLevel: 0,
                    DoublesRating: 0, DoublesScore: 0, DoublesLevel: 0,
                    CompetitiveLevel: level, SinglesCompetitiveLevel: level,
                    DoublesCompetitiveLevel: level));
            return this;
        }
    }

    // GetPushLevels indexes titles[firstAchieved] and crashes on an empty title list,
    // so every test needs at least one PhoenixDifficultyTitle in scope. Use level 28
    // (DifficultyLevel max is 29) and don't put any matching charts in the fixture, so
    // GetPushLevels returns nothing and doesn't pollute the test's assertions.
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
