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
using ScoreTracker.Catalog.Domain;
using ScoreTracker.SharedKernel.Enums;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class GetSongLineHandlerTests
{
    private static readonly Guid ChartId = Guid.NewGuid();
    private static readonly DateTimeOffset Banked = new(2026, 8, 30, 12, 0, 0, TimeSpan.Zero);

    private readonly MemoryCache _cache = new(new MemoryCacheOptions());
    private readonly Mock<IChartStepChartRepository> _stepCharts = new();

    private Task<SongLineRecord?> Ask(MixEnum mix = MixEnum.Phoenix2)
    {
        return new GetSongLineHandler(_stepCharts.Object, _cache).Handle(new GetSongLineQuery(ChartId, mix),
            CancellationToken.None);
    }

    private void Bank(IEnumerable<decimal> steps, IReadOnlyList<SnapshotSegment> sections, int? meter = 20,
        DateTimeOffset? at = null, StepChartVisibility onPhoenix = StepChartVisibility.Full,
        params SnapshotHold[] holds)
    {
        var rows = steps.Select(time => new EnrichedRow(time) { PanelMask = 1, LeftMask = 1, Quant = 4 }).ToList();
        _stepCharts.Setup(s => s.Get(ChartId, It.IsAny<CancellationToken>())).ReturnsAsync(new BankedStepChart("82626",
            at ?? Banked, StepChartPayloadCodec.Encode(new EnrichedStepChart(5, true, rows, holds,
                Array.Empty<decimal>(), sections, Array.Empty<SnapshotRange>(),
                new Dictionary<MixEnum, StepChartVerdict>
                {
                    [MixEnum.Phoenix] = new(onPhoenix, 100, 100),
                    [MixEnum.Phoenix2] = new(StepChartVisibility.StepsOnly, 100, 90)
                }, rows.Count, 0, Meter: meter))));
    }

    private static SnapshotSegment Section(decimal start, decimal end, decimal? level, params string[] skills)
    {
        return new SnapshotSegment(start, end, 5m, skills, level, null);
    }

    [Fact]
    public async Task EveryBarIsAsHighAsItsShareOfTheStepsAndSaysHowHardItIs()
    {
        Bank(
            Enumerable.Range(0, 40).Select(step => 20m + step * .25m)
                .Concat(Enumerable.Range(0, 20).Select(step => 30m + step * .5m))
                .Concat(Enumerable.Range(0, 10).Select(step => 40m + step * 1m))
                .Append(70m),
            [
                Section(0m, 20m, 15.4m), Section(20m, 30m, 20.8m, "anchor_run", "drill"), Section(30m, 40m, 18.6m, "run"),
                Section(40m, 50m, 15.6m), Section(50m, 70m, null)
            ]);

        var line = await Ask();

        Assert.Equal(40, line!.Bars.Count);
        Assert.Equal(70m, line.End);
        Assert.Equal(new HardestPart(20m, 30m, "Anchor Runs"), line.Hardest);
        Assert.Equal(new SongLineBar(.05, SectionDifficulty.None), line.Bars[3]);
        Assert.Equal(new SongLineBar(1, SectionDifficulty.Hardest), line.Bars[13]);
        Assert.Equal(new SongLineBar(4 / 7d, SectionDifficulty.Hard), line.Bars[18]);
        Assert.Equal(new SongLineBar(2 / 7d, SectionDifficulty.NearlyHard), line.Bars[24]);
        Assert.Equal(SectionDifficulty.None, line.Bars[^1].Difficulty);
    }

    [Theory]
    [InlineData(43.4, 25)]
    [InlineData(170, 90)]
    [InlineData(190, 63)]
    [InlineData(400, 90)]
    public async Task ASongHasABarForEverySecondOrTwoAndNeverMoreThanNinety(decimal end, int bars)
    {
        Bank([1m], [], holds: new SnapshotHold(2, end - 1, end, "l"));

        var line = await Ask();

        Assert.Equal(bars, line!.Bars.Count);
        Assert.Equal(end, line.End);
        Assert.Null(line.Hardest);
    }

    [Fact]
    public async Task AChartHasALineOnlyWhereItHasAStepChart()
    {
        Assert.Null(await Ask());

        Bank([1m, 30m], [Section(0m, 30m, 20m)], onPhoenix: StepChartVisibility.Excluded);

        Assert.NotNull(await Ask());
        Assert.Null((await Ask())!.Hardest!.Skill);
        Assert.Null(await Ask(MixEnum.Phoenix));
        Assert.Null(await Ask(MixEnum.XX));
    }

    [Fact]
    public async Task ALineIsKeptUntilItsStepsAreBankedAgain()
    {
        Bank([1m, 30m], [Section(0m, 30m, 20m)]);
        var first = await Ask();
        Assert.Same(first, await Ask());

        Bank([1m, 60m], [Section(0m, 60m, 20m)], at: Banked.AddDays(1));

        Assert.Equal(60m, (await Ask())!.End);
    }
}
