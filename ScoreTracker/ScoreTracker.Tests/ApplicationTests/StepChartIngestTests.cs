using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using ScoreTracker.Catalog.Application;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Domain;
using ScoreTracker.Catalog.Domain.StepReleases;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Tests.TestData;
using ScoreTracker.Tests.TestHelpers;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class StepChartIngestTests
{
    private static readonly DateTimeOffset Now = new(2026, 8, 30, 12, 0, 0, TimeSpan.Zero);
    private static readonly Guid ChartId = Guid.NewGuid();

    private const string Ssc = """
        #OFFSET:0;
        #BPMS:0=120;
        #NOTEDATA:;
        #STEPSTYPE:pump-single;
        #METER:21;
        #NOTES:
        10000
        01000
        00100
        00010
        ;
        """;

    private static readonly ChartCatalog Catalog = Catalogs.Of(
        new ChartBuilder().WithId(ChartId).WithMix(MixEnum.Phoenix).WithNoteCount(4),
        new ChartBuilder().WithId(ChartId).WithMix(MixEnum.Phoenix2));

    private readonly Mock<IChartStepChartRepository> _steps = new();
    private readonly Mock<IStepFileStore> _store = new();
    private readonly LinesOfALog<StepChartIngestTests> _log = new();

    private async Task Bank(ZipArchive zip, params PiuCenterChartSteps[] steps)
    {
        var stepCharts = new StepChartsOfASnapshot(zip, Catalog, _log);
        foreach (var each in steps) stepCharts.Read(ChartId, each);
        stepCharts.AddPaces();
        await new StepChartIngest(_steps.Object, _store.Object, FakeDateTime.At(Now).Object, NullLogger<StepChartIngest>.Instance).Bank(stepCharts, "82626", CancellationToken.None);
    }

    private static ZipArchive Zip(params (string Name, string Content)[] entries)
    {
        var buffer = new MemoryStream();
        using (var writer = new ZipArchive(buffer, ZipArchiveMode.Create, true))
        {
            foreach (var (name, content) in entries)
            {
                using var stream = writer.CreateEntry(name).Open();
                stream.Write(Encoding.UTF8.GetBytes(content));
            }
        }

        buffer.Position = 0;
        return new ZipArchive(buffer, ZipArchiveMode.Read);
    }

    private static PiuCenterChartSteps Steps(string? sscFile = "C:/x/PIU-Simfiles/16 - PHOENIX\\A - Song\\Song.ssc")
    {
        return new PiuCenterChartSteps(
            new[]
            {
                new StepArrow(0, 0.0m, "l"),
                new StepArrow(1, 0.5m, "r"),
                new StepArrow(2, 1.0m, "l"),
                new StepArrow(3, 1.5m, "r")
            },
            Array.Empty<PiuCenterStepHold>(),
            Array.Empty<PiuCenterTickSpan>(),
            new[] { new PiuCenterSegmentSpan(0m, 2m, 4.0m) },
            new[] { new PiuCenterRangeSpan(0.5m, 1.5m) },
            sscFile, "pump-single", 21);
    }

    private Dictionary<Guid, BankedStepChart> CaptureBanked()
    {
        var captured = new Dictionary<Guid, BankedStepChart>();
        _steps.Setup(s => s.Replace(It.IsAny<IReadOnlyDictionary<Guid, BankedStepChart>>(),
                It.IsAny<CancellationToken>()))
            .Callback<IReadOnlyDictionary<Guid, BankedStepChart>, CancellationToken>((banked, _) =>
            {
                foreach (var (id, row) in banked) captured[id] = row;
            })
            .Returns(Task.CompletedTask);
        return captured;
    }

    [Fact]
    [Trait("Verifies", "CATALOG-011")]
    [Trait("Verifies", "STEPS-002")]
    public async Task BanksAnAlignedPayloadWithBorrowedPhoenix2Counts()
    {
        var captured = CaptureBanked();
        using var zip = Zip(("stepfiles/16 - PHOENIX/A - Song/Song.ssc", Ssc));

        await Bank(zip, Steps());

        var banked = Assert.Contains(ChartId, (IDictionary<Guid, BankedStepChart>)captured);
        Assert.Equal("82626", banked.Vintage);
        var payload = StepChartPayloadCodec.Decode(banked.Payload);
        Assert.NotNull(payload);
        Assert.True(payload!.Aligned);
        Assert.Equal(new decimal?[] { 0m, 1m, 2m, 3m }, payload.Rows.Select(r => r.B));
        Assert.Equal((int)StepChartVisibility.Full, payload.Verdicts["Phoenix"].V);
        Assert.Equal((int)StepChartVisibility.Full, payload.Verdicts["Phoenix2"].V);
        Assert.Equal("16 - PHOENIX/A - Song/Song.ssc", payload.Ssc);
        Assert.Equal(1, Assert.Single(payload.Ranges).E - Assert.Single(payload.Ranges).S);
    }

    [Fact]
    [Trait("Verifies", "STEPS-005")]
    public async Task ASectionsPaceIsKeptWithItAndTheArrowsStayAsTheyWere()
    {
        var captured = CaptureBanked();
        using var zip = Zip();
        var arrows = Enumerable.Range(0, 14).SelectMany(section => Enumerable.Range(0, 8).Select(at => new StepArrow(at % 5, section * 10 + at / (decimal)(section + 2), "l"))).ToArray();

        await Bank(zip, Steps() with { Taps = arrows, Segments = Enumerable.Range(0, 14).Select(section => new PiuCenterSegmentSpan(section * 10, section * 10 + 9, 4.0m)).ToArray() });

        var payload = StepChartPayloadCodec.Decode(captured[ChartId].Payload)!;
        Assert.Equal(("vs", "vf"), (payload.Segments[0].P, payload.Segments[^1].P));
        Assert.Null(payload.Segments[7].P);
        Assert.Equal(arrows.Select(arrow => arrow.Time), payload.Rows.Select(row => row.T));
    }

    [Fact]
    [Trait("Verifies", "STEPS-006")]
    public async Task ArchivesTheStepTreeOnlyWhenAStoreIsConfigured()
    {
        CaptureBanked();
        _store.SetupGet(s => s.IsConfigured).Returns(true);
        using var zip = Zip(("stepfiles/16 - PHOENIX/A - Song/Song.ssc", Ssc));

        await Bank(zip, Steps());

        _store.Verify(s => s.Put("82626", "16 - PHOENIX/A - Song/Song.ssc", It.IsAny<Stream>(),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "STEPS-008")]
    public async Task AMissingStoreSkipsTheArchiveAndBanksAllTheSame()
    {
        var captured = CaptureBanked();
        _store.SetupGet(s => s.IsConfigured).Returns(false);
        using var zip = Zip(("stepfiles/16 - PHOENIX/A - Song/Song.ssc", Ssc));

        await Bank(zip, Steps());

        Assert.Single(captured);
        _store.Verify(s => s.Put(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<Stream>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "STEPS-004")]
    public async Task AMissingSscStillBanksSecondsOnly()
    {
        var captured = CaptureBanked();
        using var zip = Zip(("stepfiles/somewhere/else.ssc", Ssc));

        await Bank(zip, Steps());

        var payload = StepChartPayloadCodec.Decode(captured[ChartId].Payload)!;
        Assert.False(payload.Aligned);
        Assert.All(payload.Rows, r => Assert.Null(r.B));
    }

    public static TheoryData<string, string, string> TooMuch() => new()
    {
        { Ssc.Replace("#NOTEDATA", "#TICKCOUNTS:0=60000;\n#NOTEDATA").Replace("10000", "20000").Replace("00010", "30000"), ", pump-single 21", "it has more than 100,000 hold ticks" },
        { Ssc.Replace("0=120", "0=120,1=0.0000000000000000000000000001"), ", pump-single 21", "a number in it is too large" },
        { $"{Ssc}{new string(' ', 8 << 20)}", "", "it takes 8.0 MB, and 8 is the most" }
    };

    [Theory]
    [MemberData(nameof(TooMuch))]
    [Trait("Verifies", "STEPS-004")]
    public async Task AStepFileThatHoldsTooMuchCountsAsMissingAndTheLogNamesIt(string ssc, string chart, string why)
    {
        var captured = CaptureBanked();
        using var zip = Zip(("stepfiles/16 - PHOENIX/A - Song/Song.ssc", ssc));

        await Bank(zip, Steps());

        var payload = StepChartPayloadCodec.Decode(captured[ChartId].Payload)!;
        Assert.Equal((4, false), (payload.Rows.Count, payload.Aligned));
        Assert.Equal((LogLevel.Warning, $"step charts: 16 - PHOENIX/A - Song/Song.ssc{chart} was left out, so its charts keep their steps without beats, because {why}"), Assert.Single(_log.Lines));
    }

    [Fact]
    [Trait("Verifies", "PIUC-017")]
    [Trait("Verifies", "STEPREL-005")]
    public void AllStepChartsOfOneSnapshotHaveALimitTogether()
    {
        using var zip = Zip();
        var one = new StepChartsOfASnapshot(zip, Catalog, _log);
        one.Read(ChartId, Steps());
        var room = one.Encoded[ChartId].Length * 2;
        var three = new StepChartsOfASnapshot(zip, Catalog, _log) { Room = room };

        three.Read(Guid.NewGuid(), Steps());
        three.Read(Guid.NewGuid(), Steps());

        Assert.Equal("Its step charts take more than 0 MB together.", Assert.Throws<UnfitSnapshotException>(() => three.Read(Guid.NewGuid(), Steps())).Message);
        Assert.Equal(256L << 20, one.Room);
    }

    [Fact]
    [Trait("Verifies", "STEPS-003")]
    public async Task NothingToBankNeverTouchesTheRepository()
    {
        using var zip = Zip();

        await Bank(zip);

        _steps.Verify(s => s.Replace(It.IsAny<IReadOnlyDictionary<Guid, BankedStepChart>>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Theory]
    [InlineData("C:/Users/x/repos/PIU-Simfiles/16 - PHOENIX\\A\\S.ssc", "16 - PHOENIX/A/S.ssc")]
    [InlineData("/mnt/data/PIU-Simfiles/02 - S.E.~EXTRA/B/T.ssc", "02 - S.E.~EXTRA/B/T.ssc")]
    [InlineData("C:/Users/x/repos/PiuScoresStepfiles/simfiles/17 - PHOENIX 2/C/U.ssc", "17 - PHOENIX 2/C/U.ssc")]
    [InlineData("C:/elsewhere/steps/S.ssc", null)]
    [InlineData(null, null)]
    [Trait("Verifies", "STEPS-004")]
    public void TheGeneratorsPathCutsDownToTheCorpusRelativeOne(string? sscFile, string? expected)
    {
        Assert.Equal(expected, StepChartsOfASnapshot.RelativeSscPath(sscFile));
    }
}
