using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using MassTransit;
using MediatR;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using ScoreTracker.Catalog.Application;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Messages;
using ScoreTracker.Catalog.Domain;
using ScoreTracker.Catalog.Domain.StepReleases;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Tests.TestData;
using ScoreTracker.Tests.TestHelpers;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class LoadStepChartReleaseTests
{
    private const string Slam = "Slam_-_Novasonic_S7_ARCADE";
    private const string NotOnPhoenix2 = "Gone_-_Nobody_S4_ARCADE";

    private static readonly DateTimeOffset Now = new(2027, 1, 9, 14, 20, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Published = Now.AddMinutes(-15);
    private static readonly Guid SlamS7 = Guid.NewGuid();

    private readonly Mock<IExternalChartAliasRepository> _aliases = new();
    private readonly Mock<IChartFolderBaselineRepository> _baselines = new();
    private readonly Mock<IChartRepository> _charts = new();
    private readonly Mock<IChartSkillMetricRepository> _metrics = new();
    private readonly Mock<IChartStepChartRepository> _stepCharts = new();
    private readonly Mock<IGitHubClient> _gitHub = new();
    private readonly StepReleasesInMemory _releases = new();
    private readonly StepChartDesk _desk = new();
    private readonly LinesOfALog<PiuCenterSnapshotSaga> _log = new();
    private readonly List<string> _written = [];
    private readonly List<Stream> _files = [];

    public LoadStepChartReleaseTests()
    {
        var slam = new ChartBuilder().WithId(SlamS7).WithMix(MixEnum.Phoenix2).WithSongName("Slam").WithArtist("Novasonic").WithLevel(7).Build();
        _charts.Setup(c => c.GetCharts(MixEnum.Phoenix2, null, null, null, It.IsAny<CancellationToken>())).ReturnsAsync([slam]);
        _charts.Setup(c => c.GetCatalog(It.IsAny<CancellationToken>())).ReturnsAsync(Catalogs.Of(slam));
        _aliases.Setup(a => a.GetAliases(PiuCenterMetrics.Source, It.IsAny<CancellationToken>())).ReturnsAsync([]);
        _aliases.Setup(a => a.SaveAliases(PiuCenterMetrics.Source, It.IsAny<IEnumerable<ExternalChartAlias>>(), It.IsAny<CancellationToken>())).Callback(() => _written.Add("names")).Returns(Task.CompletedTask);
        _metrics.Setup(m => m.ReplaceChartMetrics(PiuCenterMetrics.Source, It.IsAny<IReadOnlyDictionary<Guid, IReadOnlyList<ChartSkillMetric>>>(), It.IsAny<CancellationToken>())).Callback(() => _written.Add("analysis")).Returns(Task.CompletedTask);
        _metrics.Setup(m => m.GetMetricsByChart(PiuCenterMetrics.Source, It.IsAny<CancellationToken>())).ReturnsAsync(new Dictionary<Guid, IReadOnlyList<ChartSkillMetric>>());
        _stepCharts.Setup(s => s.GetVintages(It.IsAny<CancellationToken>())).ReturnsAsync([]);
        _stepCharts.Setup(s => s.Replace(It.IsAny<IReadOnlyDictionary<Guid, BankedStepChart>>(), It.IsAny<CancellationToken>())).Returns(() =>
        {
            _written.Add("step charts");
            return WhenBanked();
        });
    }

    private Func<Task> WhenBanked { get; set; } = () => Task.CompletedTask;

    private PiuCenterSnapshotSaga Saga()
    {
        var clock = FakeDateTime.At(Now).Object;
        return new PiuCenterSnapshotSaga(_aliases.Object, _metrics.Object, _charts.Object, clock, _baselines.Object, new StepChartIngest(_stepCharts.Object, Mock.Of<IStepFileStore>(), clock, NullLogger<StepChartIngest>.Instance), _desk, _gitHub.Object, _releases,
            new StepChartReleases(_releases, _stepCharts.Object, clock), Mock.Of<IMediator>(), _log);
    }

    private static ConsumeContext<T> Message<T>(T message) where T : class
    {
        var context = new Mock<ConsumeContext<T>>();
        context.SetupGet(c => c.Message).Returns(message);
        return context.Object;
    }

    private Task LoadAsync(SnapshotBuilder snapshot, int number = 10927, DateTimeOffset? publishedAt = null) => LoadAsync(snapshot.Build(), number, publishedAt);

    private Task LoadAsync(byte[] zip, int number = 10927, DateTimeOffset? publishedAt = null) => LoadAsync(SnapshotBuilder.ReleaseOf(number, publishedAt ?? Published, zip), zip);

    private Task LoadAsync(StepChartRelease release, byte[] zip)
    {
        _gitHub.Setup(g => g.Download(release, It.IsAny<CancellationToken>())).ReturnsAsync(() =>
        {
            _files.Add(new MemoryStream(zip));
            return _files[^1];
        });
        return Saga().Consume(Message(new LoadStepChartReleaseCommand(release)));
    }

    private async Task<string> RefusedAsync(Func<Task> load)
    {
        var refused = await Assert.ThrowsAsync<InvalidOperationException>(load);
        Assert.Empty(_written);
        Assert.Equal((Published, true), (_releases.Met[^1].PublishedAt, _releases.Met[^1].WhyNot != null));
        Assert.EndsWith("Nothing changed, and it isn’t tried again.", refused.Message.Split('\n')[0]);
        await LoadAsync(new SnapshotBuilder("010927").WithChart(Slam));
        Assert.Empty(_written);
        return _releases.Met[^1].WhyNot!;
    }

    [Fact]
    [Trait("Verifies", "STEPREL-004")]
    [Trait("Verifies", "PIUC-018")]
    public async Task AReleaseIsLoadedAsAnUploadIsAndOnlyOnce()
    {
        await LoadAsync(new SnapshotBuilder("010927").WithChart(Slam));
        await LoadAsync(new SnapshotBuilder("010927").WithChart(Slam));

        Assert.Equal(["names", "analysis", "step charts"], _written);
        Assert.Equal(new MetRelease(Published, 10927, Now, null), Assert.Single(_releases.Met));
        _stepCharts.Verify(s => s.Replace(It.Is<IReadOnlyDictionary<Guid, BankedStepChart>>(banked => banked[SlamS7].Vintage == "10927"), It.IsAny<CancellationToken>()), Times.Once);
        Assert.False(Assert.Single(_files).CanRead);
    }

    [Fact]
    [Trait("Verifies", "STEPREL-005")]
    public async Task AReleaseThatLostChartsIsNotLoadedAndSaysWhich()
    {
        await LoadAsync(new SnapshotBuilder().WithChart(Slam).WithChart(NotOnPhoenix2), 122526, Published.AddDays(-9));
        _written.Clear();

        Assert.Equal("1 chart of the release before is missing. Gone_-_Nobody_S4_ARCADE", await RefusedAsync(() => LoadAsync(new SnapshotBuilder("010927").WithChart(Slam))));
    }

    [Fact]
    [Trait("Verifies", "STEPREL-005")]
    public async Task AChartThatIsListedWithoutItsPageIsLostToo()
    {
        await LoadAsync(new SnapshotBuilder().WithChart(Slam), 122526, Published.AddDays(-9));
        _written.Clear();

        Assert.Equal("1 chart of the release before is missing. Slam_-_Novasonic_S7_ARCADE", await RefusedAsync(() => LoadAsync(new SnapshotBuilder("010927").WithChart(Slam).Without($"{Slam}.json"))));
    }

    [Fact]
    [Trait("Verifies", "STEPREL-005")]
    public async Task BeforeAnyReleaseWasLoadedTheStepChartsSayWhatHasToBeThere()
    {
        _stepCharts.Setup(s => s.GetVintages(It.IsAny<CancellationToken>())).ReturnsAsync(["10927", "90126"]);
        _stepCharts.Setup(s => s.GetKeysOf("90126", PiuCenterMetrics.Source, It.IsAny<CancellationToken>())).ReturnsAsync([(SlamS7, "An_Old_Name_S7_ARCADE"), (SlamS7, Slam.ToUpperInvariant()), (Guid.NewGuid(), "Lost_S4_ARCADE")]);

        _releases.Met.Add(new MetRelease(Published, 10927, null, null));

        Assert.Equal("1 chart of the release before is missing. Lost_S4_ARCADE", await RefusedAsync(() => LoadAsync(new SnapshotBuilder("010927").WithChart(Slam))));
    }

    public static TheoryData<string, string> Unfit() => new()
    {
        { "another number", "It’s called 010927, and its version.txt says 122526." }, { "no number", "version.txt can’t be read: " }, { "no version.txt", "It has no version.txt." }, { "no table", "It has no page-content/chart-table.json." },
        { "no practice lists", "It has no page-content/stepchart-skills.json." }, { "a broken page", $"{Slam}.json can’t be read: " }, { "cut off", "The zip can’t be read: " }, { "no zip", "The zip can’t be read: " }, { "a name that leads out", "It holds a file with a name that leads out of it: stepfiles/../../other/x.ssc." },
        { "a swollen file", "page-content/tierlists.json in it would take 70 MB." }, { "a long badge", $"{Slam} has a number that’s too long to keep: " }, { "a long number", $"{Slam} has a number that’s too long to keep: nps, 100000." }, { "a long release number", $"{Slam} has a number that’s too long to keep: data_version, 1000000." }, { "a long name", "The name " },
        { "twice the same", "page-content/chart-table.json lists Slam_-_Novasonic_S7_ARCADE twice." }
    };

    [Theory]
    [MemberData(nameof(Unfit))]
    [Trait("Verifies", "STEPREL-005")]
    [Trait("Verifies", "PIUC-014")]
    [Trait("Verifies", "PIUC-017")]
    public async Task AReleaseIsLookedAtWholeBeforeAnythingOfItIsKept(string what, string says)
    {
        var whole = new SnapshotBuilder("010927").WithChart(Slam).WithChart(NotOnPhoenix2);
        var zip = what switch
        {
            "another number" => new SnapshotBuilder().WithChart(Slam).Build(), "no number" => new SnapshotBuilder("none").Build(), "no version.txt" => whole.Without("version.txt").Build(), "no table" => whole.Without("page-content/chart-table.json").Build(), "no practice lists" => whole.Without("page-content/stepchart-skills.json").Build(),
            "a broken page" => whole.With($"{Slam}.json", "[[[0, 0.5").Build(), "cut off" => whole.Build()[..^40], "no zip" => "<html></html>"u8.ToArray(), "a name that leads out" => whole.With("stepfiles/../../other/x.ssc", "#").Build(), "a swollen file" => whole.With("page-content/tierlists.json", new string('0', 70 << 20)).Build(),
            "a long badge" => whole.With($"{Slam}.json", SnapshotBuilder.PageOf(new string('b', 80))).Build(),
            "a long release number" => new SnapshotBuilder("1000000").WithChart(Slam).Build(),
            "a long number" => whole.With($"{Slam}.json", SnapshotBuilder.PageOf().Replace("4.4", "100000")).Build(), "a long name" => whole.WithChart($"{new string('a', 200)}_S7_ARCADE").Build(), _ => whole.WithChart(Slam).Build()
        };

        Assert.StartsWith(says, await RefusedAsync(() => LoadAsync(zip, what == "a long release number" ? 1_000_000 : 10927)));
    }

    public static TheoryData<string, string> TooMuch() => new()
    {
        { SnapshotBuilder.PageOf(more: """, "Hold ticks": [[1, 2, 100000], [2, 3, 1]]"""), "it has more than 100,000 hold ticks" }, { SnapshotBuilder.PageOf(more: """, "Hold ticks": [[1, 2, 3000000000]]"""), "a number in it is too large" },
        { SnapshotBuilder.PageOf().Replace("[[0, 0.5, \"l\"]", $"[{string.Concat(Enumerable.Repeat("[0, 0.5, \"l\"], ", 100_000))}[0, 0.5, \"l\"]"), "it has more than 100,000 steps" },
        { SnapshotBuilder.PageOf().Replace("[[0.5, 1.0]]", $"[{string.Join(", ", Enumerable.Repeat("[0.5, 1.0]", 1_001))}]"), "it has more than 1,000 sections" }, { SnapshotBuilder.PageOf() + new string(' ', 9 << 20), "it takes 9.0 MB, and 8 is the most" }
    };

    [Theory]
    [MemberData(nameof(TooMuch))]
    [Trait("Verifies", "STEPS-003")]
    [Trait("Verifies", "STEPREL-005")]
    public async Task APageThatHoldsTooMuchCountsAsMissingTheLogNamesItAndTheOthersLoad(string page, string why)
    {
        await LoadAsync(new SnapshotBuilder("010927").WithChart(Slam).WithChart(NotOnPhoenix2, page: page).With("stepfiles/x.ssc", new string('0', 70 << 20)));

        Assert.Equal([Slam], await _releases.GetChartsOfTheLastLoaded(CancellationToken.None));
        Assert.Contains((LogLevel.Warning, $"step charts: {NotOnPhoenix2}.json was left out, as if it weren't there, because {why}"), _log.Lines);
    }

    [Fact]
    [Trait("Verifies", "STEPREL-005")]
    public void AFileGivesNoMoreThanItSaysItHolds()
    {
        var zip = new SnapshotBuilder().WithChart(Slam).With("page-content/tierlists.json", $"{{}}{new string(' ', 20 << 20)}").Build();
        var directory = Enumerable.Range(0, zip.Length - 46).Single(at => zip.AsSpan(at, 4).SequenceEqual("PK\u0001\u0002"u8) && zip.AsSpan(at + 46).StartsWith("page-content/tierlists.json"u8));
        BitConverter.GetBytes(2).CopyTo(zip, directory + 24);

        using var file = new SnapshotFile(new MemoryStream(zip), _log);

        Assert.Equal("{}", SnapshotFile.TextOf(file.Archive.GetEntry("page-content/tierlists.json")!));
    }

    [Fact]
    [Trait("Verifies", "STEPREL-005")]
    public async Task AReleaseWhoseFileIsntAttachedYetIsTriedAgain()
    {
        var zip = new SnapshotBuilder("010927").WithChart(Slam).Build();

        var crash = await Assert.ThrowsAsync<InvalidOperationException>(() => LoadAsync(new StepChartRelease(10927, Published, null, 0), []));
        Assert.Equal("Release 010927 has no file called piucenter-snapshot-010927.zip yet. It’s looked for again with the next hour’s run.", crash.Message);
        Assert.Equal((0, null), (_files.Count, Assert.Single(_releases.Met).WhyNot));

        await LoadAsync(zip);
        Assert.NotNull(Assert.Single(_releases.Met).LoadedAt);
    }

    [Fact]
    [Trait("Verifies", "STEPREL-005")]
    public async Task AReleaseWithAHugeFileIsntEvenFetched()
    {
        Assert.Equal("Its file is 500 MB, and a release has about 35.", await RefusedAsync(() => LoadAsync(new StepChartRelease(10927, Published, new Uri("https://github.com/x"), 500L << 20), [])));
        Assert.Empty(_files);
    }

    [Fact]
    [Trait("Verifies", "STEPREL-005")]
    public async Task AFileThatDidntArriveIsTriedAgain()
    {
        var (zip, fails) = (new SnapshotBuilder("010927").WithChart(Slam).Build(), true);
        var release = SnapshotBuilder.ReleaseOf(10927, Published, zip);
        _gitHub.Setup(g => g.Download(release, It.IsAny<CancellationToken>())).ReturnsAsync(() => fails ? throw new HttpRequestException("The release’s file didn’t arrive whole.") : new MemoryStream(zip));

        await Assert.ThrowsAsync<HttpRequestException>(() => Saga().Consume(Message(new LoadStepChartReleaseCommand(release))));
        Assert.Empty(_written);
        fails = false;
        await Saga().Consume(Message(new LoadStepChartReleaseCommand(release)));

        Assert.NotNull(Assert.Single(_releases.Met).LoadedAt);
    }

    [Fact]
    [Trait("Verifies", "STEPREL-004")]
    public async Task ALoadThatBrokeOffInTheMiddleIsDoneAgainWhole()
    {
        WhenBanked = () => throw new InvalidOperationException("The database went away.");
        await Assert.ThrowsAsync<InvalidOperationException>(() => LoadAsync(new SnapshotBuilder("010927").WithChart(Slam)));
        Assert.True(Assert.Single(_releases.Met).IsUnfinished);
        _stepCharts.Setup(s => s.GetVintages(It.IsAny<CancellationToken>())).ReturnsAsync(["10927", "122526"]);
        _stepCharts.Setup(s => s.GetKeysOf("122526", PiuCenterMetrics.Source, It.IsAny<CancellationToken>())).ReturnsAsync([(SlamS7, Slam)]);
        WhenBanked = () => Task.CompletedTask;
        _written.Clear();

        await LoadAsync(new SnapshotBuilder("010927").WithChart(Slam));

        Assert.Equal(["names", "analysis", "step charts"], _written);
        Assert.NotNull(Assert.Single(_releases.Met).LoadedAt);
    }

    [Fact]
    [Trait("Verifies", "STEPREL-004")]
    public async Task AnUploadAndAReleaseWaitForEachOtherAndTheUploadCountsAsNewer()
    {
        var banking = new TaskCompletionSource();
        WhenBanked = () => banking.Task;
        var zip = new SnapshotBuilder("010927").WithChart(Slam).Build();
        var upload = Saga().Consume(Message(new ImportPiuCenterSnapshotCommand(zip)));
        var release = LoadAsync(zip);

        Assert.Equal(["names", "analysis", "step charts"], _written);
        Assert.False(release.IsCompleted);
        banking.SetResult();
        await Task.WhenAll(upload, release);

        Assert.Equal(["names", "analysis", "step charts"], _written);
        Assert.Equal(new MetRelease(Now, 10927, Now, null), Assert.Single(_releases.Met));
        Assert.Empty(_files);
    }

    [Fact]
    [Trait("Verifies", "STEPREL-001")]
    public async Task ARefusedReleaseIsNoLongerTheNewestOnceTheSameOneIsUploadedByHand()
    {
        await LoadAsync(new SnapshotBuilder().WithChart(Slam).WithChart(NotOnPhoenix2), 122526, Published.AddDays(-9));
        var itLostOne = new SnapshotBuilder("010927").WithChart(Slam).Build();
        await Assert.ThrowsAsync<InvalidOperationException>(() => LoadAsync(itLostOne));
        Assert.Equal(new RefusedRelease(10927, "1 chart of the release before is missing. Gone_-_Nobody_S4_ARCADE"), new ReleasesMet(_releases.Met).Refused);

        await Saga().Consume(Message(new ImportPiuCenterSnapshotCommand(itLostOne)));

        Assert.Null(new ReleasesMet(_releases.Met).Refused);
    }

    [Theory]
    [Trait("Verifies", "STEPREL-003")]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ThePressThatWaitsForItHearsHowItEnded(bool works)
    {
        _desk.Found(new StepFilesRecord("1.05.0", 7, 60, []));
        Assert.True(_desk.TryWork(Now));
        _desk.Write(work => work with { Step = StepChartStep.Loading });
        if (works) await LoadAsync(new SnapshotBuilder("010927").WithChart(Slam));
        else await Assert.ThrowsAsync<InvalidOperationException>(() => LoadAsync(new SnapshotBuilder().WithChart(Slam)));

        Assert.Equal((works, works ? null : "Release 010927 wasn’t loaded. It’s called 010927, and its version.txt says 122526. Nothing changed, and it isn’t tried again."), (_desk.Now.Work!.IsLoaded, _desk.Now.Work.StoppedBy));
        Assert.Equal(works, _desk.Now.Found == null);
    }
}
