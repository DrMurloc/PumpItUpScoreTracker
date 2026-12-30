using System;
using System.Collections.Generic;
using System.Linq;
using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Domain.Models;
using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.ScoreLedger.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web.Components;
using ScoreTracker.Web.Services;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class SessionHeroTests : ComponentTestBase
{
    private static readonly Guid Session = Guid.NewGuid();
    private static readonly DateTimeOffset Start = new(2026, 8, 1, 20, 0, 0, TimeSpan.Zero);

    public SessionHeroTests()
    {
        Services.AddSingleton(new Mock<IRandomNumberGenerator>().Object);
        this.RenderInteractive();
    }

    [Fact]
    public void TheHeroRendersEverySectionItHasDataFor()
    {
        var hero = RenderComponent<SessionHero>(p => p.Add(h => h.Breakdown, FullBreakdown()));

        Assert.NotEmpty(hero.FindAll("[data-testid='session-ceremony']"));
        Assert.NotEmpty(hero.FindAll("[data-testid='session-title-bars']"));
        Assert.NotEmpty(hero.FindAll("[data-testid='session-milestones']"));
        Assert.NotEmpty(hero.FindAll("[data-testid='session-highlights']"));
        Assert.NotEmpty(hero.FindAll("[data-testid='session-highlight-card']"));
        Assert.NotEmpty(hero.FindAll("[data-testid='session-all-plays']"));
    }

    [Fact]
    public void AnUnflaggedSessionKeepsTheCompactRowsAndNeverPadsWithCards()
    {
        var breakdown = FullBreakdown();
        breakdown = breakdown with
        {
            Scores = breakdown.Scores.Select(s => s with { Flags = HighlightFlags.None, Detail = null })
                .ToArray()
        };

        var hero = RenderComponent<SessionHero>(p => p.Add(h => h.Breakdown, breakdown));

        Assert.Empty(hero.FindAll("[data-testid='session-highlights']"));
        Assert.NotEmpty(hero.FindAll("[data-testid='session-notable']"));
    }

    [Fact]
    public void APassAndItsLaterUpscoreMergeIntoOneCard()
    {
        var chart = ChartAt(ChartType.Single, 22);
        var pass = Row(chart.Id, Start, 905000, ScoreEventClassification.NewPass);
        var upscore = Row(chart.Id, Start.AddHours(1), 931000, ScoreEventClassification.Upscore)
            with { PreviousBest = 905000 };
        var breakdown = FullBreakdown() with
        {
            Charts = new Dictionary<Guid, Chart> { [chart.Id] = chart },
            Scores = new[]
            {
                new SessionScore(pass, chart, HighlightFlags.FolderDebut,
                    new HighlightDetail(AttemptsBeforeClear: 3)),
                new SessionScore(upscore, chart, HighlightFlags.PumbilityTop50,
                    new HighlightDetail(PumbilityRank: 40, PeerCount: 80, PeerBetterCount: 7,
                        PeerPercentile: 0.9),
                    Standing: new PeerStanding(79, 79, 7, 0, 0, Array.Empty<PeerStandingSource>(), null))
            }
        };

        var hero = RenderComponent<SessionHero>(p => p.Add(h => h.Breakdown, breakdown));

        var card = Assert.Single(hero.FindAll("[data-testid='session-highlight-card']"));
        Assert.Contains("931,000", card.TextContent);
        Assert.Contains("👑", card.TextContent);
        Assert.Contains("🎯 4", card.TextContent);
        Assert.Contains("+26,000", card.TextContent);
        Assert.DoesNotContain("Upscore", card.TextContent);
    }

    [Fact]
    [Trait("Verifies", "SESSION-018")]
    public async Task TheJacketIsTheCardsOnlyWayIntoChartDetails()
    {
        Chart? opened = null;
        var hero = RenderComponent<SessionHero>(p => p
            .Add(h => h.Breakdown, FullBreakdown())
            .Add(h => h.OnOpenChart, chart => opened = chart));

        await hero.Find("[data-testid='session-highlight-jacket']")
            .ClickAsync(new Microsoft.AspNetCore.Components.Web.MouseEventArgs());

        Assert.NotNull(opened);
    }

    [Fact]
    [Trait("Verifies", "SESSION-018")]
    public void TheChartNameOpensTheDetailsDialogueAndNoTrophyRemains()
    {
        Chart? opened = null;
        var hero = RenderComponent<SessionHero>(p => p
            .Add(h => h.Breakdown, FullBreakdown())
            .Add(h => h.OnOpenChart, chart => opened = chart));

        Assert.Empty(hero.FindAll("[data-testid='session-row-leaderboard']"));
        var link = hero.FindAll("[data-testid='session-row-chart']");
        Assert.NotEmpty(link);

        link[0].Click();

        Assert.NotNull(opened);
    }

    [Fact]
    public void AScoreWithNoCohortRendersWithoutAStanding()
    {
        var breakdown = FullBreakdown();
        var hero = RenderComponent<SessionHero>(p => p.Add(h => h.Breakdown, breakdown));

        Assert.Contains("#13 of 74 peers", hero.Markup);
        Assert.DoesNotContain("cohort has no", hero.Markup);
    }

    [Fact]
    public void ABreakIsNeverAScoreThatMattered()
    {
        var breakChart = ChartAt(ChartType.Single, 26);
        var breakRow = Row(breakChart.Id, Start.AddMinutes(20), 794532, ScoreEventClassification.Break);
        var breakdown = FullBreakdown();
        var withBreak = breakdown with
        {
            Charts = new Dictionary<Guid, Chart>(breakdown.Charts) { [breakChart.Id] = breakChart },
            Scores = breakdown.Scores
                .Append(new SessionScore(breakRow with { IsBroken = true }, breakChart,
                    HighlightFlags.None, null))
                .ToArray()
        };

        var hero = RenderComponent<SessionHero>(p => p.Add(h => h.Breakdown, withBreak));

        var highlights = hero.Find("[data-testid='session-highlights']");
        Assert.DoesNotContain("794,532", highlights.InnerHtml);
        Assert.Contains("794,532", hero.Find("[data-testid='session-all-plays']").InnerHtml);
    }

    [Fact]
    [Trait("Verifies", "HISTORY-012")]
    [Trait("Verifies", "SESSION-017")]
    public void EveryPlayInARunCarriesItsLifetimeAttemptNumber()
    {
        var chart = ChartAt(ChartType.Double, 23);
        var rows = Enumerable.Range(0, 3)
            .Select(i => Row(chart.Id, Start.AddMinutes(i * 7), 900000 + i * 5000,
                ScoreEventClassification.Upscore) with { PlayNumber = 11 + i })
            .ToArray();

        var hero = RenderComponent<SessionHero>(p => p.Add(h => h.Breakdown, WithRows(chart, rows)));

        Assert.Equal(3, hero.FindAll(".sbd-thread").Count);
        Assert.Single(hero.FindAll(".sbd-thread-start"));
        Assert.Single(hero.FindAll(".sbd-thread-end"));
        Assert.Equal(3, hero.FindAll("[data-testid='session-row-attempt']").Count);
        Assert.Contains("Attempt 13", hero.Markup);
        Assert.Contains("Attempt 12", hero.Markup);
        Assert.Contains("Attempt 11", hero.Markup);
    }

    [Fact]
    [Trait("Verifies", "HISTORY-012")]
    public void PlaysBeforeTheFifthCarryNoNumber()
    {
        var chart = ChartAt(ChartType.Single, 20);
        var rows = new[]
        {
            Row(chart.Id, Start, 910000, ScoreEventClassification.NewPass) with { PlayNumber = 3 },
            Row(chart.Id, Start.AddMinutes(30), 931000, ScoreEventClassification.Upscore) with { PlayNumber = 4 }
        };

        var hero = RenderComponent<SessionHero>(p => p.Add(h => h.Breakdown, WithRows(chart, rows)));

        Assert.Equal(2, hero.FindAll(".sbd-thread").Count);
        Assert.Empty(hero.FindAll("[data-testid='session-row-attempt']"));
    }

    [Fact]
    [Trait("Verifies", "HISTORY-012")]
    public void AChartPlayedOnceInASessionCarriesItsNumberToo()
    {
        var chart = ChartAt(ChartType.Single, 20);
        var rows = new[] { Row(chart.Id, Start, 931000, ScoreEventClassification.Upscore) with { PlayNumber = 40 } };

        var hero = RenderComponent<SessionHero>(p => p.Add(h => h.Breakdown, WithRows(chart, rows)));

        Assert.Empty(hero.FindAll(".sbd-thread"));
        Assert.Contains("Attempt 40",
            Assert.Single(hero.FindAll("[data-testid='session-row-attempt']")).TextContent);
    }

    private static SessionBreakdown WithRows(Chart chart, RecentSessionsPage.ScoreEventRecord[] rows) =>
        FullBreakdown() with
        {
            Charts = new Dictionary<Guid, Chart> { [chart.Id] = chart },
            Scores = rows.Select(r => new SessionScore(r, chart, HighlightFlags.None, null)).ToArray()
        };

    [Fact]
    [Trait("Verifies", "SESSION-008")]
    public void APendingCaptureStandsInForEverythingItWouldHaveFilled()
    {
        var pending = FullBreakdown() with
        {
            CaptureWindowOpen = true, CapturedRows = 0,
            Milestones = Array.Empty<PlayerMilestoneRecord>(),
            TitleBars = Array.Empty<SessionTitleBarModel>()
        };

        var hero = RenderComponent<SessionHero>(p => p.Add(h => h.Breakdown, pending));

        Assert.NotEmpty(hero.FindAll("[data-testid='session-capture-pending']"));
        Assert.Empty(hero.FindAll("[data-testid='session-highlights']"));
        Assert.Empty(hero.FindAll("[data-testid='session-notable']"));
    }

    [Fact]
    [Trait("Verifies", "SESSION-008")]
    public void APendingCaptureKeepsTheNumbersThatDoNotComeFromIt()
    {
        var pending = FullBreakdown() with { CaptureWindowOpen = true, CapturedRows = 0 };

        var hero = RenderComponent<SessionHero>(p => p.Add(h => h.Breakdown, pending));

        Assert.NotEmpty(hero.FindAll("[data-testid='session-ceremony']"));
        Assert.NotEmpty(hero.FindAll("[data-testid='session-all-plays']"));
    }

    [Fact]
    public void AQuietSessionStillRendersTheCeremonyBand()
    {
        var quiet = FullBreakdown() with
        {
            Ceremony = new SessionCeremony(64612, null, null, null, null, null, null, 22.6, 23.4, null, null, null),
            TitleBars = Array.Empty<SessionTitleBarModel>(),
            Milestones = Array.Empty<PlayerMilestoneRecord>()
        };

        var hero = RenderComponent<SessionHero>(p => p.Add(h => h.Breakdown, quiet));

        Assert.NotEmpty(hero.FindAll("[data-testid='session-ceremony']"));
        Assert.Empty(hero.FindAll("[data-testid='session-title-bars']"));
    }

    [Fact]
    [Trait("Verifies", "BUILTON-001")]
    public void APumbilityGainThatCrossedARungReadsAsALevelUp()
    {
        var breakdown = FullBreakdown();
        breakdown = breakdown with
        {
            Group = breakdown.Group with { Mix = MixEnum.Phoenix2 },
            Milestones = new[]
            {
                new PlayerMilestoneRecord(MilestoneKind.PumbilityGain, Session, Start, 17_410.38, 17_602.69,
                    null, null)
            }
        };

        var hero = RenderComponent<SessionHero>(p => p.Add(h => h.Breakdown, breakdown));

        var strip = hero.Find("[data-testid='milestone-strip']");
        Assert.Contains("Level Up", strip.TextContent);
        Assert.Contains("DIAMOND LV.3 → LV.4", strip.TextContent);
        Assert.Contains("17,410 → 17,603", strip.TextContent);
    }

    [Fact]
    [Trait("Verifies", "BUILTON-001")]
    public void TheGemTitleOutranksTheLevelStripInItsOwnBatch()
    {
        var breakdown = FullBreakdown();
        breakdown = breakdown with
        {
            Group = breakdown.Group with { Mix = MixEnum.Phoenix2 },
            Milestones = new[]
            {
                new PlayerMilestoneRecord(MilestoneKind.PumbilityGain, Session, Start, 17_950, 18_010,
                    null, null),
                new PlayerMilestoneRecord(MilestoneKind.TitleCompleted, Session, Start, null, null,
                    "[P.B] RED BERYL", null)
            }
        };

        var hero = RenderComponent<SessionHero>(p => p.Add(h => h.Breakdown, breakdown));

        var strips = string.Join(" | ", hero.FindAll("[data-testid='milestone-strip']")
            .Select(s => s.TextContent));
        Assert.DoesNotContain("Level Up", strips);
        Assert.Contains("PUMBILITY", strips);
        Assert.Contains("[P.B] RED BERYL", strips);
    }

    [Fact]
    [Trait("Verifies", "SESSION-027")]
    public void AnOfficialRankImprovementReadsAsABoardMoveNotALamp()
    {
        var breakdown = FullBreakdown();
        breakdown = breakdown with
        {
            Group = breakdown.Group with { Mix = MixEnum.Phoenix2 },
            Milestones = new[]
            {
                new PlayerMilestoneRecord(MilestoneKind.OfficialPumbilityRank, Session, Start, 40, 12,
                    null, "PUMBILITY Doubles"),
                new PlayerMilestoneRecord(MilestoneKind.OfficialPumbilityRank, Session, Start, null, 5400,
                    null, "PUMBILITY")
            }
        };

        var hero = RenderComponent<SessionHero>(p => p.Add(h => h.Breakdown, breakdown));

        var strips = hero.FindAll("[data-testid='milestone-strip']").Select(s => s.TextContent).ToArray();
        Assert.Contains(strips, s => s.Contains("Official board") && s.Contains("PUMBILITY Doubles ~#40 → ~#12"));
        Assert.Contains(strips, s => s.Contains("Official board") && s.Contains("PUMBILITY ~#5400"));
        Assert.DoesNotContain(strips, s => s.Contains("Folder Lamp"));
    }

    private static SessionBreakdown FullBreakdown()
    {
        var single = ChartAt(ChartType.Single, 21);
        var coOp = ChartAt(ChartType.CoOp, 18);
        var rows = new[]
        {
            Row(single.Id, Start, 912400, ScoreEventClassification.NewPass),
            Row(coOp.Id, Start.AddMinutes(9), 876300, ScoreEventClassification.NewPass)
        };
        var charts = new Dictionary<Guid, Chart> { [single.Id] = single, [coOp.Id] = coOp };

        var scores = new[]
        {
            new SessionScore(rows[0], single, HighlightFlags.FolderDebut | HighlightFlags.OfficialBoardPlacement,
                new HighlightDetail(FolderDebutOrdinal: 1, PeerCount: 74, PeerBetterCount: 12,
                    PeerPercentile: 0.84, AttemptsBeforeClear: 6, OfficialPlace: 42, OfficialBoardDepth: 100,
                    OfficialAsOf: Start.AddDays(-6)),
                Standing: new PeerStanding(73, 73, 12, 0, 0, Array.Empty<PeerStandingSource>(), null)),
            new SessionScore(rows[1], coOp, HighlightFlags.None, null)
        };

        return new SessionBreakdown(
            new RecentSessionsPage.SessionGroup(Session, new[] { Session }, null, MixEnum.Phoenix, "officialImport",
                Start, Start.AddMinutes(9), rows),
            new[]
            {
                new ScoreSessionRecord(Session, Guid.NewGuid(), MixEnum.Phoenix, "officialImport",
                    "DRMURLOC #7251", "01", Start, Start.AddMinutes(9), 2, 2, 0)
            },
            charts, scores,
            new SessionCeremony(64612, 64466, 64612, 22.62, 22.68, null, null, 22.68, 23.4, 131, 148,
                Start.AddDays(-6)),
            new[]
            {
                new PlayerMilestoneRecord(MilestoneKind.TitleCompleted, Session, Start, null, null,
                    "Advanced Lv. 3", null)
            },
            new[] { new SessionTitleBarModel("21", "Advanced Lv. 4", 0.61, 0.78, 3120, 4000) });
    }

    private static Chart ChartAt(ChartType type, int level)
    {
        var song = new Song("Seeded Song", SongType.Arcade, new Uri("https://example.invalid/a.png"),
            TimeSpan.FromMinutes(2), "Artist", null);
        return new Chart(Guid.NewGuid(), MixEnum.Phoenix, song, type, DifficultyLevel.From(level),
            MixEnum.Phoenix, null, null);
    }

    private static RecentSessionsPage.ScoreEventRecord Row(Guid chartId, DateTimeOffset at, int score,
        ScoreEventClassification classification)
    {
        return new RecentSessionsPage.ScoreEventRecord(chartId, at, score, "Fair Game", false, "seed",
            Session, classification, null);
    }

    [Fact]
    [Trait("Verifies", "DETAILS-023")]
    public void ChartDetailsGoesThroughAllTheChartsOfTheSessionInTheOrderOfItsPlays()
    {
        var charts = Enumerable.Range(10, 12).Select(level => ChartAt(ChartType.Single, level)).ToArray();
        var rows = charts.Select((chart, at) => Row(chart.Id, Start.AddMinutes(at), 950_000, ScoreEventClassification.NewPass)).ToArray();
        var session = FullBreakdown() with { Charts = charts.ToDictionary(chart => chart.Id), Scores = charts.Zip(rows).Select(each => new SessionScore(each.Second, each.First, HighlightFlags.None, null)).ToArray() };

        var hero = RenderComponent<SessionHero>(p => p.Add(h => h.Breakdown, session));

        Assert.Equal(Enumerable.Range(10, 12).Reverse(), hero.Instance.InTheSession().Select(each => (int)each.Chart.Level));
    }
}
