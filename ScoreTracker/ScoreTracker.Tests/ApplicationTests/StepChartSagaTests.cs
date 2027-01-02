using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using MassTransit;
using MediatR;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using ScoreTracker.Catalog.Application;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Events;
using ScoreTracker.Catalog.Contracts.Messages;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Catalog.Domain;
using ScoreTracker.Catalog.Domain.StepReleases;
using ScoreTracker.Catalog.Wiring;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Tests.TestData;
using ScoreTracker.Tests.TestHelpers;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class StepChartSagaTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 25, 14, 0, 0, TimeSpan.Zero);
    private static readonly Uri ItsPage = new("https://github.com/example/actions/runs/77");
    private static readonly string[] Names = ["Take the new step files", "Get the pipeline ready", "Work out feet, skills and lookalikes", "Compare with the release before", "Publish the release"];

    private readonly Mock<IGitHubClient> _gitHub = new();
    private readonly Mock<IChartRepository> _charts = new();
    private readonly Mock<IChartStepChartRepository> _stepCharts = new();
    private readonly Mock<IMediator> _mediator = new();
    private readonly Mock<IDateTimeOffsetAccessor> _clock = new();
    private readonly StepReleasesInMemory _releases = new();
    private readonly StepChartDesk _desk = new();
    private readonly List<string> _said = [];
    private readonly List<LoadStepChartReleaseCommand> _toLoad = [];
    private readonly List<string> _repository = ["simfiles/17 - PHOENIX 2/19001 - Enjoy the Show/19001 - Enjoy the Show.ssc", "README.md"];
    private readonly Queue<Func<GitHubRun>> _runs = new();
    private DateTimeOffset _now = Now;

    public StepChartSagaTests()
    {
        _clock.SetupGet(c => c.Now).Returns(() => _now);
        _charts.Setup(c => c.GetCatalog(It.IsAny<CancellationToken>())).ReturnsAsync(Catalogs.Of([.. Song("Enjoy the Show", "1.00.0", 5), .. Song("::POINT_NEMO::", "1.03.0", 7), .. Song("I DON'T CARE", "1.03.0", 11), CoOp("I DON'T CARE", "1.03.0"), .. Song("Skyfall", "v1.04.0", 9)]));
        _stepCharts.Setup(s => s.GetVintages(It.IsAny<CancellationToken>())).ReturnsAsync([]);
        _stepCharts.Setup(s => s.GetChartsWithOne(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>())).ReturnsAsync(new HashSet<Guid>());
        _gitHub.SetupGet(g => g.HasToken).Returns(true);
        _gitHub.Setup(g => g.GetCollection(It.IsAny<CancellationToken>())).ReturnsAsync(new PublicCollection(new DateOnly(2026, 12, 15),
        [
            "17 - PHOENIX 2/19001 - Enjoy the Show/19001 - Enjoy the Show.ssc", "17 - PHOENIX 2/19055 - POINT_NEMO/POINT_NEMO.ssc", "17 - PHOENIX 2/19103 - I DONT CARE/I DONT CARE.ssc", "17 - PHOENIX 2/19103 - I DONT CARE/song.ogg", "17 - PHOENIX 2/info.ssc",
            "01 - 1ST~3RD/(1) 399 - Never Taken In/399 - Never Taken In.ssc"
        ]));
        _gitHub.Setup(g => g.GetRepositoryFiles(It.IsAny<CancellationToken>())).ReturnsAsync(() => _repository.ToHashSet());
        _gitHub.Setup(g => g.StartRun(It.IsAny<CancellationToken>())).ReturnsAsync(new GitHubRun(77, ItsPage));
        _gitHub.Setup(g => g.GetRun(77, It.IsAny<CancellationToken>())).ReturnsAsync(() =>
        {
            _now = _now.AddMinutes(1);
            return _runs.Count > 1 ? _runs.Dequeue()() : _runs.Peek()();
        });
        _gitHub.Setup(g => g.GetReleases(It.IsAny<CancellationToken>())).ReturnsAsync(() => Published);
        _gitHub.Setup(g => g.GetNumbers(It.IsAny<StepChartRelease>(), It.IsAny<CancellationToken>())).ReturnsAsync(new ReleaseInNumbers(2, 18, 4751, 60, 4691));
        _mediator.Setup(m => m.Publish(It.IsAny<StepChartsChangedEvent>(), It.IsAny<CancellationToken>())).Callback(() => _said.Add(Short())).Returns(Task.CompletedTask);
    }

    private IReadOnlyList<StepChartRelease> Published { get; set; } = [];

    private StepChartReleases Releases => new(_releases, _stepCharts.Object, _clock.Object);

    private StepChartSaga Saga => new(_desk, _gitHub.Object, Releases, _charts.Object, _clock.Object, _mediator.Object, Options.Create(new StepFilesConfiguration { BetweenQuestions = TimeSpan.Zero }), NullLogger<StepChartSaga>.Instance);

    private static Chart[] Song(string name, string version, int charts) =>
        Enumerable.Range(1, charts).Select(level => new ChartBuilder().WithMix(MixEnum.Phoenix2).WithSongName(name).WithLevel(level).WithType(level % 2 == 0 ? ChartType.Double : ChartType.Single).WithAddedIn(version).Build()).ToArray();

    private static Chart CoOp(string name, string version) => new ChartBuilder().WithMix(MixEnum.Phoenix2).WithSongName(name).WithLevel(2).WithType(ChartType.CoOp).WithAddedIn(version).Build();

    private string Short() => _desk.Now switch
    {
        { Look: { } look } => look.StoppedBy != null ? "look failed" : look.IsOver ? "nothing" : "looks", { Work: { } work } => work.StoppedBy != null ? $"{work.Step} failed" : $"{work.Step}", { Found: not null } => "found", _ => "-"
    };

    private ConsumeContext<T> Message<T>(T message) where T : class
    {
        var context = new Mock<ConsumeContext<T>>();
        context.SetupGet(c => c.Message).Returns(message);
        context.Setup(c => c.Publish(It.IsAny<LoadStepChartReleaseCommand>(), It.IsAny<CancellationToken>())).Callback((LoadStepChartReleaseCommand load, CancellationToken _) => _toLoad.Add(load)).Returns(Task.CompletedTask);
        return context.Object;
    }

    private Task LookAsync() => Saga.Consume(Message(new LookForStepFilesCommand()));

    private Task WorkOutAsync() => Saga.Consume(Message(new WorkOutStepChartsCommand()));

    private Task FindAsync() => Saga.Consume(Message(new FindStepChartReleaseCommand()));

    private Task<StepChartsRecord> Shown() => new GetStepChartsHandler(_desk, _gitHub.Object, _charts.Object, _stepCharts.Object, _releases).Handle(new GetStepChartsQuery(), CancellationToken.None);

    private void GivenTheRunIs(params Func<GitHubRun>[] runs)
    {
        _runs.Clear();
        foreach (var run in runs) _runs.Enqueue(run);
    }

    private static Func<GitHubRun> Done(int steps, string? conclusion = null) => () => new GitHubRun(77, ItsPage)
    {
        CreatedAt = Now, IsOver = conclusion != null, Conclusion = conclusion,
        Steps = Names.Select((name, at) => new GitHubStep(name, at < steps ? "success" : at == steps && conclusion is "failure" ? "failure" : conclusion != null ? "skipped" : null)).ToArray()
    };

    private static StepChartRelease Release(int number, DateTimeOffset publishedAt) => new(number, publishedAt, new Uri($"https://github.com/{number}.zip"), 35_000_000);

    [Fact]
    [Trait("Verifies", "STEPREL-002")]
    public async Task TheSongsTheRepositoryLacksAreFoundWithTheirUpdateAndTheirCharts()
    {
        await LookAsync();

        var found = (await Shown()).Found!;
        Assert.Equal(("1.03.0", 2, 18), (found.Version, found.Songs, found.Charts));
        Assert.Empty(found.NotInTheCatalog);
        Assert.Equal(["looks", "found"], _said);
    }

    [Fact]
    [Trait("Verifies", "STEPREL-002")]
    public async Task AFileTheRepositoryHasNeverCounts()
    {
        _repository.AddRange(["simfiles/17 - PHOENIX 2/19055 - POINT_NEMO/POINT_NEMO.ssc", "simfiles/17 - PHOENIX 2/19103 - I DONT CARE/I DONT CARE.ssc"]);

        await LookAsync();

        Assert.Equal((null, new NoNewStepFiles("1.03.0", new DateOnly(2026, 12, 15))), ((await Shown()).Found, (await Shown()).Look!.Nothing));
        Assert.Equal(["looks", "nothing"], _said);
    }

    [Fact]
    [Trait("Verifies", "STEPREL-002")]
    public async Task ASongTheCatalogDoesntHaveIsNamed()
    {
        _charts.Setup(c => c.GetCatalog(It.IsAny<CancellationToken>())).ReturnsAsync(Catalogs.Of(Song("::POINT_NEMO::", "1.03.0", 7)));

        await LookAsync();

        Assert.Equal(["I DONT CARE"], (await Shown()).Found!.NotInTheCatalog);
    }

    [Fact]
    [Trait("Verifies", "STEPREL-002")]
    public async Task ALookThatFailsSaysWhyAndCanBeRepeated()
    {
        _gitHub.SetupSequence(g => g.GetCollection(It.IsAny<CancellationToken>())).ThrowsAsync(new GitHubIsBusyException(null)).ReturnsAsync(new PublicCollection(new DateOnly(2026, 12, 15), []));

        await Assert.ThrowsAsync<GitHubIsBusyException>(LookAsync);
        Assert.StartsWith("GitHub answers only so many questions an hour", (await Shown()).Look!.StoppedBy);
        await LookAsync();

        Assert.Equal(["looks", "look failed", "looks", "nothing"], _said);
    }

    [Fact]
    [Trait("Verifies", "STEPREL-003")]
    public async Task ThePressTicksOffWhatGitHubHasDoneAndHandsOverTheReleaseOfItsOwnRun()
    {
        await LookAsync();
        _said.Clear();
        GivenTheRunIs(Done(0), Done(1), () => throw new HttpRequestException("GitHub answered 502.", null, HttpStatusCode.BadGateway), Done(2), Done(3), () => throw new GitHubIsBusyException(null), Done(4), Done(5, "success"));
        var mine = Release(122526, Now.AddMinutes(77));
        Published = [Release(112526, Now.AddDays(-30)), mine];

        await WorkOutAsync();

        Assert.Equal(["Files", "Files", "Analysis", "Comparison", "Loading", "Loading"], _said);
        Assert.Equal(mine, Assert.Single(_toLoad).Release);
        var work = (await Shown()).Work!;
        Assert.Equal((ItsPage, new ReleaseInNumbers(2, 18, 4751, 60, 4691), false), (work.OnGitHub, work.Release, work.IsOver));
    }

    [Theory]
    [Trait("Verifies", "STEPREL-003")]
    [InlineData(2, "failure", StepChartStep.Analysis, "“Work out feet, skills and lookalikes” failed on GitHub.")]
    [InlineData(1, "failure", StepChartStep.Analysis, "“Get the pipeline ready” failed on GitHub.")]
    [InlineData(0, "timed_out", StepChartStep.Files, "GitHub stopped it: timed out.")]
    public async Task WorkThatFailsSaysWhereAndLeadsThere(int done, string conclusion, StepChartStep step, string says)
    {
        await LookAsync();
        GivenTheRunIs(Done(done, conclusion));

        var failed = await Assert.ThrowsAsync<InvalidOperationException>(WorkOutAsync);

        Assert.Equal($"{says}\n{ItsPage}", failed.Message);
        var (found, _, work) = _desk.Now;
        Assert.Equal((step, says, ItsPage, true), (work!.Step, work.StoppedBy, work.OnGitHub, found != null));
        Assert.Empty(_toLoad);
    }

    [Fact]
    [Trait("Verifies", "STEPREL-003")]
    public async Task AfterThreeHoursThePressGivesUp()
    {
        await LookAsync();
        GivenTheRunIs(Done(2));

        var failed = await Assert.ThrowsAsync<InvalidOperationException>(WorkOutAsync);

        Assert.Equal($"GitHub hasn’t finished after 3 hours.\n{ItsPage}", failed.Message);
        Assert.Equal(Now.AddHours(3), _now);
    }

    [Fact]
    [Trait("Verifies", "STEPREL-003")]
    public async Task WorkThatIsGoingOnAlreadyIsNotStartedAgain()
    {
        await LookAsync();
        _gitHub.Setup(g => g.GetOpenRun(It.IsAny<CancellationToken>())).ReturnsAsync(new GitHubRun(76, ItsPage));

        await Assert.ThrowsAsync<InvalidOperationException>(WorkOutAsync);

        Assert.Equal(("GitHub is working step charts out already. What it makes loads by itself, at 20 past the hour.", ItsPage), (_desk.Now.Work!.StoppedBy, _desk.Now.Work.OnGitHub));
        _gitHub.Verify(g => g.StartRun(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "STEPREL-003")]
    public async Task WithoutATokenNothingIsStarted()
    {
        await LookAsync();
        _gitHub.SetupGet(g => g.HasToken).Returns(false);

        Assert.Equal("The site has no token for GitHub (StepFiles:GitHubToken).", (await Assert.ThrowsAsync<InvalidOperationException>(WorkOutAsync)).Message);
        Assert.False((await Shown()).HasToken);
        _gitHub.Verify(g => g.StartRun(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "STEPREL-003")]
    public async Task APressAfterARestartLooksFirstAndStartsNothingWhenNothingIsNew()
    {
        _repository.AddRange(["simfiles/17 - PHOENIX 2/19055 - POINT_NEMO/POINT_NEMO.ssc", "simfiles/17 - PHOENIX 2/19103 - I DONT CARE/I DONT CARE.ssc"]);

        await WorkOutAsync();

        Assert.Equal(["looks", "nothing"], _said);
        _gitHub.Verify(g => g.StartRun(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "STEPREL-003")]
    public async Task ASecondPressWhileOneIsOpenDoesNothingAndTheJobStandsBack()
    {
        await LookAsync();
        var gate = new TaskCompletionSource<GitHubRun>();
        _gitHub.Setup(g => g.StartRun(It.IsAny<CancellationToken>())).Returns(gate.Task);
        GivenTheRunIs(Done(5, "success"));
        Published = [Release(122526, Now.AddMinutes(77))];
        var first = WorkOutAsync();

        await WorkOutAsync();
        await LookAsync();
        await FindAsync();

        Assert.Empty(_toLoad);
        gate.SetResult(new GitHubRun(77, ItsPage));
        await first;
        Assert.Single(_toLoad);
        _gitHub.Verify(g => g.StartRun(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "STEPREL-004")]
    public async Task TheJobHandsOverTheNewestReleaseByItsDayAndNotByItsNumber()
    {
        _releases.Met.Add(new MetRelease(Now.AddDays(-9), 122526, Now.AddDays(-8), null));
        Published = [Release(122526, Now.AddDays(-9)), Release(10927, Now), Release(112526, Now.AddDays(-40))];

        await FindAsync();

        Assert.Equal(Published[1], Assert.Single(_toLoad).Release);
        _releases.Met.Add(new MetRelease(Now, 10927, Now, null));
        await FindAsync();
        Assert.Single(_toLoad);
    }

    [Fact]
    [Trait("Verifies", "STEPREL-004")]
    public async Task AReleaseWhoseNumberTheStepChartsCarryCountsAsLoaded()
    {
        _stepCharts.Setup(s => s.GetVintages(It.IsAny<CancellationToken>())).ReturnsAsync(["10927", "122526"]);
        Published = [Release(10927, Now.AddDays(-1))];

        await FindAsync();

        Assert.Empty(_toLoad);
        Assert.Equal(new MetRelease(Now.AddDays(-1), 10927, Now, null), Assert.Single(_releases.Met));
    }

    [Theory]
    [Trait("Verifies", "STEPREL-004")]
    [InlineData(true, true)]
    [InlineData(false, false)]
    public async Task AReleaseThatIsOnlyHalfInDoesNot(bool isUnfinished, bool isLoaded)
    {
        _stepCharts.Setup(s => s.GetVintages(It.IsAny<CancellationToken>())).ReturnsAsync(["10927", "122526"]);
        _releases.Met.Add(new MetRelease(Now.AddDays(-1), 10927, null, null));
        if (!isUnfinished) _releases.Met.Add(new MetRelease(Now.AddHours(-1), 10927, Now.AddHours(-1), null));
        Published = [Release(10927, isUnfinished ? Now.AddDays(-1) : Now)];

        await FindAsync();

        Assert.Equal(isLoaded, _toLoad.Count == 1);
    }

    [Fact]
    [Trait("Verifies", "STEPREL-005")]
    public async Task AReleaseThatWasRefusedIsLeftAloneAndTheOneBeforeItIsNot()
    {
        _releases.Met.Add(new MetRelease(Now, 10927, null, "It has no version.txt."));
        Published = [Release(122526, Now.AddDays(-9)), Release(10927, Now)];

        await FindAsync();

        Assert.Equal(122526, Assert.Single(_toLoad).Release.Number);
    }

    [Fact]
    [Trait("Verifies", "STEPREL-004")]
    public async Task AnHourWithoutAnyQuestionLeftIsNoCrash()
    {
        _gitHub.Setup(g => g.GetReleases(It.IsAny<CancellationToken>())).ThrowsAsync(new GitHubIsBusyException(null));

        await FindAsync();

        Assert.Empty(_toLoad);
        Assert.Empty(_releases.Met);
    }

    [Theory]
    [Trait("Verifies", "STEPREL-001")]
    [InlineData(0, 0, 0, 9)]
    [InlineData(9, 1, 9, 0)]
    [InlineData(4, 1, 4, 5)]
    public async Task TheNewestUpdateSaysHowManyOfItsChartsHaveAStepChart(int there, int songs, int charts, int without)
    {
        _stepCharts.Setup(s => s.GetChartsWithOne(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>())).ReturnsAsync((IReadOnlyCollection<Guid> among, CancellationToken _) => among.Take(there).ToHashSet());

        Assert.Equal(new StepChartsInBrief("1.04.0", songs, charts, without), (await Shown()).Update);
    }

    [Theory]
    [Trait("Verifies", "STEPREL-001")]
    [InlineData(-1, true, null, 10927)]
    [InlineData(1, false, null, 10927)]
    [InlineData(1, true, null, null)]
    [InlineData(1, false, "It has no version.txt.", 11027)]
    public async Task ARefusedReleaseIsShownUntilANewerOneIsLoadedOrRefused(int theOtherIsDaysNewer, bool isLoaded, string? whyNot, int? shown)
    {
        _releases.Met.Add(new MetRelease(Now, 10927, null, "It’s called 010927, and its version.txt says 122526."));
        _releases.Met.Add(new MetRelease(Now.AddDays(theOtherIsDaysNewer), 11027, isLoaded ? Now.AddDays(2) : null, whyNot));

        var refused = (await Shown()).Refused;

        Assert.Equal(shown == null ? null : new RefusedRelease(shown.Value, whyNot ?? "It’s called 010927, and its version.txt says 122526."), refused);
    }

    [Fact]
    [Trait("Verifies", "STEPREL-001")]
    public async Task OnceAPressIsThroughItsOwnUpdateIsShown()
    {
        await LookAsync();
        GivenTheRunIs(Done(5, "success"));
        Published = [Release(122526, Now.AddMinutes(77))];
        await WorkOutAsync();
        _desk.IsLoaded();

        var shown = await Shown();

        Assert.Equal((new StepChartsInBrief("1.03.0", 0, 0, 19), null, true), (shown.Update, shown.Found, shown.Work!.IsLoaded));
    }
}
