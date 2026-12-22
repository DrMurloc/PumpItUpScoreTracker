using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using Xunit;
using ScoreTracker.PlayerProgress.Domain;
using ScoreTracker.Domain.Records;
using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.PlayerProgress.Contracts.Events;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Tests.TestData;

namespace ScoreTracker.Tests.DomainTests;

[ExcludeFromCodeCoverage]
public sealed class PlayerHighlightPolicyTests
{
    private static readonly DateTimeOffset When = new(2026, 7, 12, 0, 0, 0, TimeSpan.Zero);

    private const string DifficultyTitle = "Expert Lv. 4";

    private static ScoreHighlightsCapturedEvent Event(MixEnum mix,
        IReadOnlyList<ScoreHighlightsCapturedEvent.HighlightedChange> changes,
        params PlayerMilestoneRecord[] milestones) =>
        ScoreHighlightsCapturedEvent.Create(When, Guid.NewGuid(), mix, sessionId: null, changes, milestones);

    private static ScoreHighlightsCapturedEvent.HighlightedChange Change(Guid chartId,
        HighlightFlags flags = HighlightFlags.None, HighlightDetail? detail = null,
        string? plate = null, bool isBroken = false, int? newScore = null) =>
        new(chartId, IsNewPass: true, OldScore: null, NewScore: newScore, plate, isBroken, flags, detail);

    private static PlayerMilestoneRecord TitleCompleted(string title) =>
        new(MilestoneKind.TitleCompleted, SessionId: null, When, OldValue: null, NewValue: null, title, Detail: null);

    private static PlayerMilestoneRecord PumbilityGain(double from, double to) =>
        new(MilestoneKind.PumbilityGain, SessionId: null, When, from, to, Title: null, Detail: null);

    private static PlayerMilestoneRecord FolderPassLamp(string folder) =>
        new(MilestoneKind.FolderPassLamp, SessionId: null, When, OldValue: null, NewValue: null, Title: null,
            Detail: folder);

    private static PlayerMilestoneRecord FolderProgress(string folder, int tier, PhoenixLetterGrade grade,
        int? fromTier = null, PhoenixLetterGrade? fromGrade = null) =>
        new(MilestoneKind.FolderProgress, SessionId: null, When, OldValue: null, NewValue: null, Title: null,
            new FolderProgressDetail(folder, tier, grade, fromTier, fromGrade).Format());

    private static Chart Chart(Guid id, int level, ChartType type = ChartType.Double, string song = "Bee") =>
        new ChartBuilder().WithId(id).WithLevel(level).WithType(type).WithSongName(song).Build();

    private static Dictionary<Guid, Chart> Charts(params Chart[] charts) => charts.ToDictionary(c => c.Id);

    private static RaritySnapshot Snapshot(
        (Guid ChartId, int PgHolders)? pg = null, int activePlayers = 1463)
    {
        var pgs = pg is { } p ? new Dictionary<Guid, int> { [p.ChartId] = p.PgHolders } : new Dictionary<Guid, int>();
        return new RaritySnapshot(pgs, activePlayers);
    }

    private static PlayerStatsRecord Stats(double singles = 0, double doubles = 0, double overall = 0) =>
        new(Guid.NewGuid(), 0, 1, 0, 0, 0, 0, 0, 1, 0, 0, 1, 0, 0, 1, overall, singles, doubles);

    private static IReadOnlyList<SignificantWin> Classify(ScoreHighlightsCapturedEvent e,
        IReadOnlyDictionary<Guid, Chart> charts, RaritySnapshot snapshot, PlayerStatsRecord? stats = null) =>
        PlayerHighlightPolicy.Classify(e, charts, snapshot, stats ?? Stats());

    [Fact]
    [Trait("Verifies", "BIGWIN-003")]
    public void ADeepCompletionTierIsACommunityWin()
    {
        var wins = Classify(
            Event(MixEnum.Phoenix, Array.Empty<ScoreHighlightsCapturedEvent.HighlightedChange>(),
                FolderProgress("S22", 80, PhoenixLetterGrade.AAPlus, fromTier: 60)),
            Charts(), Snapshot());

        var win = Assert.Single(wins);
        Assert.Equal(WinKind.FolderProgress, win.Kind);
        Assert.Equal("S22", win.Difficulty);
        Assert.Equal(80, win.Rank);
        Assert.Null(win.Detail);
    }

    [Fact]
    [Trait("Verifies", "BIGWIN-003")]
    public void AShallowTierStaysOffTheFeedEvenThoughDiscordCarriesIt()
    {
        var wins = Classify(
            Event(MixEnum.Phoenix, Array.Empty<ScoreHighlightsCapturedEvent.HighlightedChange>(),
                FolderProgress("S22", 40, PhoenixLetterGrade.AAPlus, fromTier: 20)),
            Charts(), Snapshot());

        Assert.Empty(wins);
    }

    [Fact]
    [Trait("Verifies", "BIGWIN-003")]
    public void AGradeClimbCountsOnlyFromSUpward()
    {
        var below = Classify(
            Event(MixEnum.Phoenix, Array.Empty<ScoreHighlightsCapturedEvent.HighlightedChange>(),
                FolderProgress("S22", 40, PhoenixLetterGrade.AAAPlus, fromGrade: PhoenixLetterGrade.AAA)),
            Charts(), Snapshot());
        var atS = Classify(
            Event(MixEnum.Phoenix, Array.Empty<ScoreHighlightsCapturedEvent.HighlightedChange>(),
                FolderProgress("S22", 40, PhoenixLetterGrade.S, fromGrade: PhoenixLetterGrade.AAAPlus)),
            Charts(), Snapshot());

        Assert.Empty(below);
        Assert.Equal("S", Assert.Single(atS).Detail);
    }

    [Fact]
    [Trait("Verifies", "BIGWIN-003")]
    public void ALampDoesNotDoubleUpAsProgressAndACompletion()
    {
        var wins = Classify(
            Event(MixEnum.Phoenix, Array.Empty<ScoreHighlightsCapturedEvent.HighlightedChange>(),
                FolderPassLamp("S24"),
                FolderProgress("S24", 100, PhoenixLetterGrade.APlus, fromTier: 80)),
            Charts(), Snapshot());

        var win = Assert.Single(wins);
        Assert.Equal(WinKind.FolderComplete, win.Kind);
    }

    [Fact]
    [Trait("Verifies", "BIGWIN-004")]
    public void DifficultyTitleCompletionIsABigTitle()
    {
        var wins = Classify(
            Event(MixEnum.Phoenix, Array.Empty<ScoreHighlightsCapturedEvent.HighlightedChange>(),
                TitleCompleted(DifficultyTitle)),
            new Dictionary<Guid, Chart>(), Snapshot());

        var win = Assert.Single(wins);
        Assert.Equal(WinKind.BigTitle, win.Kind);
        Assert.Equal(DifficultyTitle, win.TitleName);
    }

    [Fact]
    [Trait("Verifies", "BIGWIN-004")]
    public void AnyEarnedTitleIsAWinWithNoRarityClaim()
    {
        var wins = Classify(
            Event(MixEnum.Phoenix, Array.Empty<ScoreHighlightsCapturedEvent.HighlightedChange>(),
                TitleCompleted("SCROOGE")),
            new Dictionary<Guid, Chart>(), Snapshot());

        var win = Assert.Single(wins);
        Assert.Equal(WinKind.BigTitle, win.Kind);
        Assert.Equal("SCROOGE", win.TitleName);
        Assert.Null(win.RarityShare);
    }

    [Fact]
    [Trait("Verifies", "BIGWIN-004")]
    public void TheDefaultTitleNeverAnnounces()
    {
        var phoenix = Classify(
            Event(MixEnum.Phoenix, Array.Empty<ScoreHighlightsCapturedEvent.HighlightedChange>(),
                TitleCompleted("Beginner")),
            new Dictionary<Guid, Chart>(), Snapshot());
        var phoenix2 = Classify(
            Event(MixEnum.Phoenix2, Array.Empty<ScoreHighlightsCapturedEvent.HighlightedChange>(),
                TitleCompleted("BEGINNER")),
            new Dictionary<Guid, Chart>(), Snapshot());

        Assert.Empty(phoenix);
        Assert.Empty(phoenix2);
    }

    [Fact]
    [Trait("Verifies", "BIGWIN-002")]
    public void APgFewerThanOnePercentHoldOnAHardChartIsNotable()
    {
        var chartId = Guid.NewGuid();
        var wins = Classify(
            Event(MixEnum.Phoenix, new[] { Change(chartId, plate: "Perfect Game") }),
            Charts(Chart(chartId, 24)), Snapshot(pg: (chartId, 5), activePlayers: 1463));

        var win = Assert.Single(wins);
        Assert.Equal(WinKind.NotablePg, win.Kind);
        Assert.Equal(chartId, win.ChartId);
        Assert.True(win.RarityShare < 0.01);
    }

    [Fact]
    [Trait("Verifies", "GHOST-006")]
    [Trait("Verifies", "BIGWIN-002")]
    public void APgNobodyElseHoldsOnAGhostChartIsNoBigWin()
    {
        var ghost = new ChartBuilder().WithMix(MixEnum.Rise).WithType(ChartType.Single).WithLevel(23).AsGhost()
            .Build();

        var wins = Classify(Event(MixEnum.Rise, new[] { Change(ghost.Id, plate: "Perfect Game", newScore: 1_000_000) }),
            Charts(ghost), Snapshot());

        Assert.Empty(wins);
    }

    [Fact]
    [Trait("Verifies", "BIGWIN-002")]
    public void APgBelowTheLevelFloorIsNotNotable()
    {
        var chartId = Guid.NewGuid();
        var wins = Classify(
            Event(MixEnum.Phoenix, new[] { Change(chartId, plate: "Perfect Game") }),
            Charts(Chart(chartId, 19)), Snapshot(pg: (chartId, 1), activePlayers: 1463));

        Assert.Empty(wins);
    }

    [Fact]
    [Trait("Verifies", "BIGWIN-002")]
    public void ACommonPgIsNotNotable()
    {
        var chartId = Guid.NewGuid();
        var wins = Classify(
            Event(MixEnum.Phoenix, new[] { Change(chartId, plate: "Perfect Game") }),
            Charts(Chart(chartId, 24)), Snapshot(pg: (chartId, 100), activePlayers: 1463));

        Assert.Empty(wins);
    }

    [Fact]
    [Trait("Verifies", "BIGWIN-002")]
    public void ATopTenPumbilityScoreIsAWin()
    {
        var chartId = Guid.NewGuid();
        var wins = Classify(
            Event(MixEnum.Phoenix,
                new[] { Change(chartId, HighlightFlags.PumbilityTop50, new HighlightDetail(PumbilityRank: 10)) }),
            Charts(Chart(chartId, 26)), Snapshot());

        var win = Assert.Single(wins);
        Assert.Equal(WinKind.TopPumbility, win.Kind);
        Assert.Equal(10, win.Rank);
    }

    [Fact]
    [Trait("Verifies", "BIGWIN-002")]
    public void APumbilityRankPastTenIsNotAWin()
    {
        var chartId = Guid.NewGuid();
        var wins = Classify(
            Event(MixEnum.Phoenix,
                new[] { Change(chartId, HighlightFlags.PumbilityTop50, new HighlightDetail(PumbilityRank: 11)) }),
            Charts(Chart(chartId, 26)), Snapshot());

        Assert.Empty(wins);
    }

    [Fact]
    [Trait("Verifies", "BIGWIN-002")]
    public void TheBestScoreAmongPeersIsPeerEliteAtPositionOne()
    {
        var chartId = Guid.NewGuid();
        var wins = Classify(
            Event(MixEnum.Phoenix,
                new[] { Change(chartId, HighlightFlags.ScoreQuality90, new HighlightDetail(PeerCount: 20, PeerBetterCount: 0)) }),
            Charts(Chart(chartId, 25)), Snapshot());

        var win = Assert.Single(wins);
        Assert.Equal(WinKind.PeerElite, win.Kind);
        Assert.Equal(1, win.Rank);
    }

    [Fact]
    [Trait("Verifies", "BIGWIN-002")]
    public void ATopFivePercentButNotFirstScoreCarriesItsPositionAndFraction()
    {
        var chartId = Guid.NewGuid();
        var wins = Classify(
            Event(MixEnum.Phoenix,
                new[] { Change(chartId, HighlightFlags.ScoreQuality90, new HighlightDetail(PeerCount: 100, PeerBetterCount: 3)) }),
            Charts(Chart(chartId, 25)), Snapshot());

        var win = Assert.Single(wins);
        Assert.Equal(WinKind.PeerElite, win.Kind);
        Assert.Equal(4, win.Rank);
        Assert.Equal(0.04, win.RarityShare);
    }

    [Fact]
    [Trait("Verifies", "BIGWIN-002")]
    public void AScoreOutsideTheTopFivePercentIsNotPeerElite()
    {
        var chartId = Guid.NewGuid();
        var wins = Classify(
            Event(MixEnum.Phoenix,
                new[] { Change(chartId, HighlightFlags.ScoreQuality90, new HighlightDetail(PeerCount: 20, PeerBetterCount: 2)) }),
            Charts(Chart(chartId, 25)), Snapshot());

        Assert.Empty(wins);
    }

    [Fact]
    [Trait("Verifies", "BIGWIN-002")]
    public void ASmallCohortIsNotPeerElite()
    {
        var chartId = Guid.NewGuid();
        var wins = Classify(
            Event(MixEnum.Phoenix,
                new[] { Change(chartId, HighlightFlags.ScoreQuality90, new HighlightDetail(PeerCount: 5, PeerBetterCount: 0)) }),
            Charts(Chart(chartId, 25)), Snapshot());

        Assert.Empty(wins);
    }

    [Fact]
    [Trait("Verifies", "BIGWIN-002")]
    public void OneOfTheFirstThreePassesInAFolderIsAWin()
    {
        var chartId = Guid.NewGuid();
        var wins = Classify(
            Event(MixEnum.Phoenix,
                new[] { Change(chartId, HighlightFlags.FolderDebut, new HighlightDetail(FolderDebutOrdinal: 3)) }),
            Charts(Chart(chartId, 23)), Snapshot());

        var win = Assert.Single(wins);
        Assert.Equal(WinKind.FolderFirst, win.Kind);
        Assert.Equal(3, win.Rank);
    }

    [Fact]
    [Trait("Verifies", "BIGWIN-002")]
    public void TheFourthPassInAFolderIsNotAWin()
    {
        var chartId = Guid.NewGuid();
        var wins = Classify(
            Event(MixEnum.Phoenix,
                new[] { Change(chartId, HighlightFlags.FolderDebut, new HighlightDetail(FolderDebutOrdinal: 4)) }),
            Charts(Chart(chartId, 23)), Snapshot());

        Assert.Empty(wins);
    }

    [Fact]
    [Trait("Verifies", "BIGWIN-002")]
    public void APerfectGameIsNeverAlsoCountedAsPeerElite()
    {
        var chartId = Guid.NewGuid();
        var wins = Classify(
            Event(MixEnum.Phoenix, new[]
            {
                Change(chartId, HighlightFlags.ScoreQuality90, new HighlightDetail(PeerCount: 20, PeerBetterCount: 0),
                    plate: "Perfect Game")
            }),
            Charts(Chart(chartId, 24)), Snapshot(pg: (chartId, 100), activePlayers: 1463));

        Assert.Empty(wins);
    }

    [Fact]
    [Trait("Verifies", "BIGWIN-003")]
    public void AFullFolderClearIsAFolderCompleteWin()
    {
        var wins = Classify(
            Event(MixEnum.Phoenix, Array.Empty<ScoreHighlightsCapturedEvent.HighlightedChange>(),
                FolderPassLamp("D23")),
            new Dictionary<Guid, Chart>(), Snapshot());

        var win = Assert.Single(wins);
        Assert.Equal(WinKind.FolderComplete, win.Kind);
        Assert.Equal("D23", win.Difficulty);
    }

    [Fact]
    [Trait("Verifies", "BIGWIN-002")]
    public void AChartWinCarriesTheScore()
    {
        var chartId = Guid.NewGuid();
        var wins = Classify(
            Event(MixEnum.Phoenix,
                new[]
                {
                    Change(chartId, HighlightFlags.PumbilityTop50, new HighlightDetail(PumbilityRank: 3),
                        newScore: 998_000)
                }),
            Charts(Chart(chartId, 26)), Snapshot());

        var win = Assert.Single(wins);
        Assert.Equal(WinKind.TopPumbility, win.Kind);
        Assert.Equal(998_000, win.Score);
    }

    [Fact]
    [Trait("Verifies", "BIGWIN-007")]
    public void TheSummaryIsCappedAtFourWins()
    {
        var wins = Classify(
            Event(MixEnum.Phoenix, Array.Empty<ScoreHighlightsCapturedEvent.HighlightedChange>(),
                TitleCompleted("Expert Lv. 1"), TitleCompleted("Expert Lv. 2"), TitleCompleted("Expert Lv. 3"),
                TitleCompleted("Expert Lv. 4"), TitleCompleted("Expert Lv. 5")),
            new Dictionary<Guid, Chart>(), Snapshot());

        Assert.Equal(PlayerHighlightPolicy.MaxWinsPerEvent, wins.Count);
    }

    [Fact]
    [Trait("Verifies", "BIGWIN-001")]
    public void ABatchWithNoBigWinsYieldsNothing()
    {
        var chartId = Guid.NewGuid();
        var wins = Classify(
            Event(MixEnum.Phoenix, new[] { Change(chartId) }),
            Charts(Chart(chartId, 18)), Snapshot());

        Assert.Empty(wins);
    }

    [Fact]
    [Trait("Verifies", "BIGWIN-002")]
    public void AFolderDebutBelowFlooredCompetitiveLevelIsNotAWin()
    {
        var chartId = Guid.NewGuid();
        var wins = Classify(
            Event(MixEnum.Phoenix,
                new[] { Change(chartId, HighlightFlags.FolderDebut, new HighlightDetail(FolderDebutOrdinal: 1)) }),
            Charts(Chart(chartId, 20, ChartType.Double)), Snapshot(),
            Stats(doubles: 24.5));

        Assert.Empty(wins);
    }

    [Fact]
    [Trait("Verifies", "BIGWIN-002")]
    public void AFolderDebutAtTheFlooredCompetitiveLevelIsAWin()
    {
        var chartId = Guid.NewGuid();
        var wins = Classify(
            Event(MixEnum.Phoenix,
                new[] { Change(chartId, HighlightFlags.FolderDebut, new HighlightDetail(FolderDebutOrdinal: 2)) }),
            Charts(Chart(chartId, 24, ChartType.Double)), Snapshot(),
            Stats(doubles: 24.5));

        var win = Assert.Single(wins);
        Assert.Equal(WinKind.FolderFirst, win.Kind);
        Assert.Equal(2, win.Rank);
    }

    [Fact]
    [Trait("Verifies", "BIGWIN-002")]
    public void AFolderDebutIsGatedByTheCompetitiveLevelForItsOwnType()
    {
        var chartId = Guid.NewGuid();
        var wins = Classify(
            Event(MixEnum.Phoenix,
                new[] { Change(chartId, HighlightFlags.FolderDebut, new HighlightDetail(FolderDebutOrdinal: 1)) }),
            Charts(Chart(chartId, 20, ChartType.Single)), Snapshot(),
            Stats(singles: 18, doubles: 26));

        var win = Assert.Single(wins);
        Assert.Equal(WinKind.FolderFirst, win.Kind);
    }

    [Fact]
    [Trait("Verifies", "BIGWIN-004")]
    public void SeveralRungsOfOnePumbilityLadderRollIntoOneSpan()
    {
        var wins = Classify(
            Event(MixEnum.Phoenix2, Array.Empty<ScoreHighlightsCapturedEvent.HighlightedChange>(),
                TitleCompleted("[S] ADVANCED LV.7"), TitleCompleted("[S] ADVANCED LV.6"),
                TitleCompleted("[S] ADVANCED LV.9"), TitleCompleted("[S] ADVANCED LV.8")),
            Charts(), Snapshot());

        var win = Assert.Single(wins);
        Assert.Equal(WinKind.PumbilityTitleSpan, win.Kind);
        Assert.Equal("[S] ADVANCED LV.9", win.TitleName);
        Assert.Equal("[S] ADVANCED LV.6", win.Detail);
    }

    [Fact]
    [Trait("Verifies", "BIGWIN-004")]
    public void EachPumbilityPoolRollsUpSeparately()
    {
        var wins = Classify(
            Event(MixEnum.Phoenix2, Array.Empty<ScoreHighlightsCapturedEvent.HighlightedChange>(),
                TitleCompleted("[S] ADVANCED LV.6"), TitleCompleted("[S] ADVANCED LV.7"),
                TitleCompleted("[D] INTERMEDIATE LV.3"), TitleCompleted("[D] INTERMEDIATE LV.4")),
            Charts(), Snapshot());

        Assert.Equal(2, wins.Count);
        Assert.All(wins, w => Assert.Equal(WinKind.PumbilityTitleSpan, w.Kind));
        Assert.Contains(wins, w => w.TitleName == "[S] ADVANCED LV.7" && w.Detail == "[S] ADVANCED LV.6");
        Assert.Contains(wins, w => w.TitleName == "[D] INTERMEDIATE LV.4" && w.Detail == "[D] INTERMEDIATE LV.3");
    }

    [Fact]
    [Trait("Verifies", "BIGWIN-004")]
    public void SeveralRungsOfOneSkillTrackRollIntoOneSpanInTheTracksOrder()
    {
        var wins = Classify(
            Event(MixEnum.Rise, Array.Empty<ScoreHighlightsCapturedEvent.HighlightedChange>(),
                TitleCompleted("[RUN & STAIR S] LV.10"), TitleCompleted("[RUN & STAIR S] LV.9"),
                TitleCompleted("[MIX HD] LV.1"), TitleCompleted("[RUN & STAIR S] LV.11")),
            Charts(), Snapshot());

        Assert.Equal(2, wins.Count);
        Assert.Contains(wins, w => w.Kind == WinKind.PumbilityTitleSpan
                                   && w.Detail == "[RUN & STAIR S] LV.9" && w.TitleName == "[RUN & STAIR S] LV.11");
        Assert.Contains(wins, w => w.Kind == WinKind.BigTitle && w.TitleName == "[MIX HD] LV.1");
    }

    [Fact]
    [Trait("Verifies", "BIGWIN-004")]
    public void ATracksExpertTopsItsSpanAndSpecialistStandsAlone()
    {
        var wins = Classify(
            Event(MixEnum.Rise, Array.Empty<ScoreHighlightsCapturedEvent.HighlightedChange>(),
                TitleCompleted("[MIX HD] EXPERT"), TitleCompleted("SPECIALIST"), TitleCompleted("[MIX HD] LV.10")),
            Charts(), Snapshot());

        Assert.Equal(2, wins.Count);
        Assert.Contains(wins, w => w.Detail == "[MIX HD] LV.10" && w.TitleName == "[MIX HD] EXPERT");
        Assert.Contains(wins, w => w.Kind == WinKind.BigTitle && w.TitleName == "SPECIALIST");
    }

    [Fact]
    [Trait("Verifies", "BIGWIN-004")]
    [Trait("Verifies", "GHOST-006")]
    public void AFirstPassOnAGhostChartIsOneWinTheRungItEarned()
    {
        var ghost = new ChartBuilder().WithMix(MixEnum.Rise).WithSongName("Guitar Reverie")
            .WithType(ChartType.Single).WithLevel(13).AsGhost().Build();

        var wins = Classify(
            Event(MixEnum.Rise, new[] { Change(ghost.Id, newScore: 962_000) }, TitleCompleted("[DRILL & JACK S] LV.1")),
            Charts(ghost), Snapshot());

        var win = Assert.Single(wins);
        Assert.Equal((WinKind.BigTitle, "[DRILL & JACK S] LV.1"), (win.Kind, win.TitleName));
    }

    [Fact]
    [Trait("Verifies", "BIGWIN-004")]
    public void ALonePumbilityRungStaysAPlainTitleRow()
    {
        var wins = Classify(
            Event(MixEnum.Phoenix2, Array.Empty<ScoreHighlightsCapturedEvent.HighlightedChange>(),
                TitleCompleted("[S] ADVANCED LV.6")),
            Charts(), Snapshot());

        var win = Assert.Single(wins);
        Assert.Equal(WinKind.BigTitle, win.Kind);
        Assert.Equal("[S] ADVANCED LV.6", win.TitleName);
    }

    [Fact]
    [Trait("Verifies", "BIGWIN-004")]
    public void PhoenixDifficultyChainsDoNotRollUp()
    {
        var wins = Classify(
            Event(MixEnum.Phoenix, Array.Empty<ScoreHighlightsCapturedEvent.HighlightedChange>(),
                TitleCompleted("Expert Lv. 1"), TitleCompleted("Expert Lv. 2")),
            new Dictionary<Guid, Chart>(), Snapshot());

        Assert.Equal(2, wins.Count);
        Assert.All(wins, w => Assert.Equal(WinKind.BigTitle, w.Kind));
    }

    [Fact]
    [Trait("Verifies", "BIGWIN-005")]
    public void ALevelCrossingWithoutItsGemTitleIsAWin()
    {
        var wins = Classify(
            Event(MixEnum.Phoenix2, Array.Empty<ScoreHighlightsCapturedEvent.HighlightedChange>(),
                PumbilityGain(17_410.38, 17_602.69)),
            Charts(), Snapshot());

        var win = Assert.Single(wins);
        Assert.Equal(WinKind.PumbilityLevelUp, win.Kind);
        Assert.Equal(24, win.Rank);
        Assert.Equal(17_602.69, win.PoolValue);
    }

    [Fact]
    [Trait("Verifies", "BIGWIN-005")]
    public void AGainInsideOneRungSaysNothing()
    {
        var wins = Classify(
            Event(MixEnum.Phoenix2, Array.Empty<ScoreHighlightsCapturedEvent.HighlightedChange>(),
                PumbilityGain(17_610, 17_650)),
            Charts(), Snapshot());

        Assert.Empty(wins);
    }

    [Fact]
    [Trait("Verifies", "BIGWIN-005")]
    public void AGemTitleInTheSameBatchOutranksTheLevelRow()
    {
        var wins = Classify(
            Event(MixEnum.Phoenix2, Array.Empty<ScoreHighlightsCapturedEvent.HighlightedChange>(),
                PumbilityGain(17_950, 18_010), TitleCompleted("[P.B] RED BERYL")),
            Charts(), Snapshot());

        Assert.DoesNotContain(wins, w => w.Kind == WinKind.PumbilityLevelUp);
        Assert.Contains(wins, w => w.Kind == WinKind.BigTitle && w.TitleName == "[P.B] RED BERYL");
    }

    [Fact]
    [Trait("Verifies", "BIGWIN-005")]
    public void ASinglesLadderTitleNeverSuppressesTheLevel()
    {
        var wins = Classify(
            Event(MixEnum.Phoenix2, Array.Empty<ScoreHighlightsCapturedEvent.HighlightedChange>(),
                PumbilityGain(17_410.38, 17_602.69), TitleCompleted("[S] ADVANCED LV.2")),
            Charts(), Snapshot());

        Assert.Contains(wins, w => w.Kind == WinKind.PumbilityLevelUp);
    }

    [Fact]
    [Trait("Verifies", "BIGWIN-005")]
    public void PhoenixHasNoGemLadderAndMintsNoLevel()
    {
        var wins = Classify(
            Event(MixEnum.Phoenix, Array.Empty<ScoreHighlightsCapturedEvent.HighlightedChange>(),
                PumbilityGain(17_410.38, 17_602.69)),
            Charts(), Snapshot());

        Assert.Empty(wins);
    }

    [Fact]
    [Trait("Verifies", "BIGWIN-006")]
    public void ATopHardmodePlaceIsAWinAndAnOrdinaryOneIsNot()
    {
        var top = ClassifyHardmode(HardmodeGain(2999, 3339, "3|301"));
        var ordinary = ClassifyHardmode(HardmodeGain(2999, 3339, "102|301"));

        Assert.Contains(top, w => w.Kind == WinKind.HardmodeBoard && w.Rank == 3);
        Assert.DoesNotContain(ordinary, w => w.Kind == WinKind.HardmodeBoard);
    }

    [Fact]
    [Trait("Verifies", "BIGWIN-006")]
    public void CrossingAHardmodeRungIsAWinWithoutARankGate()
    {
        var wins = ClassifyHardmode(HardmodeGain(9800, 10200, "140|301"));

        Assert.Contains(wins, w => w.Kind == WinKind.HardmodeTitle);
    }

    [Fact]
    [Trait("Verifies", "BIGWIN-006")]
    public void MovingInsideOneRungIsNotATitleWin()
    {
        var wins = ClassifyHardmode(HardmodeGain(2999, 3339, "140|301"));

        Assert.DoesNotContain(wins, w => w.Kind == WinKind.HardmodeTitle);
    }

    [Fact]
    [Trait("Verifies", "BIGWIN-006")]
    public void HardmodeSaysNothingOnAMixWithoutACensus()
    {
        var wins = ClassifyHardmode(HardmodeGain(2999, 3339, "1|301"), MixEnum.Phoenix);

        Assert.DoesNotContain(wins, w => w.Kind is WinKind.HardmodeBoard or WinKind.HardmodeTitle);
    }

    [Fact]
    [Trait("Verifies", "BIGWIN-006")]
    public void OnlyTheCombinedPoolReachesTheFeeds()
    {
        var wins = ClassifyHardmode(new PlayerMilestoneRecord(
            MilestoneKind.HardmodeSinglesPumbilityGain, null, When, 1995, 2244, null, "1|257"));

        Assert.DoesNotContain(wins, w => w.Kind is WinKind.HardmodeBoard or WinKind.HardmodeTitle);
    }

    private static PlayerMilestoneRecord HardmodeGain(double from, double to, string standing) =>
        new(MilestoneKind.HardmodePumbilityGain, null, When, from, to, null, standing);

    private static IReadOnlyList<SignificantWin> ClassifyHardmode(PlayerMilestoneRecord milestone,
        MixEnum mix = MixEnum.Phoenix2) =>
        Classify(Event(mix, Array.Empty<ScoreHighlightsCapturedEvent.HighlightedChange>(), milestone),
            new Dictionary<Guid, Chart>(), Snapshot());
}
