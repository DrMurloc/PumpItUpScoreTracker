using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Microsoft.Extensions.Caching.Memory;
using Moq;
using ScoreTracker.Catalog.Application;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Catalog.Domain;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Tests.TestData;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class GetHoldTickProfileHandlerTests
{
    private readonly Mock<IMediator> _mediator = new();
    private readonly Mock<IChartSkillMetricRepository> _metrics = new();

    private GetHoldTickProfileHandler BuildHandler()
    {
        return new GetHoldTickProfileHandler(_mediator.Object, _metrics.Object,
            new MemoryCache(new MemoryCacheOptions()));
    }

    private void SetupCharts(MixEnum mix, params Chart[] charts)
    {
        _mediator.Setup(m => m.Send(new GetChartsQuery(mix), It.IsAny<CancellationToken>()))
            .ReturnsAsync(charts);
    }

    private void SetupMetrics(params (Guid ChartId, int TapRows, int HoldRows, int HoldTicks)[] rows)
    {
        _metrics.Setup(m => m.GetMetricsByChart(PiuCenterMetrics.Source, It.IsAny<CancellationToken>()))
            .ReturnsAsync(rows.ToDictionary(
                r => r.ChartId,
                r => (IReadOnlyList<ChartSkillMetric>)new[]
                {
                    new ChartSkillMetric(r.ChartId, PiuCenterMetrics.TapRows, r.TapRows, null),
                    new ChartSkillMetric(r.ChartId, PiuCenterMetrics.HoldRows, r.HoldRows, null),
                    new ChartSkillMetric(r.ChartId, PiuCenterMetrics.HoldTicks, r.HoldTicks, null)
                }));
    }

    [Fact]
    [Trait("Verifies", "PSCALC-019")]
    public async Task SharesDeriveFromNoteCountMinusTapRowsPerLevel()
    {
        var charts = Enumerable.Range(0, 6)
            .Select(i => new ChartBuilder().WithLevel(18).WithNoteCount(1000).Build())
            .ToArray();
        SetupCharts(MixEnum.Phoenix, charts);
        SetupMetrics(charts.Select((c, i) => (c.Id, 1000 - i * 100, 10, i * 100)).ToArray());

        var profile = await BuildHandler().Handle(new GetHoldTickProfileQuery(MixEnum.Phoenix),
            CancellationToken.None);

        Assert.Equal(6, profile.ChartsMeasured);
        Assert.Equal(charts.Select((c, i) => (c.Id, 18, i / 10.0)).OrderBy(c => c.Id),
            profile.Charts.Select(c => (c.ChartId, c.Level, c.Share)).OrderBy(c => c.ChartId));
        var level = Assert.Single(profile.Levels);
        Assert.Equal(18, level.Level);
        Assert.Equal(6, level.Charts);
        Assert.Equal(.3, level.MedianShare, 3);
        Assert.Equal(.5, profile.MostTicks.First().Share, 3);
        Assert.Equal(0, profile.FewestTicksFifteenPlus.First().Share, 3);
    }

    [Fact]
    [Trait("Verifies", "PSCALC-019")]
    public async Task ReSteppedChartsAreGatedOut()
    {
        var negative = new ChartBuilder().WithLevel(16).WithNoteCount(500).Build();
        var noHoldOverrun = new ChartBuilder().WithLevel(16).WithNoteCount(830).Build();
        var clean = new ChartBuilder().WithLevel(16).WithNoteCount(1000).Build();
        SetupCharts(MixEnum.Phoenix, negative, noHoldOverrun, clean);
        SetupMetrics((negative.Id, 600, 40, 200), (noHoldOverrun.Id, 442, 0, 0), (clean.Id, 600, 50, 400));

        var profile = await BuildHandler().Handle(new GetHoldTickProfileQuery(MixEnum.Phoenix),
            CancellationToken.None);

        var measured = Assert.Single(profile.MostTicks);
        Assert.Equal(clean.Id, measured.ChartId);
        Assert.Equal(400, measured.HoldTicks);
        Assert.Equal(1, profile.ChartsMeasured);
    }

    [Fact]
    [Trait("Verifies", "CATALOG-011")]
    [Trait("Verifies", "PSCALC-019")]
    public async Task PhoenixTwoFallsBackToThePhoenixNoteCountWhereItsOwnIsNull()
    {
        var chart = new ChartBuilder().WithLevel(20).Build();
        var phoenixTwin = chart with { NoteCount = 900 };
        SetupCharts(MixEnum.Phoenix2, chart);
        SetupCharts(MixEnum.Phoenix, phoenixTwin);
        SetupMetrics((chart.Id, 450, 30, 450));

        var profile = await BuildHandler().Handle(new GetHoldTickProfileQuery(MixEnum.Phoenix2),
            CancellationToken.None);

        var measured = Assert.Single(profile.MostTicks);
        Assert.Equal(900, measured.NoteCount);
        Assert.Equal(450, measured.HoldTicks);
        Assert.Equal(.5, measured.Share, 3);
    }

    [Fact]
    [Trait("Verifies", "PSCALC-021")]
    public async Task AnEmptyProfileIsNeverCachedSoTheSnapshotUploadShowsUpImmediately()
    {
        var chart = new ChartBuilder().WithLevel(18).WithNoteCount(1000).Build();
        SetupCharts(MixEnum.Phoenix, chart);
        SetupMetrics();
        var handler = BuildHandler();

        Assert.Equal(0, (await handler.Handle(new GetHoldTickProfileQuery(MixEnum.Phoenix),
            CancellationToken.None)).ChartsMeasured);

        SetupMetrics((chart.Id, 600, 50, 400));
        var afterUpload = await handler.Handle(new GetHoldTickProfileQuery(MixEnum.Phoenix),
            CancellationToken.None);
        Assert.Equal(1, afterUpload.ChartsMeasured);

        await handler.Handle(new GetHoldTickProfileQuery(MixEnum.Phoenix), CancellationToken.None);
        _metrics.Verify(m => m.GetMetricsByChart(PiuCenterMetrics.Source, It.IsAny<CancellationToken>()),
            Times.Exactly(2));
    }

    [Fact]
    [Trait("Verifies", "PSCALC-019")]
    public async Task AFileThatCannotAccountForItsInferredTicksIsGatedOut()
    {
        var destination = new ChartBuilder().WithLevel(20).WithNoteCount(803).Build();
        var iolite = new ChartBuilder().WithLevel(20).WithNoteCount(1000).Build();
        SetupCharts(MixEnum.Phoenix, destination, iolite);
        SetupMetrics((destination.Id, 278, 30, 123), (iolite.Id, 156, 290, 848));

        var profile = await BuildHandler().Handle(new GetHoldTickProfileQuery(MixEnum.Phoenix),
            CancellationToken.None);

        var measured = Assert.Single(profile.MostTicks);
        Assert.Equal(iolite.Id, measured.ChartId);
        Assert.Equal(1, profile.ChartsMeasured);
    }

    [Fact]
    [Trait("Verifies", "PSCALC-019")]
    public async Task ChartsWithoutBankedTapRowsAreAbsentNotZero()
    {
        var unbanked = new ChartBuilder().WithLevel(18).WithNoteCount(1000).Build();
        SetupCharts(MixEnum.Phoenix, unbanked);
        SetupMetrics();

        var profile = await BuildHandler().Handle(new GetHoldTickProfileQuery(MixEnum.Phoenix),
            CancellationToken.None);

        Assert.Equal(0, profile.ChartsMeasured);
        Assert.Empty(profile.Levels);
    }
}
