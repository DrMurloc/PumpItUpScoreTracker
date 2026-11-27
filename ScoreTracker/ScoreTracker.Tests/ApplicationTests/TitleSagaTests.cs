using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MassTransit;
using Moq;
using ScoreTracker.PlayerProgress.Application;
using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.PlayerProgress.Contracts.Queries;
using ScoreTracker.PlayerProgress.Domain;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Domain.Events;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Models.Titles;
using ScoreTracker.Domain.Models.Titles.Phoenix2;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Tests.TestData;
using ScoreTracker.Tests.TestHelpers;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class TitleSagaTests
{
    [Fact]
    [Trait("Verifies", "TITLE-001")]
    public async Task TitleProgressForPhoenix2BuildsFromThePhoenix2List()
    {
        // The real Phoenix 2 catalog (crawled from the live title.php) — its own list,
        // never a Phoenix fallthrough.
        var chart = new ChartBuilder().WithType(ChartType.Single).WithLevel(20).Build();
        var ctx = new SagaContext(MixEnum.Phoenix2, chart);
        ctx.GivenBestScores(Score(chart.Id, 950000));

        var progress =
            (await ctx.Saga.Handle(new GetTitleProgressQuery(MixEnum.Phoenix2), CancellationToken.None)).ToArray();

        Assert.Contains(progress, p => p.Title.Name == "[S] INTERMEDIATE LV.1");
        Assert.DoesNotContain(progress, p => p.Title.Name == "Intermediate Lv. 1"); // Phoenix-only
    }

    [Fact]
    [Trait("Verifies", "TITLE-013")]
    public async Task TitleProgressForPhoenixStillBuildsFromThePhoenixList()
    {
        // Contrast case: the same setup under Phoenix produces the real (non-empty) list.
        var chart = new ChartBuilder().WithType(ChartType.Single).WithLevel(20).Build();
        var ctx = new SagaContext(MixEnum.Phoenix, chart);
        ctx.GivenBestScores(Score(chart.Id, 950000));

        var progress = await ctx.Saga.Handle(new GetTitleProgressQuery(MixEnum.Phoenix), CancellationToken.None);

        Assert.NotEmpty(progress);
    }

    /// <summary>
    ///     A mix with no ladder returns nothing rather than throwing. It used to throw, which
    ///     was right when the only way to reach it was a bug; now every mix is browsable, and
    ///     most of them never awarded a title. The original point of the throw still holds and
    ///     is what this asserts: it must never quietly fall back to the Phoenix ladder.
    /// </summary>
    [Theory]
    [InlineData(MixEnum.Prime2)]
    [InlineData(MixEnum.Prex3)]
    [InlineData((MixEnum)999)]
    [Trait("Verifies", "TITLE-001")]
    public async Task TitleProgressForAMixWithNoLadderIsEmptyAndNeverPhoenix(MixEnum mix)
    {
        var chart = new ChartBuilder().WithType(ChartType.Single).WithLevel(20).Build();
        var ctx = new SagaContext(MixEnum.Phoenix, chart);

        var progress = await ctx.Saga.Handle(new GetTitleProgressQuery(mix), CancellationToken.None);

        Assert.Empty(progress);
    }

    /// <summary>
    ///     "Not built yet" and "never existed" are different sentences to a player, so they are
    ///     different states rather than one empty list. Prime 2 awarded titles and is buildable;
    ///     everything older predates the concept.
    /// </summary>
    [Theory]
    [InlineData(MixEnum.Phoenix2, TitleLadderAvailability.Available)]
    [InlineData(MixEnum.XX, TitleLadderAvailability.Available)]
    [InlineData(MixEnum.Prime2, TitleLadderAvailability.NotYetBuilt)]
    [InlineData(MixEnum.Prime, TitleLadderAvailability.NeverExisted)]
    [InlineData(MixEnum.FirstDanceFloor, TitleLadderAvailability.NeverExisted)]
    [Trait("Verifies", "TITLE-001")]
    public void ATitleLadderSaysWhyItIsMissing(MixEnum mix, TitleLadderAvailability expected)
    {
        Assert.Equal(expected, TitleLadders.For(mix));
    }

    [Fact]
    [Trait("Verifies", "TITLE-013")]
    public async Task Phoenix2ScoreCaptureBelowEveryThresholdCompletesNothingButReportsPoolProgress()
    {
        // One 999k on an unremarkable L20 single: no P2 title completes (the pool value is
        // far below the 5000+ ladder floor and the chart matches no skill/boss title), no
        // legacy event fires, and highest-difficulty stays untouched (P2's ladder isn't
        // level-keyed). The PUMBILITY ladder still MOVED, so progress deltas report it.
        var chart = new ChartBuilder().WithType(ChartType.Single).WithLevel(20).Build();
        var ctx = new SagaContext(MixEnum.Phoenix2, chart);
        ctx.GivenBestScores(Score(chart.Id, 999000));

        var result = await ctx.Saga.Handle(new TitleSaga.CaptureSessionTitles(ctx.UserId, MixEnum.Phoenix2, null,
                new[] { new PlayerScoresUpdatedEvent.ScoreChange(chart.Id, true, null, 999000, "SuperbGame", false) }),
            CancellationToken.None);

        ctx.Titles.Verify(t => t.SaveTitles(MixEnum.Phoenix2, ctx.UserId,
            It.Is<IEnumerable<TitleAchievedRecord>>(titles => !titles.Any()),
            It.IsAny<CancellationToken>()), Times.Once);
        ctx.Titles.Verify(t => t.SetHighestDifficultyTitle(It.IsAny<MixEnum>(), It.IsAny<Guid>(),
            It.IsAny<ScoreTracker.SharedKernel.ValueTypes.Name>(),
            It.IsAny<ScoreTracker.SharedKernel.ValueTypes.DifficultyLevel>(),
            It.IsAny<CancellationToken>()), Times.Never);
        ctx.Bus.Verify(b => b.Publish(It.IsAny<NewTitlesAcquiredEvent>(), It.IsAny<CancellationToken>()),
            Times.Never);
        Assert.Contains(result.Progress, d => d.Title == "[S] INTERMEDIATE LV.1");
    }

    [Fact]
    public async Task CaptureSuppressesTheLegacyAnnouncementTheCardNowCarries()
    {
        // Score-driven completions ride the snapshot card; the legacy Discord message must
        // NOT also fire (it survives only on the detected-titles path). Another Truth S6 is
        // the [The 1st] boss breaker — passing it crosses the title incomplete → done, which
        // the batch-crossing detects even though the site path may have saved it first.
        var chart = new ChartBuilder().WithType(ChartType.Single).WithLevel(6)
            .WithSongName("Another Truth").Build();
        var ctx = new SagaContext(MixEnum.Phoenix, chart);
        ctx.GivenBestScores(Score(chart.Id, 950000));

        var result = await ctx.Saga.Handle(new TitleSaga.CaptureSessionTitles(ctx.UserId, MixEnum.Phoenix, null,
                new[]
                {
                    new PlayerScoresUpdatedEvent.ScoreChange(chart.Id, true, null, 950000, "SuperbGame", false)
                }),
            CancellationToken.None);

        Assert.Contains(result.Milestones, m => m.Kind == MilestoneKind.TitleCompleted);
        ctx.Bus.Verify(b => b.Publish(It.IsAny<NewTitlesAcquiredEvent>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    [Trait("Verifies", "HILITE-021")]
    public async Task ProgressDeltasReportTitlesThatMovedTowardCompletion()
    {
        // Real per-title deltas (owner call): the before-state reconstructs from the
        // change's old score, and only titles whose rounded percent moved make the list.
        var chart = new ChartBuilder().WithType(ChartType.Single).WithLevel(20).Build();
        var ctx = new SagaContext(MixEnum.Phoenix, chart);
        ctx.GivenBestScores(Score(chart.Id, 999000));

        var result = await ctx.Saga.Handle(new TitleSaga.CaptureSessionTitles(ctx.UserId, MixEnum.Phoenix, null,
                new[]
                {
                    new PlayerScoresUpdatedEvent.ScoreChange(chart.Id, false, 500000, 999000, "SuperbGame", false)
                }),
            CancellationToken.None);

        Assert.NotEmpty(result.Progress);
        Assert.All(result.Progress, d => Assert.True(d.NewPercent > d.OldPercent));
        Assert.True(result.Progress.Count <= 5);
    }

    [Fact]
    [Trait("Verifies", "HILITE-021")]
    public async Task ContiguousLadderFloorsKeepAllButTheActiveRungOffTheProgressList()
    {
        // The reported bug: one single score reported progress on EVERY [S] pumbility rung at
        // once ("[S] INTERMEDIATE LV.1 0% → 19%, LV.2 0% → 16%, LV.3 0% → 13%") because the delta
        // percent divided by the raw requirement, ignoring the floor. Ladder floors are
        // contiguous (a rung floors on the rung below's requirement), so at most one rung can be
        // mid-progress — no ladder may report two rungs moving at once.
        var single = new ChartBuilder().WithType(ChartType.Single).WithLevel(23).Build();
        var ctx = new SagaContext(MixEnum.Phoenix2, single);
        ctx.GivenBestScores(Score(single.Id, 985000));

        var result = await ctx.Saga.Handle(new TitleSaga.CaptureSessionTitles(ctx.UserId, MixEnum.Phoenix2, null,
                new[]
                {
                    new PlayerScoresUpdatedEvent.ScoreChange(single.Id, false, 500000, 985000, "SuperbGame", false)
                }),
            CancellationToken.None);

        Assert.Contains(result.Progress, d => d.Title.StartsWith("[S]")); // the [S] ladder is exercised
        var doubledUp = result.Progress
            .GroupBy(LadderBase)
            .Where(g => g.Count() > 1)
            .Select(g => $"{g.Key} -> {string.Join(", ", g.Select(d => d.Title))}")
            .ToArray();
        Assert.True(doubledUp.Length == 0,
            "A ladder reported multiple rungs moving at once (floor ignored): " + string.Join(" | ", doubledUp));
    }

    [Fact]
    [Trait("Verifies", "HILITE-021")]
    public async Task BatchCompletionsAreOrderedByLadderThenRung()
    {
        // A big batch crosses many rungs at once. They must arrive grouped by ladder with the
        // lowest rung first, so the card reads like the climb it was — the milestone table has no
        // ORDER BY, so this ordering is the only thing standing between the player and a jumble
        // like "BRONZE, D LV.1, D LV.2, SILVER, S LV.5, D LV.3".
        var charts = Enumerable.Range(0, 50)
            .SelectMany(_ => new[]
            {
                new ChartBuilder().WithType(ChartType.Single).WithLevel(26).Build(),
                new ChartBuilder().WithType(ChartType.Double).WithLevel(26).Build()
            })
            .ToArray();
        var ctx = new SagaContext(MixEnum.Phoenix2, charts);
        ctx.GivenBestScores(charts.Select(c => Score(c.Id, 999000)).ToArray());

        var result = await ctx.Saga.Handle(new TitleSaga.CaptureSessionTitles(ctx.UserId, MixEnum.Phoenix2, null,
                charts.Select(c => new PlayerScoresUpdatedEvent.ScoreChange(c.Id, true, null, 999000,
                    "SuperbGame", false)).ToArray()),
            CancellationToken.None);

        var pumbilityRungs = result.Milestones
            .Where(m => m.Kind == MilestoneKind.TitleCompleted)
            .Select(m => Phoenix2TitleList.GetTitleByName(Name.From(m.Title!)))
            .OfType<Phoenix2PumbilityTitle>()
            .Select(t => (Ladder: t.Pool, t.CompletionRequired))
            .ToArray();

        // Enough rungs to make ordering meaningful, across more than one ladder.
        Assert.True(pumbilityRungs.Length > 3, $"expected several rungs, got {pumbilityRungs.Length}");
        Assert.True(pumbilityRungs.Select(r => r.Ladder).Distinct().Count() > 1, "expected multiple ladders");

        var expected = pumbilityRungs
            .OrderBy(r => r.Ladder == PumbilityPool.Total ? 0 : r.Ladder == PumbilityPool.Singles ? 1 : 2)
            .ThenBy(r => r.CompletionRequired)
            .ToArray();
        Assert.Equal(expected, pumbilityRungs);
    }

    [Fact]
    [Trait("Verifies", "HILITE-021")]
    public async Task ARisePlayersFirstTitleCardNamesTheHighestRungOfEachLadderTheyHold()
    {
        // Fifty level-20 half-doubles at 990,000 hold [D] ADVANCED LV.8 and [P.B] DIAMOND. The batch
        // itself crosses nothing; the site has simply never awarded this player a RISE title.
        var halfDoubles = RiseHalfDoubles(50);
        var ctx = new SagaContext(MixEnum.Rise, halfDoubles);
        ctx.GivenBestScores(halfDoubles.Select(c => Score(c.Id, 990000)).ToArray());

        var result = await ctx.Saga.Handle(new TitleSaga.CaptureSessionTitles(ctx.UserId, MixEnum.Rise,
                Guid.NewGuid(),
                new[] { new PlayerScoresUpdatedEvent.ScoreChange(halfDoubles[0].Id, false, 989000, 990000,
                    "SuperbGame", false) }),
            CancellationToken.None);

        Assert.Equal(new[] { "[P.B] DIAMOND", "[D] ADVANCED LV.8" },
            result.Milestones.Where(m => m.Kind == MilestoneKind.TitleCompleted).Select(m => m.Title));
        // The rungs below them were earned on the way and are minted nowhere, card or table.
        ctx.Milestones.Verify(m => m.Append(MixEnum.Rise, ctx.UserId,
            It.Is<IEnumerable<PlayerMilestoneWrite>>(w =>
                w.Count(x => x.Kind == MilestoneKind.TitleCompleted) == 2),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "HILITE-021")]
    public async Task AfterTheFirstRiseTitleCardOnlyTheRungsTheBatchCrossesAnnounce()
    {
        // The batch lifts every chart from 990,000 to a Perfect Game: [D] ADVANCED LV.9 crosses at
        // 17,400. Everything held before it was awarded on an earlier card.
        var halfDoubles = RiseHalfDoubles(50);
        var charts = halfDoubles.ToDictionary(c => c.Id);
        var ctx = new SagaContext(MixEnum.Rise, halfDoubles);
        ctx.GivenBestScores(halfDoubles.Select(c => PerfectGame(c.Id)).ToArray());
        var before = halfDoubles.Select(c => PerfectGame(c.Id) with { Score = 990000 });
        var awarded = TitleLists.For(MixEnum.Rise)!.BuildProgress(charts, before, new HashSet<Name>())
            .Where(t => t.IsComplete)
            .Select(t => new TitleAchievedRecord(ctx.UserId, t.Title.Name, ParagonLevel.None))
            .ToArray();
        ctx.Titles.Setup(t => t.GetCompletedTitles(MixEnum.Rise, It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(awarded);

        var result = await ctx.Saga.Handle(new TitleSaga.CaptureSessionTitles(ctx.UserId, MixEnum.Rise,
                Guid.NewGuid(),
                halfDoubles.Select(c => new PlayerScoresUpdatedEvent.ScoreChange(c.Id, false, 990000, 1000000,
                    "PerfectGame", false)).ToArray()),
            CancellationToken.None);

        Assert.NotEmpty(awarded);
        Assert.Equal(new[] { "[D] ADVANCED LV.9" },
            result.Milestones.Where(m => m.Kind == MilestoneKind.TitleCompleted).Select(m => m.Title));
    }

    [Fact]
    [Trait("Verifies", "HILITE-021")]
    public async Task APhoenix2CardStillAnnouncesOnlyWhatTheBatchCrossed()
    {
        // Phoenix 2's titles come from piugame first, so a held rung missing from the saved set says
        // nothing about what the player has seen: the batch's own crossings are all that announce.
        var doubles = Enumerable.Range(0, 50)
            .Select(_ => new ChartBuilder().WithType(ChartType.Double).WithLevel(20).Build())
            .ToArray();
        var ctx = new SagaContext(MixEnum.Phoenix2, doubles);
        ctx.GivenBestScores(doubles.Select(c => Score(c.Id, 990000)).ToArray());

        var result = await ctx.Saga.Handle(new TitleSaga.CaptureSessionTitles(ctx.UserId, MixEnum.Phoenix2,
                Guid.NewGuid(),
                new[] { new PlayerScoresUpdatedEvent.ScoreChange(doubles[0].Id, false, 989000, 990000,
                    "SuperbGame", false) }),
            CancellationToken.None);

        Assert.DoesNotContain(result.Milestones, m => m.Kind == MilestoneKind.TitleCompleted);
    }

    private static Chart[] RiseHalfDoubles(int count) =>
        Enumerable.Range(0, count)
            .Select(_ => new ChartBuilder().WithType(ChartType.HalfDouble).WithLevel(20).WithMix(MixEnum.Rise).Build())
            .ToArray();

    private static RecordedPhoenixScore PerfectGame(Guid chartId) =>
        new(chartId, 1000000, PhoenixPlate.PerfectGame, false,
            new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero));

    // Strip a trailing "LV.N" / "Lv. N" rung number so sibling rungs collapse to one ladder key.
    private static string LadderBase(TitleProgressDelta delta) =>
        System.Text.RegularExpressions.Regex.Replace(delta.Title, @"\s*[Ll][Vv]\.?\s*\d+$", "").Trim();

    private sealed class SagaContext
    {
        private readonly MixEnum _mix;
        public Guid UserId { get; } = Guid.NewGuid();
        public Mock<ICurrentUserAccessor> CurrentUser { get; } = new();
        public Mock<IScoreReader> Scores { get; } = new();
        public Mock<IChartRepository> Charts { get; } = new();
        public Mock<ITitleRepository> Titles { get; } = new();
        public Mock<IPlayerMilestoneRepository> Milestones { get; } = new();
        public Mock<IBus> Bus { get; } = new();
        public TitleSaga Saga { get; }

        public SagaContext(MixEnum mix, params Chart[] charts)
        {
            _mix = mix;
            CurrentUser.SetupGet(c => c.IsLoggedIn).Returns(true);
            CurrentUser.SetupGet(c => c.User).Returns(new UserBuilder().WithId(UserId).Build());
            Charts.Setup(c => c.GetCharts(mix, It.IsAny<ScoreTracker.SharedKernel.ValueTypes.DifficultyLevel?>(),
                    It.IsAny<ChartType?>(), It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(charts);
            Titles.Setup(t => t.GetCompletedTitles(mix, It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(Array.Empty<TitleAchievedRecord>());
            Scores.Setup(s => s.GetBestScores(mix, It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(Array.Empty<RecordedPhoenixScore>());
            Saga = new TitleSaga(CurrentUser.Object, Scores.Object, Charts.Object, Titles.Object,
                Milestones.Object, FakeDateTime.At(new DateTimeOffset(2026, 5, 1, 12, 0, 0, TimeSpan.Zero)).Object,
                Bus.Object);
        }

        public void GivenBestScores(params RecordedPhoenixScore[] scores)
        {
            Scores.Setup(s => s.GetBestScores(_mix, It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(scores);
        }

        public void GivenSessionMilestones(Guid sessionId, params PlayerMilestoneRecord[] milestones)
        {
            Milestones.Setup(m => m.GetMilestonesBySessions(It.IsAny<Guid>(),
                    It.Is<IEnumerable<Guid>>(ids => ids.Contains(sessionId)), It.IsAny<CancellationToken>()))
                .ReturnsAsync(milestones);
        }
    }

    [Fact]
    [Trait("Verifies", "TITLE-014")]
    public async Task DetectedBasicBadgesAreCapturedAsMilestonesAndAnnounced()
    {
        // The route for site-only badges (CompletionRequired == 0: events, play/plate counts) when
        // an import changed no score: no snapshot card is coming, so they must take a card of their
        // own rather than be swallowed.
        var ctx = new SagaContext(MixEnum.Phoenix);

        await ctx.Saga.Consume(BuildContext(new TitlesDetectedEvent(ctx.UserId,
            new[] { "RISE CHALLENGER" }, MixEnum.Phoenix)));

        ctx.Milestones.Verify(m => m.Append(MixEnum.Phoenix, ctx.UserId,
            It.Is<IEnumerable<PlayerMilestoneWrite>>(w => w.Any(x =>
                x.Kind == MilestoneKind.TitleCompleted && x.Title == "RISE CHALLENGER")),
            It.IsAny<CancellationToken>()), Times.Once);
        ctx.Bus.Verify(b => b.Publish(It.IsAny<NewTitlesAcquiredEvent>(), It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    [Trait("Verifies", "TITLE-012")]
    [Trait("Verifies", "TITLE-014")]
    public async Task DetectedComputableTitlesAreSavedButLeftToTheScorePath()
    {
        // A difficulty title the site reports (CompletionRequired > 0) is score-computable,
        // so the site path saves it (DB stays correct) but does NOT announce or milestone it —
        // the session card carries it via the score path instead.
        var ctx = new SagaContext(MixEnum.Phoenix);

        await ctx.Saga.Consume(BuildContext(new TitlesDetectedEvent(ctx.UserId,
            new[] { "Intermediate Lv. 1" }, MixEnum.Phoenix)));

        ctx.Titles.Verify(t => t.SaveTitles(MixEnum.Phoenix, ctx.UserId,
            It.Is<IEnumerable<TitleAchievedRecord>>(titles =>
                titles.Any(x => x.Title.ToString() == "Intermediate Lv. 1")),
            It.IsAny<CancellationToken>()), Times.Once);
        ctx.Bus.Verify(b => b.Publish(It.IsAny<NewTitlesAcquiredEvent>(), It.IsAny<CancellationToken>()),
            Times.Never);
        ctx.Milestones.Verify(m => m.Append(It.IsAny<MixEnum>(), It.IsAny<Guid>(),
            It.IsAny<IEnumerable<PlayerMilestoneWrite>>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "TITLE-014")]
    public async Task ABadgeFromAnImportThatChangedNoScoreBelongsToItsSessionAndGetsItsOwnCard()
    {
        // No score event means no snapshot card, so the badge takes a card of its own — and it is
        // written against the run that found it, so the Sessions page can group it.
        var sessionId = Guid.NewGuid();
        var ctx = new SagaContext(MixEnum.Phoenix);

        await ctx.Saga.Consume(BuildContext(new TitlesDetectedEvent(ctx.UserId,
            new[] { "RISE CHALLENGER" }, MixEnum.Phoenix, sessionId)));

        ctx.Milestones.Verify(m => m.Append(MixEnum.Phoenix, ctx.UserId,
            It.Is<IEnumerable<PlayerMilestoneWrite>>(w => w.Any(x =>
                x.Kind == MilestoneKind.TitleCompleted && x.Title == "RISE CHALLENGER"
                && x.SessionId == sessionId)),
            It.IsAny<CancellationToken>()), Times.Once);
        ctx.Bus.Verify(b => b.Publish(It.Is<NewTitlesAcquiredEvent>(e => e.SessionId == sessionId),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "HILITE-021")]
    public async Task TitlesOnAnImportsAnnouncementRideItsCardAfterTheLadders()
    {
        // The site-only badges the import reported are minted in the title step itself, against the
        // run's session, and trail the ladder crossings alphabetically — no card of their own.
        var sessionId = Guid.NewGuid();
        var chart = new ChartBuilder().WithType(ChartType.Single).WithLevel(6).Build();
        var ctx = new SagaContext(MixEnum.Phoenix, chart);
        ctx.GivenBestScores(Score(chart.Id, 950000));

        var result = await ctx.Saga.Handle(new TitleSaga.CaptureSessionTitles(ctx.UserId, MixEnum.Phoenix,
                sessionId,
                new[]
                {
                    new PlayerScoresUpdatedEvent.ScoreChange(chart.Id, true, null, 950000, "SuperbGame", false)
                }, new[] { "RISE CHALLENGER", "LOVERS (Silver)", " " }),
            CancellationToken.None);

        var titles = result.Milestones.Where(m => m.Kind == MilestoneKind.TitleCompleted)
            .Select(m => m.Title).ToArray();
        Assert.Equal(new[] { "LOVERS (Silver)", "RISE CHALLENGER" }, titles.TakeLast(2));
        ctx.Milestones.Verify(m => m.Append(MixEnum.Phoenix, ctx.UserId,
            It.Is<IEnumerable<PlayerMilestoneWrite>>(w => w.Count(x => x.SessionId == sessionId &&
                (x.Title == "RISE CHALLENGER" || x.Title == "LOVERS (Silver)")) == 2),
            It.IsAny<CancellationToken>()), Times.Once);
        ctx.Bus.Verify(b => b.Publish(It.IsAny<NewTitlesAcquiredEvent>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task ACaptureWithNoReportedTitlesMintsNoBadges()
    {
        // Typed entries, sittings and replays carry no titles; the step still saves the title set.
        var chart = new ChartBuilder().WithType(ChartType.Single).WithLevel(6).Build();
        var ctx = new SagaContext(MixEnum.Phoenix, chart);
        ctx.GivenBestScores(Score(chart.Id, 950000));

        await ctx.Saga.Handle(new TitleSaga.CaptureSessionTitles(ctx.UserId, MixEnum.Phoenix, Guid.NewGuid(),
            new[] { new PlayerScoresUpdatedEvent.ScoreChange(chart.Id, true, null, 950000, "SuperbGame", false) }),
            CancellationToken.None);

        ctx.Titles.Verify(t => t.SaveTitles(MixEnum.Phoenix, ctx.UserId, It.IsAny<IEnumerable<TitleAchievedRecord>>(),
            It.IsAny<CancellationToken>()), Times.Once);
        // The ladders' completions come from the batch's crossings and are never written here; with no
        // reported titles there is nothing else to write.
        ctx.Milestones.Verify(m => m.Append(It.IsAny<MixEnum>(), It.IsAny<Guid>(),
            It.IsAny<IEnumerable<PlayerMilestoneWrite>>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "HILITE-021")]
    public async Task CaptureReturnsOnlyThisBatchsCompletionsNotTheWholeSessions()
    {
        // A session envelope lasts 8 hours and a score batch drains after 2 minutes, so one
        // session emits many cards. Reading the session's milestone rows back out made every
        // card repeat the previous ones' titles — the batch's own crossings are the answer, and
        // rows already written against the session must NOT come back. The seeded ladder rung is
        // the live case: BOLSADGUY's card relisted [D] LV.1-3 from earlier batches.
        var when = new DateTimeOffset(2026, 5, 1, 12, 0, 0, TimeSpan.Zero);
        var sessionId = Guid.NewGuid();
        var chart = new ChartBuilder().WithType(ChartType.Single).WithLevel(6)
            .WithSongName("Another Truth").Build();
        var ctx = new SagaContext(MixEnum.Phoenix, chart);
        ctx.GivenBestScores(Score(chart.Id, 950000));
        ctx.GivenSessionMilestones(sessionId,
            new PlayerMilestoneRecord(MilestoneKind.TitleCompleted, sessionId, when, null, null,
                "RISE CHALLENGER", null),
            new PlayerMilestoneRecord(MilestoneKind.TitleCompleted, sessionId, when, null, null,
                "[D] INTERMEDIATE LV.1", null));

        var result = await ctx.Saga.Handle(new TitleSaga.CaptureSessionTitles(ctx.UserId, MixEnum.Phoenix,
                sessionId,
                new[]
                {
                    new PlayerScoresUpdatedEvent.ScoreChange(chart.Id, true, null, 950000, "SuperbGame", false)
                }),
            CancellationToken.None);

        Assert.DoesNotContain(result.Milestones, m => m.Title == "RISE CHALLENGER");
        Assert.DoesNotContain(result.Milestones, m => m.Title == "[D] INTERMEDIATE LV.1");
    }

    private static RecordedPhoenixScore Score(Guid chartId, int score) =>
        new(chartId, score, PhoenixPlate.SuperbGame, false,
            new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero));

    private static ConsumeContext<T> BuildContext<T>(T message) where T : class
    {
        var ctx = new Mock<ConsumeContext<T>>();
        ctx.SetupGet(c => c.Message).Returns(message);
        ctx.SetupGet(c => c.CancellationToken).Returns(CancellationToken.None);
        return ctx.Object;
    }
}
