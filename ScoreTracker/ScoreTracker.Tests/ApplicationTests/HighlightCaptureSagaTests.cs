using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MassTransit;
using MediatR;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.ChartIntelligence.Contracts.Queries;
using ScoreTracker.Domain.Events;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.PlayerProgress.Application;
using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.PlayerProgress.Contracts.Events;
using ScoreTracker.PlayerProgress.Contracts.Queries;
using ScoreTracker.PlayerProgress.Domain;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Tests.TestData;
using ScoreTracker.Tests.TestHelpers;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class HighlightCaptureSagaTests
{
    private static readonly DateTimeOffset Now = new(2026, 5, 1, 12, 0, 0, TimeSpan.Zero);
    private static readonly Guid UserId = Guid.NewGuid();

    [Fact]
    [Trait("Verifies", "HILITE-005")]
    public async Task CrownFlagsChartsInTheCurrentTop50()
    {
        var chart = new ChartBuilder().WithType(ChartType.Single).WithLevel(20).Build();
        var ctx = new HandlerContext();
        ctx.GivenCharts(chart);
        ctx.GivenBest(chart, 950000);
        ctx.GivenTop50(chart.Id);

        await ctx.Saga.Consume(ctx.Context(NewPassEvent(chart)));

        ctx.Highlights.Verify(h => h.UpsertFlags(MixEnum.Phoenix, UserId,
            It.Is<IEnumerable<ScoreHighlightWrite>>(w => w.Any(x =>
                x.ChartId == chart.Id && x.Flags.HasFlag(HighlightFlags.PumbilityTop50) && x.Level == 20
                && x.Detail != null && x.Detail.PumbilityRank == 1)),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task TheRetiredTitleProgressFlagIsNeverWritten()
    {
        var skillChart = new ChartBuilder().WithType(ChartType.Single).WithLevel(18)
            .WithSongName("Moonlight").Build();
        var plainChart = new ChartBuilder().WithType(ChartType.Single).WithLevel(20).Build();
        var ctx = new HandlerContext();
        ctx.GivenCharts(skillChart, plainChart);
        ctx.GivenBest(skillChart, 972000);
        ctx.GivenBest(plainChart, 910000);

        await ctx.Saga.Consume(ctx.Context(NewPassesEvent(skillChart, plainChart)));

        ctx.Highlights.Verify(h => h.UpsertFlags(It.IsAny<MixEnum>(), It.IsAny<Guid>(),
            It.Is<IEnumerable<ScoreHighlightWrite>>(w => w.Any(x =>
                x.Flags.HasFlag(HighlightFlags.TitleProgress))),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "HILITE-007")]
    public async Task ScoreQualityFlagsTopDecileAgainstComparablePlayers()
    {
        var chart = new ChartBuilder().WithType(ChartType.Single).WithLevel(20).Build();
        var ctx = new HandlerContext();
        ctx.GivenCharts(chart);
        ctx.GivenBest(chart, 950000);
        ctx.GivenCohort(chart, Enumerable.Range(0, 10).Select(i => (PhoenixScore)(900000 + i)).ToArray());

        await ctx.Saga.Consume(ctx.Context(NewPassEvent(chart)));

        ctx.Highlights.Verify(h => h.UpsertFlags(MixEnum.Phoenix, UserId,
            It.Is<IEnumerable<ScoreHighlightWrite>>(w => w.Any(x =>
                x.ChartId == chart.Id && x.Flags.HasFlag(HighlightFlags.ScoreQuality90)
                && x.Detail != null && x.Detail.PeerCount == 10 && x.Detail.PeerBetterCount == 0
                && x.Detail.PeerPgCount == 0)),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "HILITE-007")]
    public async Task ScoreQualityDoesNotFlagMidPackScores()
    {
        var chart = new ChartBuilder().WithType(ChartType.Single).WithLevel(20).Build();
        var ctx = new HandlerContext();
        ctx.GivenCharts(chart);
        ctx.GivenBest(chart, 910000);
        ctx.GivenCohort(chart, Enumerable.Range(0, 10)
            .Select(i => (PhoenixScore)(905000 + i * 10000)).ToArray());

        await ctx.Saga.Consume(ctx.Context(NewPassEvent(chart)));

        ctx.Highlights.Verify(h => h.UpsertFlags(It.IsAny<MixEnum>(), It.IsAny<Guid>(),
            It.Is<IEnumerable<ScoreHighlightWrite>>(w => w.Any(x =>
                x.Flags.HasFlag(HighlightFlags.ScoreQuality90))),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "HILITE-006")]
    public async Task AMidPackScoreStillRecordsWhereItStoodAmongPeers()
    {
        var chart = new ChartBuilder().WithType(ChartType.Single).WithLevel(20).Build();
        var ctx = new HandlerContext();
        ctx.GivenCharts(chart);
        ctx.GivenBest(chart, 910000);
        ctx.GivenCohort(chart, Enumerable.Range(0, 10)
            .Select(i => (PhoenixScore)(905000 + i * 10000)).ToArray());

        await ctx.Saga.Consume(ctx.Context(NewPassEvent(chart)));

        ctx.Highlights.Verify(h => h.UpsertFlags(It.IsAny<MixEnum>(), It.IsAny<Guid>(),
            It.Is<IEnumerable<ScoreHighlightWrite>>(w => w.Any(x =>
                x.ChartId == chart.Id
                && !x.Flags.HasFlag(HighlightFlags.ScoreQuality90)
                && x.Detail!.PeerPercentile != null
                && x.Detail.PeerCount == 10)),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "HILITE-006")]
    public async Task ACoOpChartCarriesNoPeerStanding()
    {
        var chart = new ChartBuilder().WithType(ChartType.CoOp).WithLevel(3).Build();
        var ctx = new HandlerContext();
        ctx.GivenCharts(chart);
        ctx.GivenBest(chart, 910000);

        await ctx.Saga.Consume(ctx.Context(NewPassEvent(chart)));

        ctx.Highlights.Verify(h => h.UpsertFlags(It.IsAny<MixEnum>(), It.IsAny<Guid>(),
            It.Is<IEnumerable<ScoreHighlightWrite>>(w => w.Any(x =>
                x.ChartId == chart.Id
                && x.Flags.HasFlag(HighlightFlags.FolderCompletion90)
                && (x.Detail == null || x.Detail.PeerPercentile == null)
                && !x.Flags.HasFlag(HighlightFlags.ScoreQuality90))),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "HILITE-009")]
    public async Task ACoOpFolderNeverDebuts()
    {
        var chart = new ChartBuilder().WithType(ChartType.CoOp).WithLevel(2).Build();
        var ctx = new HandlerContext();
        ctx.GivenCharts(chart);
        ctx.GivenBest(chart, 910000);

        await ctx.Saga.Consume(ctx.Context(NewPassEvent(chart)));

        ctx.Highlights.Verify(h => h.UpsertFlags(It.IsAny<MixEnum>(), It.IsAny<Guid>(),
            It.Is<IEnumerable<ScoreHighlightWrite>>(w => w.Any(x =>
                x.Flags.HasFlag(HighlightFlags.FolderDebut))),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "HILITE-010")]
    public async Task APlacementInsideTheOfficialBoardIsFlaggedWithItsDate()
    {
        var chart = new ChartBuilder().WithType(ChartType.Single).WithLevel(21).Build();
        var asOf = new DateTimeOffset(2026, 7, 27, 10, 30, 0, TimeSpan.Zero);
        var ctx = new HandlerContext();
        ctx.GivenCharts(chart);
        ctx.GivenBest(chart, 982140);
        ctx.OfficialPlacements.Setup(o => o.EstimatePlacements(It.IsAny<MixEnum>(), UserId,
                It.IsAny<IReadOnlyList<(Guid, int)>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, OfficialPlacementReading>
                { [chart.Id] = new(42, 100, asOf) });

        await ctx.Saga.Consume(ctx.Context(NewPassEvent(chart)));

        ctx.Highlights.Verify(h => h.UpsertFlags(It.IsAny<MixEnum>(), It.IsAny<Guid>(),
            It.Is<IEnumerable<ScoreHighlightWrite>>(w => w.Any(x =>
                x.ChartId == chart.Id
                && x.Flags.HasFlag(HighlightFlags.OfficialBoardPlacement)
                && x.Detail!.OfficialPlace == 42
                && x.Detail.OfficialBoardDepth == 100
                && x.Detail.OfficialAsOf == asOf)),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "HILITE-003")]
    [Trait("Verifies", "HILITE-010")]
    public async Task AFailedPlacementReadStillLetsTheCaptureShip()
    {
        var chart = new ChartBuilder().WithType(ChartType.Single).WithLevel(21).Build();
        var ctx = new HandlerContext();
        ctx.GivenCharts(chart);
        ctx.GivenBest(chart, 982140);
        ctx.GivenCohort(chart, new[] { (PhoenixScore)900000, (PhoenixScore)910000 });
        ctx.OfficialPlacements.Setup(o => o.EstimatePlacements(It.IsAny<MixEnum>(), UserId,
                It.IsAny<IReadOnlyList<(Guid, int)>>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("snapshot unavailable"));

        await ctx.Saga.Consume(ctx.Context(NewPassEvent(chart)));

        ctx.Highlights.Verify(h => h.UpsertFlags(It.IsAny<MixEnum>(), It.IsAny<Guid>(),
            It.Is<IEnumerable<ScoreHighlightWrite>>(w => w.Any(x =>
                x.ChartId == chart.Id && x.Detail!.OfficialPlace == null)),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "HILITE-007")]
    public async Task ScoreQualityDoesNotFlagAPerfectGameMostPeersAlsoHold()
    {
        var chart = new ChartBuilder().WithType(ChartType.Single).WithLevel(20).Build();
        var ctx = new HandlerContext();
        ctx.GivenCharts(chart);
        ctx.GivenBest(chart, 1000000);
        ctx.GivenCohort(chart, new[] { 940000, 960000, 1000000, 1000000, 1000000, 1000000 }
            .Select(s => (PhoenixScore)s).ToArray());

        await ctx.Saga.Consume(ctx.Context(NewPassEvent(chart)));

        ctx.Highlights.Verify(h => h.UpsertFlags(It.IsAny<MixEnum>(), It.IsAny<Guid>(),
            It.Is<IEnumerable<ScoreHighlightWrite>>(w => w.Any(x =>
                x.Flags.HasFlag(HighlightFlags.ScoreQuality90))),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "HILITE-006")]
    public async Task ScoreQualityIsSuppressedMoreThanFiveLevelsBelowCompetitive()
    {
        var chart = new ChartBuilder().WithType(ChartType.Single).WithLevel(14).Build();
        var ctx = new HandlerContext();
        ctx.GivenCharts(chart);
        ctx.GivenBest(chart, 950000);
        ctx.GivenCohort(chart, Enumerable.Range(0, 10).Select(i => (PhoenixScore)(900000 + i)).ToArray());

        await ctx.Saga.Consume(ctx.Context(NewPassEvent(chart)));

        ctx.Highlights.Verify(h => h.UpsertFlags(It.IsAny<MixEnum>(), It.IsAny<Guid>(),
            It.Is<IEnumerable<ScoreHighlightWrite>>(w => w.Any(x =>
                x.Flags.HasFlag(HighlightFlags.ScoreQuality90))),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "HILITE-006")]
    public async Task ScoreQualityStillFlagsExactlyFiveLevelsBelowCompetitive()
    {
        var chart = new ChartBuilder().WithType(ChartType.Single).WithLevel(15).Build();
        var ctx = new HandlerContext();
        ctx.GivenCharts(chart);
        ctx.GivenBest(chart, 950000);
        ctx.GivenCohort(chart, Enumerable.Range(0, 10).Select(i => (PhoenixScore)(900000 + i)).ToArray());

        await ctx.Saga.Consume(ctx.Context(NewPassEvent(chart)));

        ctx.Highlights.Verify(h => h.UpsertFlags(MixEnum.Phoenix, UserId,
            It.Is<IEnumerable<ScoreHighlightWrite>>(w => w.Any(x =>
                x.ChartId == chart.Id && x.Flags.HasFlag(HighlightFlags.ScoreQuality90))),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "FOLDER-008")]
    public async Task TouchedFoldersGetTheirStandingWritten()
    {
        var chart = new ChartBuilder().WithType(ChartType.Single).WithLevel(22).Build();
        var others = Enumerable.Range(0, 9)
            .Select(_ => new ChartBuilder().WithType(ChartType.Single).WithLevel(22).Build()).ToArray();
        var ctx = new HandlerContext();
        ctx.GivenCharts(others.Append(chart).ToArray());
        foreach (var passed in others.Take(3)) ctx.GivenBest(passed, 930000);
        ctx.GivenBest(chart, 930000);

        await ctx.Saga.Consume(ctx.Context(NewPassEvent(chart)));

        ctx.FolderLevels.Verify(f => f.Save(UserId,
            It.Is<IEnumerable<FolderLevelRecord>>(l => l.Single().Folder == "S22"
                                                       && l.Single().Size == 10
                                                       && l.Single().Played == 4
                                                       && l.Single().AverageScore == 930000
                                                       && l.Single().CompletionPercent == 40),
            It.IsAny<DateTimeOffset>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "FOLDER-008")]
    public async Task FoldersTheBatchNeverTouchedAreLeftAlone()
    {
        var touched = new ChartBuilder().WithType(ChartType.Single).WithLevel(22).Build();
        var untouched = new ChartBuilder().WithType(ChartType.Double).WithLevel(18).Build();
        var ctx = new HandlerContext();
        ctx.GivenCharts(touched, untouched);
        ctx.GivenBest(touched, 930000);
        ctx.GivenBest(untouched, 990000);

        await ctx.Saga.Consume(ctx.Context(NewPassEvent(touched)));

        ctx.FolderLevels.Verify(f => f.Save(UserId,
            It.Is<IEnumerable<FolderLevelRecord>>(l => l.All(x => x.Folder == "S22")),
            It.IsAny<DateTimeOffset>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "FOLDER-002")]
    public async Task ABrokenScoreCountsTowardNeitherCompletionNorTheAverage()
    {
        var chart = new ChartBuilder().WithType(ChartType.Single).WithLevel(22).Build();
        var broken = new ChartBuilder().WithType(ChartType.Single).WithLevel(22).Build();
        var ctx = new HandlerContext();
        ctx.GivenCharts(chart, broken);
        ctx.GivenBest(chart, 930000);
        ctx.GivenBrokenBest(broken, 999999);

        await ctx.Saga.Consume(ctx.Context(NewPassEvent(chart)));

        ctx.FolderLevels.Verify(f => f.Save(UserId,
            It.Is<IEnumerable<FolderLevelRecord>>(l => l.Single().Played == 1
                                                       && l.Single().AverageScore == 930000),
            It.IsAny<DateTimeOffset>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "FOLDER-012")]
    [Trait("Verifies", "HILITE-003")]
    public async Task AFailedFolderLevelWriteStillLetsTheCaptureShip()
    {
        var chart = new ChartBuilder().WithType(ChartType.Single).WithLevel(22).Build();
        var ctx = new HandlerContext();
        ctx.GivenCharts(chart);
        ctx.GivenBest(chart, 930000);
        ctx.FolderLevels.Setup(f => f.Save(It.IsAny<Guid>(), It.IsAny<IEnumerable<FolderLevelRecord>>(),
                It.IsAny<DateTimeOffset>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("projection is down"));
        var context = ctx.Context(NewPassEvent(chart));

        await ctx.Saga.Consume(context);

        Mock.Get(context).Verify(c => c.Publish(
            It.IsAny<ScoreHighlightsCapturedEvent>(), It.IsAny<CancellationToken>()), Times.Once);
        ctx.Highlights.Verify(h => h.UpsertFlags(It.IsAny<MixEnum>(), It.IsAny<Guid>(),
            It.IsAny<IEnumerable<ScoreHighlightWrite>>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "HILITE-009")]
    public async Task FolderDebutFlagsTheFirstPassesInAFolder()
    {
        var chart = new ChartBuilder().WithType(ChartType.Double).WithLevel(23).Build();
        var others = Enumerable.Range(0, 9)
            .Select(_ => new ChartBuilder().WithType(ChartType.Double).WithLevel(23).Build()).ToArray();
        var ctx = new HandlerContext();
        ctx.GivenCharts(others.Append(chart).ToArray());
        ctx.GivenBest(others[0], 920000);
        ctx.GivenBest(chart, 910000);

        await ctx.Saga.Consume(ctx.Context(NewPassEvent(chart)));

        ctx.Highlights.Verify(h => h.UpsertFlags(MixEnum.Phoenix, UserId,
            It.Is<IEnumerable<ScoreHighlightWrite>>(w => w.Any(x =>
                x.ChartId == chart.Id && x.Flags.HasFlag(HighlightFlags.FolderDebut)
                && x.Detail != null && x.Detail.FolderDebutOrdinal == 2)),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "HILITE-009")]
    public async Task FolderDebutStopsAfterTheThirdPass()
    {
        var chart = new ChartBuilder().WithType(ChartType.Double).WithLevel(23).Build();
        var others = Enumerable.Range(0, 9)
            .Select(_ => new ChartBuilder().WithType(ChartType.Double).WithLevel(23).Build()).ToArray();
        var ctx = new HandlerContext();
        ctx.GivenCharts(others.Append(chart).ToArray());
        foreach (var passed in others.Take(3)) ctx.GivenBest(passed, 920000);
        ctx.GivenBest(chart, 910000);

        await ctx.Saga.Consume(ctx.Context(NewPassEvent(chart)));

        ctx.Highlights.Verify(h => h.UpsertFlags(It.IsAny<MixEnum>(), It.IsAny<Guid>(),
            It.Is<IEnumerable<ScoreHighlightWrite>>(w => w.Any(x =>
                x.Flags.HasFlag(HighlightFlags.FolderDebut))),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "HILITE-009")]
    public async Task FolderDebutIsSuppressedBelowFlooredCompetitiveLevel()
    {
        var chart = new ChartBuilder().WithType(ChartType.Double).WithLevel(20).Build();
        var others = Enumerable.Range(0, 9)
            .Select(_ => new ChartBuilder().WithType(ChartType.Double).WithLevel(20).Build()).ToArray();
        var ctx = new HandlerContext();
        ctx.GivenCompetitive(singles: 24.5, doubles: 24.5);
        ctx.GivenCharts(others.Append(chart).ToArray());
        ctx.GivenBest(chart, 910000);

        await ctx.Saga.Consume(ctx.Context(NewPassEvent(chart)));

        ctx.Highlights.Verify(h => h.UpsertFlags(It.IsAny<MixEnum>(), It.IsAny<Guid>(),
            It.Is<IEnumerable<ScoreHighlightWrite>>(w => w.Any(x =>
                x.Flags.HasFlag(HighlightFlags.FolderDebut))),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "HILITE-009")]
    public async Task FolderDebutStillFlagsAtTheFlooredCompetitiveLevel()
    {
        var chart = new ChartBuilder().WithType(ChartType.Double).WithLevel(24).Build();
        var others = Enumerable.Range(0, 9)
            .Select(_ => new ChartBuilder().WithType(ChartType.Double).WithLevel(24).Build()).ToArray();
        var ctx = new HandlerContext();
        ctx.GivenCompetitive(singles: 24.5, doubles: 24.5);
        ctx.GivenCharts(others.Append(chart).ToArray());
        ctx.GivenBest(chart, 910000);

        await ctx.Saga.Consume(ctx.Context(NewPassEvent(chart)));

        ctx.Highlights.Verify(h => h.UpsertFlags(MixEnum.Phoenix, UserId,
            It.Is<IEnumerable<ScoreHighlightWrite>>(w => w.Any(x =>
                x.ChartId == chart.Id && x.Flags.HasFlag(HighlightFlags.FolderDebut)
                && x.Detail != null && x.Detail.FolderDebutOrdinal == 1)),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "HILITE-009")]
    public async Task FolderDebutIsGatedByTheCompetitiveLevelForItsOwnType()
    {
        var chart = new ChartBuilder().WithType(ChartType.Single).WithLevel(20).Build();
        var others = Enumerable.Range(0, 9)
            .Select(_ => new ChartBuilder().WithType(ChartType.Single).WithLevel(20).Build()).ToArray();
        var ctx = new HandlerContext();
        ctx.GivenCompetitive(singles: 18, doubles: 26);
        ctx.GivenCharts(others.Append(chart).ToArray());
        ctx.GivenBest(chart, 910000);

        await ctx.Saga.Consume(ctx.Context(NewPassEvent(chart)));

        ctx.Highlights.Verify(h => h.UpsertFlags(MixEnum.Phoenix, UserId,
            It.Is<IEnumerable<ScoreHighlightWrite>>(w => w.Any(x =>
                x.ChartId == chart.Id && x.Flags.HasFlag(HighlightFlags.FolderDebut))),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "HILITE-008")]
    public async Task FolderCompletionIsNotGatedByCompetitiveLevel()
    {
        var chart = new ChartBuilder().WithType(ChartType.Single).WithLevel(15).Build();
        var other = new ChartBuilder().WithType(ChartType.Single).WithLevel(15).Build();
        var ctx = new HandlerContext();
        ctx.GivenCompetitive(singles: 24.5, doubles: 24.5);
        ctx.GivenCharts(other, chart);
        ctx.GivenBest(other, 920000);
        ctx.GivenBest(chart, 910000);

        await ctx.Saga.Consume(ctx.Context(NewPassEvent(chart)));

        ctx.Highlights.Verify(h => h.UpsertFlags(MixEnum.Phoenix, UserId,
            It.Is<IEnumerable<ScoreHighlightWrite>>(w => w.Any(x =>
                x.ChartId == chart.Id && x.Flags.HasFlag(HighlightFlags.FolderCompletion90)
                && !x.Flags.HasFlag(HighlightFlags.FolderDebut))),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "HILITE-008")]
    public async Task FolderCompletionFlagsPassesInNearlyCompleteFolders()
    {
        var chart = new ChartBuilder().WithType(ChartType.Single).WithLevel(15).Build();
        var others = Enumerable.Range(0, 9)
            .Select(_ => new ChartBuilder().WithType(ChartType.Single).WithLevel(15).Build()).ToArray();
        var ctx = new HandlerContext();
        ctx.GivenCharts(others.Append(chart).ToArray());
        foreach (var passed in others.Take(8)) ctx.GivenBest(passed, 920000);
        ctx.GivenBest(chart, 910000);

        await ctx.Saga.Consume(ctx.Context(NewPassEvent(chart)));

        ctx.Highlights.Verify(h => h.UpsertFlags(MixEnum.Phoenix, UserId,
            It.Is<IEnumerable<ScoreHighlightWrite>>(w => w.Any(x =>
                x.ChartId == chart.Id && x.Flags.HasFlag(HighlightFlags.FolderCompletion90))),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "FOLDER-010")]
    [Trait("Verifies", "HILITE-015")]
    public async Task CompletingAFolderFiresPassGradeAndPlateLamps()
    {
        var chartA = new ChartBuilder().WithType(ChartType.Double).WithLevel(23).Build();
        var chartB = new ChartBuilder().WithType(ChartType.Double).WithLevel(23).Build();
        var ctx = new HandlerContext();
        ctx.GivenCharts(chartA, chartB);
        ctx.GivenBest(chartA, 981000);
        ctx.GivenBest(chartB, 970500);

        await ctx.Saga.Consume(ctx.Context(NewPassEvent(chartB)));

        ctx.Milestones.Verify(m => m.Append(MixEnum.Phoenix, UserId,
            It.Is<IEnumerable<PlayerMilestoneWrite>>(w =>
                w.Any(x => x.Kind == MilestoneKind.FolderPassLamp && x.Detail == "D23")
                && w.Any(x => x.Kind == MilestoneKind.FolderGradeLamp && x.Detail == "D23|S")
                && w.Any(x => x.Kind == MilestoneKind.FolderPlateLamp && x.Detail == "D23|FairGame")),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "FOLDER-010")]
    [Trait("Verifies", "HILITE-002")]
    public async Task FolderLampsRideThePublishedEvent()
    {
        var chartA = new ChartBuilder().WithType(ChartType.Double).WithLevel(23).Build();
        var chartB = new ChartBuilder().WithType(ChartType.Double).WithLevel(23).Build();
        var ctx = new HandlerContext();
        ctx.GivenCharts(chartA, chartB);
        ctx.GivenBest(chartA, 981000);
        ctx.GivenBest(chartB, 970500);
        var context = ctx.Context(NewPassEvent(chartB));

        await ctx.Saga.Consume(context);

        Mock.Get(context).Verify(c => c.Publish(
            It.Is<ScoreHighlightsCapturedEvent>(e =>
                e.Milestones.Any(m => m.Kind == MilestoneKind.FolderPassLamp && m.Detail == "D23")
                && e.Milestones.Any(m => m.Kind == MilestoneKind.FolderGradeLamp && m.Detail == "D23|S")),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "HILITE-017")]
    public async Task WeeklyPlacementChangesBecomeMilestones()
    {
        var chart = new ChartBuilder().WithType(ChartType.Double).WithLevel(21).Build();
        var ctx = new HandlerContext();
        ctx.GivenCharts(chart);

        await ctx.Saga.Consume(WeeklyContext(new UserWeeklyChartsProgressedEvent(UserId, chart.Id,
            1000000, "PerfectGame", false, 1, MixEnum.Phoenix)));

        ctx.Milestones.Verify(m => m.Append(MixEnum.Phoenix, UserId,
            It.Is<IEnumerable<PlayerMilestoneWrite>>(w => w.Any(x =>
                x.Kind == MilestoneKind.WeeklyPlacement && x.NewValue == 1
                && x.Title == chart.Song.Name && x.Detail == chart.DifficultyString
                && x.SessionId == null)),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    private static ConsumeContext<UserWeeklyChartsProgressedEvent> WeeklyContext(
        UserWeeklyChartsProgressedEvent message)
    {
        var ctx = new Mock<ConsumeContext<UserWeeklyChartsProgressedEvent>>();
        ctx.SetupGet(c => c.Message).Returns(message);
        ctx.SetupGet(c => c.CancellationToken).Returns(CancellationToken.None);
        return ctx.Object;
    }

    [Fact]
    [Trait("Verifies", "HILITE-001")]
    [Trait("Verifies", "HILITE-002")]
    public async Task RatingAndTitleStepsEnrichThePublishedSnapshot()
    {
        var chart = new ChartBuilder().WithType(ChartType.Single).WithLevel(20).Build();
        var sessionId = Guid.NewGuid();
        var ctx = new HandlerContext();
        ctx.GivenCharts(chart);
        ctx.GivenBest(chart, 950000);
        ctx.GivenRatingStep(
            new[] { new PlayerMilestoneRecord(MilestoneKind.PumbilityGain, sessionId, Now, 100, 150, null, null) },
            chart.Id);
        ctx.GivenTitleStep(
            new[]
            {
                new PlayerMilestoneRecord(MilestoneKind.TitleCompleted, sessionId, Now, null, null,
                    "Intermediate Lv. 1", null)
            },
            new TitleProgressDelta("Expert Lv. 4", 0.82, 0.86));
        var context = ctx.Context(NewPassEvent(chart, sessionId));

        await ctx.Saga.Consume(context);

        Mock.Get(context).Verify(c => c.Publish(
            It.Is<ScoreHighlightsCapturedEvent>(e =>
                e.Changes.Single().Flags.HasFlag(HighlightFlags.CompetitiveImprover)
                && e.Milestones.Any(m => m.Kind == MilestoneKind.PumbilityGain)
                && e.Milestones.Any(m => m.Kind == MilestoneKind.TitleCompleted)
                && e.TitleProgress.Single().Title == "Expert Lv. 4"),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task TheTitlesAnImportReportedReachTheTitleStepWithItsSession()
    {
        var chart = new ChartBuilder().WithType(ChartType.Single).WithLevel(20).Build();
        var sessionId = Guid.NewGuid();
        var ctx = new HandlerContext();
        ctx.GivenCharts(chart);
        ctx.GivenBest(chart, 950000);
        ctx.GivenTitleStep(Array.Empty<PlayerMilestoneRecord>());
        var e = PlayerScoresUpdatedEvent.Create(Now, UserId, MixEnum.Phoenix,
            new[]
            {
                new PlayerScoresUpdatedEvent.ScoreChange(chart.Id, IsNewPass: true, OldScore: null,
                    NewScore: 910000, Plate: "FairGame", IsBroken: false)
            }, sessionId, titlesFound: new[] { "RISE CHALLENGER" });

        await ctx.Saga.Consume(ctx.Context(e));

        ctx.Mediator.Verify(m => m.Send(It.Is<TitleSaga.CaptureSessionTitles>(c =>
                c.SessionId == sessionId && c.TitlesFound != null &&
                c.TitlesFound.SequenceEqual(new[] { "RISE CHALLENGER" })),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "HILITE-001")]
    public async Task ASnapshotWithNothingNoteworthyStillPublishes()
    {
        var chart = new ChartBuilder().WithType(ChartType.Single).WithLevel(20).Build();
        var sessionId = Guid.NewGuid();
        var ctx = new HandlerContext();
        var context = ctx.Context(NewPassEvent(chart, sessionId));

        await ctx.Saga.Consume(context);

        Mock.Get(context).Verify(c => c.Publish(
            It.Is<ScoreHighlightsCapturedEvent>(e => e.SessionId == sessionId),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "HILITE-003")]
    public async Task AFailedStepShipsTheSnapshotWithoutItsSection()
    {
        var chart = new ChartBuilder().WithType(ChartType.Single).WithLevel(20).Build();
        var ctx = new HandlerContext();
        ctx.GivenCharts(chart);
        ctx.GivenBest(chart, 950000);
        ctx.Mediator.Setup(m => m.Send(It.IsAny<PlayerRatingSaga.CaptureSessionStats>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new Exception("recalc boom"));
        ctx.GivenTitleStep(new[]
        {
            new PlayerMilestoneRecord(MilestoneKind.TitleCompleted, null, Now, null, null, "Advanced Lv. 2", null)
        });
        var context = ctx.Context(NewPassEvent(chart));

        await ctx.Saga.Consume(context);

        Mock.Get(context).Verify(c => c.Publish(
            It.Is<ScoreHighlightsCapturedEvent>(e =>
                e.Milestones.All(m => m.Kind != MilestoneKind.PumbilityGain)
                && e.Milestones.Any(m => m.Kind == MilestoneKind.TitleCompleted)),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "FOLDER-010")]
    [Trait("Verifies", "HILITE-015")]
    public async Task IncompleteFoldersFireNoLamps()
    {
        var chart = new ChartBuilder().WithType(ChartType.Double).WithLevel(23).Build();
        var others = Enumerable.Range(0, 9)
            .Select(_ => new ChartBuilder().WithType(ChartType.Double).WithLevel(23).Build()).ToArray();
        var ctx = new HandlerContext();
        ctx.GivenCharts(others.Append(chart).ToArray());
        ctx.GivenBest(chart, 910000);

        await ctx.Saga.Consume(ctx.Context(NewPassEvent(chart)));

        ctx.Milestones.Verify(m => m.Append(It.IsAny<MixEnum>(), It.IsAny<Guid>(),
            It.IsAny<IEnumerable<PlayerMilestoneWrite>>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "HILITE-002")]
    public async Task PublishesCapturedEventCarryingFlagsAndSession()
    {
        var chart = new ChartBuilder().WithType(ChartType.Single).WithLevel(20).Build();
        var sessionId = Guid.NewGuid();
        var ctx = new HandlerContext();
        ctx.GivenCharts(chart);
        ctx.GivenBest(chart, 950000);
        ctx.GivenTop50(chart.Id);
        var context = ctx.Context(NewPassEvent(chart, sessionId));

        await ctx.Saga.Consume(context);

        Mock.Get(context).Verify(c => c.Publish(
            It.Is<ScoreHighlightsCapturedEvent>(e => e.UserId == UserId
                                                     && e.SessionId == sessionId
                                                     && e.OccurredAt == Now
                                                     && e.Changes.Single().ChartId == chart.Id
                                                     && e.Changes.Single().Flags
                                                         .HasFlag(HighlightFlags.PumbilityTop50)),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "FOLDER-012")]
    [Trait("Verifies", "HILITE-003")]
    public async Task PublishesUnFlaggedWhenCaptureItselfFails()
    {
        var chart = new ChartBuilder().WithType(ChartType.Single).WithLevel(20).Build();
        var ctx = new HandlerContext();
        ctx.Charts.Setup(c => c.GetCharts(It.IsAny<MixEnum>(), It.IsAny<DifficultyLevel?>(),
                It.IsAny<ChartType?>(), It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new Exception("boom"));
        var context = ctx.Context(NewPassEvent(chart));

        await ctx.Saga.Consume(context);

        Mock.Get(context).Verify(c => c.Publish(
            It.Is<ScoreHighlightsCapturedEvent>(e =>
                e.Changes.Single().Flags == HighlightFlags.None),
            It.IsAny<CancellationToken>()), Times.Once);
        ctx.Highlights.Verify(h => h.UpsertFlags(It.IsAny<MixEnum>(), It.IsAny<Guid>(),
            It.IsAny<IEnumerable<ScoreHighlightWrite>>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "FOLDER-010")]
    [Trait("Verifies", "HILITE-010")]
    public async Task ARiseFolderCompletionFiresItsLampsAndReadsItsFiftyButNeverAnOfficialBoard()
    {
        var chartA = new ChartBuilder().WithType(ChartType.HalfDouble).WithLevel(20).WithMix(MixEnum.Rise).Build();
        var chartB = new ChartBuilder().WithType(ChartType.HalfDouble).WithLevel(20).WithMix(MixEnum.Rise).Build();
        var ctx = new HandlerContext();
        ctx.GivenCharts(chartA, chartB);
        ctx.GivenBest(chartA, 981000);
        ctx.GivenBest(chartB, 970500);

        await ctx.Saga.Consume(ctx.Context(RisePassEvent(chartB, 970500)));

        ctx.Milestones.Verify(m => m.Append(MixEnum.Rise, UserId,
            It.Is<IEnumerable<PlayerMilestoneWrite>>(w =>
                w.Any(x => x.Kind == MilestoneKind.FolderPassLamp && x.Detail == "HD20")
                && w.Any(x => x.Kind == MilestoneKind.FolderGradeLamp && x.Detail == "HD20|SS")),
            It.IsAny<CancellationToken>()), Times.Once);
        ctx.Mediator.Verify(m => m.Send(It.Is<GetTop50ForPlayerQuery>(q => q.Mix == MixEnum.Rise),
            It.IsAny<CancellationToken>()), Times.Once);
        ctx.OfficialPlacements.Verify(o => o.EstimatePlacements(It.IsAny<MixEnum>(), It.IsAny<Guid>(),
            It.IsAny<IReadOnlyList<(Guid, int)>>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "HILITE-006")]
    public async Task ARiseHalfDoubleMeetsItsPeersOnTheDoublesLevel()
    {
        var chart = new ChartBuilder().WithType(ChartType.HalfDouble).WithLevel(20).WithMix(MixEnum.Rise).Build();
        var ctx = new HandlerContext();
        ctx.GivenCharts(chart);
        ctx.GivenBest(chart, 990000);
        ctx.GivenCompetitive(singles: 12, doubles: 20);
        ctx.GivenCohort(chart, new PhoenixScore[] { 900000, 950000, 960000 });

        await ctx.Saga.Consume(ctx.Context(RisePassEvent(chart, 990000)));

        ctx.PlayerStats.Verify(p => p.GetPlayersByCompetitiveRange(MixEnum.Rise, ChartType.HalfDouble, 20, .5,
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "HILITE-001")]
    public async Task ARiseSessionReachesTheRatingStep()
    {
        var chart = new ChartBuilder().WithType(ChartType.Single).WithLevel(20).WithMix(MixEnum.Rise).Build();
        var ctx = new HandlerContext();
        ctx.GivenCharts(chart);
        ctx.GivenBest(chart, 950000);
        ctx.GivenRatingStep(Array.Empty<PlayerMilestoneRecord>());

        await ctx.Saga.Consume(ctx.Context(RisePassEvent(chart, 950000)));

        ctx.Mediator.Verify(m => m.Send(It.Is<PlayerRatingSaga.CaptureSessionStats>(c => c.Mix == MixEnum.Rise),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "HILITE-001")]
    public async Task AQuietBatchPublishesAQuietSnapshot()
    {
        var chart = new ChartBuilder().WithType(ChartType.Single).WithLevel(20).WithMix(MixEnum.Rise).Build();
        var ctx = new HandlerContext();
        ctx.GivenCharts(chart);
        ctx.GivenBest(chart, 950000);
        var context = ctx.Context(RisePassEvent(chart, 950000) with { Announce = false });

        await ctx.Saga.Consume(context);

        Mock.Get(context).Verify(c => c.Publish(It.Is<ScoreHighlightsCapturedEvent>(e => !e.Announce),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    private static PlayerScoresUpdatedEvent RisePassEvent(Chart chart, int score)
    {
        return PlayerScoresUpdatedEvent.Create(Now, UserId, MixEnum.Rise,
            new[]
            {
                new PlayerScoresUpdatedEvent.ScoreChange(chart.Id, IsNewPass: true, OldScore: null,
                    NewScore: score, Plate: "FairGame", IsBroken: false)
            }, null);
    }

    [Fact]
    [Trait("Verifies", "HILITE-001")]
    public async Task ALegacyMixNeverReachesTheRatingStep()
    {
        var chart = new ChartBuilder().WithType(ChartType.Single).WithLevel(20).Build();
        var ctx = new HandlerContext();
        ctx.GivenCharts(chart);
        var legacyEvent = PlayerScoresUpdatedEvent.Create(Now, UserId, MixEnum.XX,
            new[]
            {
                new PlayerScoresUpdatedEvent.ScoreChange(chart.Id, IsNewPass: true, OldScore: null,
                    NewScore: 910000, Plate: "FairGame", IsBroken: false)
            }, null);

        await ctx.Saga.Consume(ctx.Context(legacyEvent));

        ctx.Mediator.Verify(m => m.Send(It.IsAny<PlayerRatingSaga.CaptureSessionStats>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    private static PlayerScoresUpdatedEvent NewPassesEvent(params Chart[] charts)
    {
        return PlayerScoresUpdatedEvent.Create(Now, UserId, MixEnum.Phoenix,
            charts.Select(c => new PlayerScoresUpdatedEvent.ScoreChange(c.Id, IsNewPass: true, OldScore: null,
                NewScore: 910000, Plate: "FairGame", IsBroken: false)).ToArray(), null);
    }

    private static PlayerScoresUpdatedEvent NewPassEvent(Chart chart, Guid? sessionId = null)
    {
        return PlayerScoresUpdatedEvent.Create(Now, UserId, MixEnum.Phoenix,
            new[]
            {
                new PlayerScoresUpdatedEvent.ScoreChange(chart.Id, IsNewPass: true, OldScore: null,
                    NewScore: 910000, Plate: "FairGame", IsBroken: false)
            }, sessionId);
    }

    [Fact]
    [Trait("Verifies", "HILITE-015")]
    [Trait("Verifies", "HILITE-019")]
    public async Task HardmodeMovementMintsAMilestonePerPoolThatMoved()
    {
        var chart = new ChartBuilder().WithType(ChartType.Single).WithLevel(21).Build();
        var ctx = new HandlerContext();
        ctx.GivenCharts(chart);
        ctx.GivenBest(chart, 950000);
        ctx.GivenHardmodeStep(new HardmodeSaga.HardmodePoolMove(2999.09, 3339.22, 11, 102, 301),
            singles: new HardmodeSaga.HardmodePoolMove(1995.50, 2244.10, 6, 112, 257));

        await ctx.Saga.Consume(ctx.Context(NewPassEvent(chart)));

        ctx.Milestones.Verify(m => m.Append(It.IsAny<MixEnum>(), UserId,
            It.Is<IEnumerable<PlayerMilestoneWrite>>(w =>
                w.Count() == 2
                && w.Any(x => x.Kind == MilestoneKind.HardmodePumbilityGain
                              && x.OldValue == 2999.09 && x.NewValue == 3339.22)
                && w.Any(x => x.Kind == MilestoneKind.HardmodeSinglesPumbilityGain)
                && w.All(x => x.Kind != MilestoneKind.HardmodeDoublesPumbilityGain)),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "HILITE-015")]
    public async Task AQuietHardmodePoolAnnouncesNothing()
    {
        var chart = new ChartBuilder().WithType(ChartType.Single).WithLevel(21).Build();
        var ctx = new HandlerContext();
        ctx.GivenCharts(chart);
        ctx.GivenBest(chart, 950000);
        ctx.GivenHardmodeStep(new HardmodeSaga.HardmodePoolMove(3339.22, 3339.22, 11, 102, 301));

        await ctx.Saga.Consume(ctx.Context(NewPassEvent(chart)));

        ctx.Milestones.Verify(m => m.Append(It.IsAny<MixEnum>(), UserId,
            It.Is<IEnumerable<PlayerMilestoneWrite>>(w => w.Any(x =>
                x.Kind == MilestoneKind.HardmodePumbilityGain)),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "HILITE-014")]
    [Trait("Verifies", "HILITE-019")]
    public async Task TheSkullFlagsAScoreInTheHardmodeFiftyAndCarriesItsSlotAndGain()
    {
        var chart = new ChartBuilder().WithType(ChartType.Single).WithLevel(21).Build();
        var ctx = new HandlerContext();
        ctx.GivenCharts(chart);
        ctx.GivenBest(chart, 950000);
        ctx.GivenHardmodeStep(new HardmodeSaga.HardmodePoolMove(0, 340.1, 1, 102, 301),
            ranks: new Dictionary<Guid, int> { [chart.Id] = 4 },
            gains: new Dictionary<Guid, double> { [chart.Id] = 340.1 });

        await ctx.Saga.Consume(ctx.Context(NewPassEvent(chart)));

        ctx.Highlights.Verify(h => h.UpsertFlags(It.IsAny<MixEnum>(), UserId,
            It.Is<IEnumerable<ScoreHighlightWrite>>(w => w.Any(x =>
                x.ChartId == chart.Id && x.Flags.HasFlag(HighlightFlags.HardmodeTop50) && x.Level == 21
                && x.Detail != null && x.Detail.HardmodeRank == 4 && x.Detail.HardmodeGain == 340.1)),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "HILITE-002")]
    public async Task TheSkullRidesThePublishedEventRatherThanTrailingIt()
    {
        var chart = new ChartBuilder().WithType(ChartType.Single).WithLevel(21).Build();
        var ctx = new HandlerContext();
        ctx.GivenCharts(chart);
        ctx.GivenBest(chart, 950000);
        ctx.GivenHardmodeStep(new HardmodeSaga.HardmodePoolMove(0, 340.1, 1, 1, 301),
            ranks: new Dictionary<Guid, int> { [chart.Id] = 4 },
            gains: new Dictionary<Guid, double> { [chart.Id] = 340.1 });

        var context = ctx.Context(NewPassEvent(chart));
        await ctx.Saga.Consume(context);

        Mock.Get(context).Verify(c => c.Publish(It.Is<ScoreHighlightsCapturedEvent>(e =>
                e.Changes.Any(ch => ch.ChartId == chart.Id
                                    && ch.Flags.HasFlag(HighlightFlags.HardmodeTop50)
                                    && ch.Detail!.HardmodeRank == 4)
                && e.Milestones.Any(m => m.Kind == MilestoneKind.HardmodePumbilityGain)),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "HILITE-014")]
    public async Task ABrokenBestNeverWearsTheSkull()
    {
        var chart = new ChartBuilder().WithType(ChartType.Single).WithLevel(21).Build();
        var ctx = new HandlerContext();
        ctx.GivenCharts(chart);
        ctx.GivenBrokenBest(chart, 950000);
        ctx.GivenHardmodeStep(new HardmodeSaga.HardmodePoolMove(0, 340.1, 1, 102, 301),
            ranks: new Dictionary<Guid, int> { [chart.Id] = 4 });

        await ctx.Saga.Consume(ctx.Context(NewPassEvent(chart)));

        ctx.Highlights.Verify(h => h.UpsertFlags(It.IsAny<MixEnum>(), UserId,
            It.Is<IEnumerable<ScoreHighlightWrite>>(w => w.Any(x =>
                x.Flags.HasFlag(HighlightFlags.HardmodeTop50))),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "HILITE-015")]
    public async Task ATotalThatWasNeverStoredIsNeverAnnounced()
    {
        var chart = new ChartBuilder().WithType(ChartType.Single).WithLevel(21).Build();
        var ctx = new HandlerContext();
        ctx.GivenCharts(chart);
        ctx.GivenBest(chart, 950000);
        ctx.GivenHardmodeStep(new HardmodeSaga.HardmodePoolMove(0, 3339.22, 11, 102, 301),
            ranks: new Dictionary<Guid, int> { [chart.Id] = 4 }, persisted: false);

        await ctx.Saga.Consume(ctx.Context(NewPassEvent(chart)));

        ctx.Milestones.Verify(m => m.Append(It.IsAny<MixEnum>(), UserId,
            It.Is<IEnumerable<PlayerMilestoneWrite>>(w => w.Any(x =>
                x.Kind == MilestoneKind.HardmodePumbilityGain)),
            It.IsAny<CancellationToken>()), Times.Never);
        ctx.Highlights.Verify(h => h.UpsertFlags(It.IsAny<MixEnum>(), UserId,
            It.Is<IEnumerable<ScoreHighlightWrite>>(w => w.Any(x =>
                x.Flags.HasFlag(HighlightFlags.HardmodeTop50))),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "HARDMODE-004")]
    [Trait("Verifies", "HILITE-003")]
    public async Task AFailedHardmodeStepStillPublishesTheSnapshot()
    {
        var chart = new ChartBuilder().WithType(ChartType.Single).WithLevel(21).Build();
        var ctx = new HandlerContext();
        ctx.GivenCharts(chart);
        ctx.GivenBest(chart, 950000);
        ctx.Mediator.Setup(m => m.Send(It.IsAny<HardmodeSaga.RepriceHardmodePool>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("board unreachable"));

        var context = ctx.Context(NewPassEvent(chart));
        await ctx.Saga.Consume(context);

        Mock.Get(context).Verify(c => c.Publish(It.Is<ScoreHighlightsCapturedEvent>(e =>
                e.Changes.Any(ch => ch.ChartId == chart.Id)
                && e.Milestones.All(m => m.Kind != MilestoneKind.HardmodePumbilityGain)),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    private sealed class HandlerContext
    {
        private readonly List<RecordedPhoenixScore> _bests = new();
        public Mock<IChartRepository> Charts { get; } = new();
        public Mock<IScoreReader> Scores { get; } = new();
        public Mock<IPlayerStatsReader> PlayerStats { get; } = new();
        public Mock<IScoreHighlightRepository> Highlights { get; } = new();
        public Mock<IPlayerMilestoneRepository> Milestones { get; } = new();
        public Mock<IPlayerFolderLevelRepository> FolderLevels { get; } = new();
        public Mock<IScoreAttemptReader> Attempts { get; } = new();
        public Mock<IOfficialPlacementReader> OfficialPlacements { get; } = new();

        public Mock<ISeasonReader> Seasons { get; } = FakeSeasons.None();
        public Mock<IMediator> Mediator { get; } = new();
        public HighlightCaptureSaga Saga { get; }

        public HandlerContext()
        {
            Scores.Setup(s => s.GetBestScores(It.IsAny<MixEnum>(), UserId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(_bests);
            Mediator.Setup(m => m.Send(It.IsAny<GetTop50ForPlayerQuery>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(Array.Empty<RecordedPhoenixScore>());
            Mediator.Setup(m => m.Send(It.IsAny<GetChartScoringLevelsQuery>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new Dictionary<Guid, double>());
            PlayerStats.Setup(p => p.GetStats(It.IsAny<MixEnum>(), UserId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new PlayerStatsRecord(UserId, 0, 1, 0, 0, 0, 0, 0, 1, 0, 0, 1, 0, 0, 1, 20, 20, 20));
            PlayerStats.Setup(p => p.GetPlayersByCompetitiveRange(It.IsAny<MixEnum>(), It.IsAny<ChartType>(),
                    It.IsAny<double>(), It.IsAny<double>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(Array.Empty<Guid>());
            Scores.Setup(s => s.GetPlayerScores(It.IsAny<MixEnum>(), It.IsAny<IEnumerable<Guid>>(),
                    It.IsAny<ChartType>(), It.IsAny<DifficultyLevel>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(Array.Empty<(Guid, RecordedPhoenixScore)>());
            FolderLevels.Setup(f => f.GetFolderLevels(It.IsAny<MixEnum>(), UserId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(Array.Empty<FolderLevelRecord>());
            Attempts.Setup(a => a.GetSessionAttemptCounts(UserId, It.IsAny<Guid>(),
                    It.IsAny<IReadOnlyList<Guid>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new Dictionary<Guid, int>());
            OfficialPlacements.Setup(o => o.EstimatePlacements(It.IsAny<MixEnum>(), UserId,
                    It.IsAny<IReadOnlyList<(Guid, int)>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new Dictionary<Guid, OfficialPlacementReading>());
            Mediator.Setup(m => m.Send(It.IsAny<HardmodeSaga.RepriceHardmodePool>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(HardmodeSaga.HardmodeReprice.None);
            Saga = new HighlightCaptureSaga(Charts.Object, Scores.Object, PlayerStats.Object,
                Highlights.Object, Milestones.Object, FolderLevels.Object, Mediator.Object,
                new MemoryCache(new MemoryCacheOptions()), FakeDateTime.At(Now).Object,
                Attempts.Object, OfficialPlacements.Object, Seasons.Object,
                NullLogger<HighlightCaptureSaga>.Instance);
        }

        public void GivenCompetitive(double singles, double doubles, double overall = 20)
        {
            PlayerStats.Setup(p => p.GetStats(It.IsAny<MixEnum>(), UserId, It.IsAny<CancellationToken>()))
                .ReturnsAsync(new PlayerStatsRecord(UserId, 0, 1, 0, 0, 0, 0, 0, 1, 0, 0, 1, 0, 0, 1,
                    overall, singles, doubles));
        }

        public void GivenCharts(params Chart[] charts)
        {
            Charts.Setup(c => c.GetCharts(It.IsAny<MixEnum>(), It.IsAny<DifficultyLevel?>(),
                    It.IsAny<ChartType?>(), It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(charts);
        }

        public void GivenBest(Chart chart, PhoenixScore score)
        {
            _bests.Add(new RecordedPhoenixScore(chart.Id, score, PhoenixPlate.FairGame, false, Now));
        }

        public void GivenBrokenBest(Chart chart, PhoenixScore score)
        {
            _bests.Add(new RecordedPhoenixScore(chart.Id, score, PhoenixPlate.FairGame, true, Now));
        }

        public void GivenTop50(params Guid[] chartIds)
        {
            Mediator.Setup(m => m.Send(It.IsAny<GetTop50ForPlayerQuery>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(chartIds
                    .Select(id => new RecordedPhoenixScore(id, 950000, PhoenixPlate.FairGame, false, Now))
                    .ToArray());
        }

        public void GivenRatingStep(PlayerMilestoneRecord[] milestones, params Guid[] improverChartIds)
        {
            Mediator.Setup(m => m.Send(It.IsAny<PlayerRatingSaga.CaptureSessionStats>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(new PlayerRatingSaga.SessionStatsResult(milestones, improverChartIds));
        }

        public void GivenHardmodeStep(HardmodeSaga.HardmodePoolMove combined,
            IReadOnlyDictionary<Guid, int>? ranks = null, IReadOnlyDictionary<Guid, double>? gains = null,
            HardmodeSaga.HardmodePoolMove? singles = null, HardmodeSaga.HardmodePoolMove? doubles = null,
            bool persisted = true)
        {
            Mediator.Setup(m => m.Send(It.IsAny<HardmodeSaga.RepriceHardmodePool>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new HardmodeSaga.HardmodeReprice(combined,
                    singles ?? HardmodeSaga.HardmodePoolMove.None,
                    doubles ?? HardmodeSaga.HardmodePoolMove.None,
                    (ranks ?? new Dictionary<Guid, int>()).Keys.ToHashSet(),
                    ranks ?? new Dictionary<Guid, int>(),
                    gains ?? new Dictionary<Guid, double>(),
                    persisted));
        }

        public void GivenTitleStep(PlayerMilestoneRecord[] milestones, params TitleProgressDelta[] progress)
        {
            Mediator.Setup(m => m.Send(It.IsAny<TitleSaga.CaptureSessionTitles>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(new TitleSaga.SessionTitlesResult(milestones, progress));
        }

        public void GivenCohort(Chart chart, PhoenixScore[] ascendingScores)
        {
            var players = new[] { Guid.NewGuid() };
            PlayerStats.Setup(p => p.GetPlayersByCompetitiveRange(It.IsAny<MixEnum>(), It.IsAny<ChartType>(),
                    It.IsAny<double>(), It.IsAny<double>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(players);
            Scores.Setup(s => s.GetPlayerScores(It.IsAny<MixEnum>(), It.IsAny<IEnumerable<Guid>>(),
                    It.IsAny<ChartType>(), It.IsAny<DifficultyLevel>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(ascendingScores
                    .Select(s => (players[0],
                        new RecordedPhoenixScore(chart.Id, s, PhoenixPlate.FairGame, false, Now)))
                    .ToArray());
        }

        public ConsumeContext<PlayerScoresUpdatedEvent> Context(PlayerScoresUpdatedEvent message)
        {
            var ctx = new Mock<ConsumeContext<PlayerScoresUpdatedEvent>>();
            ctx.SetupGet(c => c.Message).Returns(message);
            ctx.SetupGet(c => c.CancellationToken).Returns(CancellationToken.None);
            return ctx.Object;
        }
    }
}
