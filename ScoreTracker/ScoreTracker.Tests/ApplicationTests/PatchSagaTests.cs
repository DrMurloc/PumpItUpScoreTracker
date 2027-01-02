using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using MassTransit;
using MediatR;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using ScoreTracker.Catalog.Application;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Commands;
using ScoreTracker.Catalog.Contracts.Events;
using ScoreTracker.Catalog.Contracts.Messages;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Catalog.Domain.Patches;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Tests.TestData;
using ScoreTracker.Tests.TestHelpers;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class PatchSagaTests
{
    private static readonly DateTimeOffset Now = new(2027, 1, 28, 9, 0, 0, TimeSpan.Zero);

    private readonly PatchDesk _desk = new();
    private readonly Mock<IOfficialUpdateReader> _piuGame = new();
    private readonly Mock<IOfficialChannelClient> _youTube = new();
    private readonly Mock<ICatalogSongRepository> _songs = new();
    private readonly Mock<IChartRepository> _charts = new();
    private readonly Mock<IMediator> _mediator = new();
    private readonly Mock<ILanguageModelClient> _model = new();
    private readonly Mock<IDisposable> _hold = new();
    private readonly PatchesInMemory _kept = new();
    private readonly List<string> _said = [];
    private readonly List<(int Id, string Version, UpdateNotice Notice)> _notices = [];
    private readonly List<ChannelVideo> _videos = [];
    private readonly List<OfficialBoard> _boards = [];
    private readonly Dictionary<string, string> _korean = [];
    private readonly List<CatalogSong> _catalog = [];
    private readonly List<AddSongCommand> _added = [];
    private readonly List<LanguageModelRequest> _asked = [];

    public PatchSagaTests()
    {
        GivenTheCatalogHas("1.04.0", new DateOnly(2026, 12, 23));
        _youTube.SetupGet(y => y.HasKey).Returns(true);
        _youTube.Setup(y => y.GetVideos(It.IsAny<DateTimeOffset>(), It.IsAny<CancellationToken>())).ReturnsAsync(() => _videos.ToArray());
        _songs.Setup(s => s.GetAll(It.IsAny<CancellationToken>())).ReturnsAsync(() => new SongCatalog(_catalog.ToArray(), []));
        _piuGame.Setup(p => p.TryKeepTheImportOut()).Returns(_hold.Object);
        _piuGame.Setup(p => p.GetNotices(MixEnum.Phoenix2, It.IsAny<CancellationToken>())).ReturnsAsync(() => _notices.Select(notice => new UpdateNoticeTitle(notice.Id, "", notice.Version)).ToArray());
        _piuGame.Setup(p => p.GetNotice(MixEnum.Phoenix2, It.IsAny<int>(), It.IsAny<CancellationToken>())).ReturnsAsync((MixEnum _, int id, CancellationToken _) => _notices.Single(notice => notice.Id == id).Notice);
        _piuGame.Setup(p => p.GetBoards(MixEnum.Phoenix2, It.IsAny<CancellationToken>())).ReturnsAsync(() => _boards.ToArray());
        _piuGame.Setup(p => p.GetKoreanNames(MixEnum.Phoenix2, It.IsAny<IReadOnlyCollection<string>>(), It.IsAny<CancellationToken>())).ReturnsAsync(() => _korean);
        _mediator.Setup(m => m.Publish(It.IsAny<PatchGatheringChangedEvent>(), It.IsAny<CancellationToken>())).Callback(() => _said.Add(Short(_desk.Now.Gathering))).Returns(Task.CompletedTask);
        _mediator.Setup(m => m.Send(It.IsAny<AddSongCommand>(), It.IsAny<CancellationToken>())).ReturnsAsync((IRequest<SongAdded?> add, CancellationToken _) => Add((AddSongCommand)add));
        _model.Setup(m => m.Complete(It.IsAny<LanguageModelRequest>(), It.IsAny<CancellationToken>())).ReturnsAsync((LanguageModelRequest request, CancellationToken _) =>
        {
            _asked.Add(request);
            return new LanguageModelResponse(TheModelSays(), request.ModelId, new LanguageModelUsage(1, 1));
        });
        GivenANotice(349, "1.01.0");
        GivenANotice(362, "1.04.0");
    }

    private Func<string> TheModelSays { get; set; } = () => "{}";

    private Func<AddSongCommand, SongAdded?> WhenAdded { get; set; } = _ => new SongAdded(Guid.NewGuid(), true);

    private PatchJudge Judge => new(_model.Object, _kept, FakeDateTime.At(Now).Object, NullLogger<PatchJudge>.Instance);

    private PatchSongWriter Writer => new(_songs.Object, _charts.Object, _mediator.Object);

    private PatchSaga Saga => new(_desk, _piuGame.Object, _youTube.Object, _songs.Object, _kept, Judge, Writer, _charts.Object, FakeDateTime.At(Now).Object, _mediator.Object, NullLogger<PatchSaga>.Instance);

    private static string Short(PatchGatheringRecord? gathering) => gathering == null ? "found" : gathering.StoppedBy != null ? $"{gathering.Step} failed" : gathering.IsOver ? "over" : $"{gathering.Step}";

    private SongAdded? Add(AddSongCommand add)
    {
        var added = WhenAdded(add);
        _added.Add(add);
        var there = _catalog.FindIndex(song => song.Id == add.Song.Joins);
        var charts = add.Song.Charts.Select(chart => new CatalogChart(chart.Joins ?? Guid.NewGuid(), MixEnum.Phoenix2, new UpdateChart(chart.Type, chart.Level), false) { AddedIn = add.Version });
        if (there < 0) _catalog.Add(new CatalogSong(added?.Id ?? Guid.NewGuid(), add.Song.Name, add.Song.Artist, charts.ToArray()));
        else _catalog[there] = _catalog[there] with { Name = add.Song.Name, Charts = [.. _catalog[there].Charts, .. charts] };
        return added;
    }

    private void GivenTheCatalogHas(string version, DateOnly day)
    {
        var chart = new ChartBuilder().WithMix(MixEnum.Phoenix2).WithOriginalMix(MixEnum.Phoenix2).WithSongName("Onslaught").WithAddedIn(version, day).Build();
        var stamps = new[] { new VersionStamp(MixEnum.Phoenix2, "1.00.0", new DateOnly(2026, 7, 9), 10), new VersionStamp(MixEnum.Phoenix2, version, day, 20) };
        _charts.Setup(c => c.GetCatalog(It.IsAny<CancellationToken>())).ReturnsAsync(new ChartCatalog([new ChartLineage(Guid.NewGuid(), [chart])], stamps));
    }

    private void GivenANotice(int id, string version, params string[] songs)
    {
        _notices.Insert(0, (id, version, new UpdateNotice(new DateOnly(2027, 1, 27), songs.Select(song => new NoticeSong(song) { Bpm = "175", Category = "XROSS", Charts = [new UpdateChart(ChartType.Single, 17), new UpdateChart(ChartType.Double, 20)] }).ToArray(), songs.Length, [])));
        foreach (var song in songs)
        {
            GivenAVideo($"{song} S17, D20");
            _boards.Add(new OfficialBoard(song, song, new Uri($"https://piugame.com/{song}.png"), new UpdateChart(ChartType.Double, 20)));
            _korean[song] = $"{song} 한";
        }
    }

    private void GivenAVideo(string title, string bpm = "175", string stepArtist = "SUNNY") => _videos.Add(new ChannelVideo($"v{_videos.Count}", $"[PUMP IT UP - PHOENIX 2] {title}", $"Artist : Example\nBPM : {bpm}\nStep Artist : {stepArtist}", TimeSpan.FromSeconds(130)));

    private void GivenTheVideosSay(string bpm)
    {
        for (var i = 0; i < _videos.Count; i++) _videos[i] = _videos[i] with { Description = _videos[i].Description.Replace("BPM : 175", $"BPM : {bpm}") };
    }

    private static ConsumeContext<T> Message<T>(T message) where T : class
    {
        var context = new Mock<ConsumeContext<T>>();
        context.SetupGet(c => c.Message).Returns(message);
        return context.Object;
    }

    private Task LookAsync() => Saga.Consume(Message(new LookForPatchCommand()));

    private Task BringInAsync(string version = "1.05.0") => Saga.Consume(Message(new BringInPatchCommand(version)));

    private Task<NewPatchRecord> Shown() => new NewPatchHandler(_desk, _youTube.Object, _kept, _charts.Object).Handle(new GetNewPatchQuery(), CancellationToken.None);

    private PatchSongRecord Kept(string name) => _kept.Patches[0].Songs.Single(song => song.Song.Name == name).Song;

    private string[] NamesAdded => _added.Select(add => add.Song.Name.ToString()).ToArray();

    [Fact]
    [Trait("Verifies", "PATCH-001")]
    public async Task ItSaysWhichUpdateCameInLastAndWhetherThereIsAKey()
    {
        var shown = await Shown();
        Assert.Equal((new PatchInBrief("1.04.0", new DateOnly(2026, 12, 23), 1, 1), true, null, null, null), (shown.LastIn, shown.HasKey, shown.Gathering, shown.Plan, shown.Found));

        _youTube.SetupGet(y => y.HasKey).Returns(false);
        Assert.False((await Shown()).HasKey);
    }

    [Fact]
    [Trait("Verifies", "PATCH-001")]
    public async Task WithNothingNewerItSaysSo()
    {
        await LookAsync();

        var shown = await Shown();
        Assert.Equal(("1.04.0", 0), (shown.Gathering!.Nothing!.Than, shown.Gathering.Nothing.WithoutSongs.Count));
        Assert.Null(shown.Found);
        _piuGame.Verify(p => p.GetNotice(It.IsAny<MixEnum>(), It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "PATCH-001")]
    public async Task ANewerUpdateIsFoundAndNothingOfItIsGathered()
    {
        GivenANotice(369, "1.04.1");
        GivenANotice(370, "1.05.0", "Skyfall", "Starfall");
        GivenANotice(375, "1.10.0", "Moonfall");

        await LookAsync();

        var shown = await Shown();
        Assert.Equal((new PatchFoundRecord("1.05.0", new DateOnly(2027, 1, 27), 2), null, null), (shown.Found, shown.Gathering, shown.Plan));
        _youTube.Verify(y => y.GetVideos(It.IsAny<DateTimeOffset>(), It.IsAny<CancellationToken>()), Times.Never);
        _piuGame.Verify(p => p.GetBoards(It.IsAny<MixEnum>(), It.IsAny<CancellationToken>()), Times.Never);
        GivenTheCatalogHas("1.05.0", new DateOnly(2027, 1, 27));
        Assert.Null((await Shown()).Found);
    }

    [Fact]
    [Trait("Verifies", "PATCH-001")]
    public async Task AnUpdateWithoutSongsIsNothingToBringInAndIsNamed()
    {
        GivenANotice(369, "1.04.1");

        await LookAsync();

        Assert.Equal(["1.04.1"], (await Shown()).Gathering!.Nothing!.WithoutSongs);
    }

    [Fact]
    [Trait("Verifies", "PATCH-001")]
    [Trait("Verifies", "PATCH-007")]
    public async Task AnUpdateWhoseSongsCouldNotBeReadIsNeverTakenForOneWithoutSongs()
    {
        _notices.Insert(0, (370, "1.05.0", new UpdateNotice(new DateOnly(2027, 1, 27), [], 0, ["1) Title : Skyfall"])));
        await LookAsync();
        Assert.Equal("1.05.0", (await Shown()).Found!.Version);

        await BringInAsync();

        Assert.Contains(new NoticeUnread("1) Title : Skyfall"), (await Shown()).Plan!.Loose);
    }

    [Fact]
    [Trait("Verifies", "PATCH-002")]
    [Trait("Verifies", "PATCH-008")]
    [Trait("Verifies", "PATCH-009")]
    public async Task OnePressGathersChecksAndAddsEverySongThatIsReady()
    {
        GivenANotice(370, "1.05.0", "Skyfall", "Starfall");
        await LookAsync();
        _said.Clear();

        await BringInAsync();

        var shown = await Shown();
        Assert.Equal(["Notice", "Videos", "Boards", "Catalog", "Agreement", "Adding", "over"], _said);
        Assert.Equal((new NoticeInNumbers("1.05.0", 2, 2, 4), new VideosInNumbers(2, 4, 4), new BoardsInNumbers(2, 2), new CatalogInNumbers(2, 0, 0, 0), new SettledInNumbers(0, 0), new AddedInNumbers(2, 4, 0, 0)),
            (shown.Gathering!.Notice, shown.Gathering.Videos, shown.Gathering.Boards, shown.Gathering.Catalog, shown.Gathering.Settled, shown.Gathering.Added));
        Assert.Equal(["Skyfall", "Starfall"], NamesAdded);
        var (song, command) = (_added[0].Song, _added[0]);
        Assert.Equal((MixEnum.Phoenix2, "1.05.0", new DateOnly(2027, 1, 27)), (command.Mix, command.Version, command.Day!.Value));
        Assert.Equal(("Skyfall", "Skyfall 한", "Example", SongType.Arcade, Bpm.From(175), TimeSpan.FromSeconds(130), "https://piugame.com/Skyfall.png", Channel.Xross, null),
            (song.Name.ToString(), song.KoreanName.ToString(), song.Artist.ToString(), song.Type, song.Bpm, song.Length, song.Jacket.ToString(), song.Channel!.Value, song.Joins));
        Assert.Equal(["S17 SUNNY https://www.youtube.com/embed/v0 PUMP IT UP Official", "D20 SUNNY https://www.youtube.com/embed/v0 PUMP IT UP Official"], song.Charts.Select(chart => $"{chart.Type.GetShortHand()}{chart.Level} {chart.StepArtist} {chart.Video!.Address} {chart.Video.Channel}"));
        Assert.Equal((null, "1.05.0", true), (shown.Found, shown.Plan!.Version, shown.Plan.Songs.All(each => each.IsAdded)));
        Assert.Empty(shown.Waiting);
        _charts.Verify(charts => charts.ClearCache(), Times.Once);
        _hold.Verify(h => h.Dispose(), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "PATCH-004")]
    public async Task VideosAreAskedForFromTheKoreanDayOfTheUpdateBeforeOnAlsoWhenItIsBroughtInAgain()
    {
        GivenANotice(370, "1.05.0", "Skyfall");
        await BringInAsync();
        var (before, itself) = (new VersionStamp(MixEnum.Phoenix2, "1.04.0", new DateOnly(2026, 12, 23), 20), new VersionStamp(MixEnum.Phoenix2, "1.05.0", new DateOnly(2027, 1, 27), 30));
        _charts.Setup(c => c.GetCatalog(It.IsAny<CancellationToken>())).ReturnsAsync(new ChartCatalog([], [before, itself]));

        await BringInAsync();

        _youTube.Verify(y => y.GetVideos(new DateTimeOffset(2026, 12, 22, 15, 0, 0, TimeSpan.Zero), It.IsAny<CancellationToken>()), Times.Exactly(2));
    }

    [Fact]
    [Trait("Verifies", "PATCH-002")]
    public async Task AStepThatFailsStopsThereWithItsReasonAndCanBePressedAgain()
    {
        GivenANotice(370, "1.05.0", "Skyfall");
        await LookAsync();
        _piuGame.Setup(p => p.GetKoreanNames(MixEnum.Phoenix2, It.IsAny<IReadOnlyCollection<string>>(), It.IsAny<CancellationToken>())).ThrowsAsync(new HttpRequestException("PIUGAME didn't answer in time"));

        await Assert.ThrowsAsync<HttpRequestException>(() => BringInAsync());

        var stopped = await Shown();
        Assert.Equal((PatchStep.Boards, "PIUGAME didn't answer in time", true), (stopped.Gathering!.Step, stopped.Gathering.StoppedBy, stopped.Gathering.IsOver));
        Assert.Equal(("1.05.0", null, 0), (stopped.Found!.Version, stopped.Plan, _added.Count));
        _hold.Verify(h => h.Dispose(), Times.Once);

        _piuGame.Setup(p => p.GetKoreanNames(MixEnum.Phoenix2, It.IsAny<IReadOnlyCollection<string>>(), It.IsAny<CancellationToken>())).ReturnsAsync(_korean);
        await BringInAsync();
        Assert.Equal(["Skyfall"], NamesAdded);
    }

    [Fact]
    [Trait("Verifies", "PATCH-002")]
    public async Task ASecondPressWhileOneRunsDoesNothing()
    {
        GivenANotice(370, "1.05.0", "Skyfall");
        var boards = new TaskCompletionSource<IReadOnlyList<OfficialBoard>>();
        _piuGame.Setup(p => p.GetBoards(MixEnum.Phoenix2, It.IsAny<CancellationToken>())).Returns(boards.Task);

        var first = BringInAsync();
        await BringInAsync();
        await LookAsync();

        Assert.Equal((PatchStep.Boards, false, "1.05.0"), (_desk.Now.Gathering!.Step, _desk.Now.Gathering.IsOver, _desk.Now.Gathering.Version));
        boards.SetResult(_boards);
        await first;
        Assert.Equal(["Skyfall"], NamesAdded);
        _piuGame.Verify(p => p.GetNotices(MixEnum.Phoenix2, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "PATCH-005")]
    public async Task NothingIsReadWhileTheWeeklyImportRuns()
    {
        GivenANotice(370, "1.05.0", "Skyfall");
        _piuGame.Setup(p => p.TryKeepTheImportOut()).Returns((IDisposable?)null);

        await Assert.ThrowsAsync<InvalidOperationException>(() => BringInAsync());

        Assert.StartsWith("The weekly import is reading PIUGAME’s boards.", (await Shown()).Gathering!.StoppedBy);
        _piuGame.Verify(p => p.GetNotices(It.IsAny<MixEnum>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Theory]
    [Trait("Verifies", "PATCH-001")]
    [InlineData("1.05.0", false, "The site has no key for YouTube (YouTube:ApiKey).")]
    [InlineData("1.04.0", true, "1.04.0 isn’t newer than what’s in.")]
    [InlineData("1.06.0", true, "PIUGAME’s list has no notice of 1.06.0 any more.")]
    public async Task APressThatCannotBeRightAddsNothing(string version, bool hasKey, string why)
    {
        GivenANotice(370, "1.05.0", "Skyfall");
        _youTube.SetupGet(y => y.HasKey).Returns(hasKey);

        Assert.Equal(why, (await Assert.ThrowsAsync<InvalidOperationException>(() => BringInAsync(version))).Message);

        Assert.Empty(_added);
    }

    [Fact]
    [Trait("Verifies", "PATCH-009")]
    [Trait("Verifies", "PATCH-010")]
    public async Task ASongThatFailsWaitsWithItsReasonAndStopsNoneAfterIt()
    {
        GivenANotice(370, "1.05.0", "Skyfall", "Starfall");
        WhenAdded = add => add.Song.Name == "Skyfall" ? throw new InvalidOperationException("outer", new InvalidOperationException("No room for it.")) : new SongAdded(Guid.NewGuid(), false);

        await BringInAsync();

        var shown = await Shown();
        Assert.Equal(["Starfall"], NamesAdded);
        Assert.Equal(new AddedInNumbers(1, 2, 0, 1), shown.Gathering!.Added);
        Assert.Equal(("1.05.0", "Skyfall", "No room for it."), (shown.Waiting.Single().Version, shown.Waiting.Single().Song.Name, Assert.IsType<NotWritten>(Assert.Single(shown.Waiting.Single().Song.Disagreements)).Why));
        Assert.True(shown.Plan!.Songs.Single(song => song.Name == "Starfall").KeepsPiuGamesJacket);

        WhenAdded = _ => new SongAdded(Guid.NewGuid(), true);
        await BringInAsync();
        Assert.Equal(["Starfall", "Skyfall"], NamesAdded);
        Assert.Empty((await Shown()).Waiting);
    }

    [Fact]
    [Trait("Verifies", "PATCH-009")]
    public async Task APressAfterARestartInTheMiddleAddsTheRestAndNothingTwice()
    {
        GivenANotice(370, "1.05.0", "Skyfall", "Starfall", "Moonfall");
        WhenAdded = _ => _added.Count == 1 ? throw new OperationCanceledException() : new SongAdded(Guid.NewGuid(), true);
        using var stop = new CancellationTokenSource();
        var context = new Mock<ConsumeContext<BringInPatchCommand>>();
        context.SetupGet(c => c.Message).Returns(new BringInPatchCommand("1.05.0"));
        context.SetupGet(c => c.CancellationToken).Returns(stop.Token);
        _mediator.Setup(m => m.Send(It.Is<AddSongCommand>(add => add.Song.Name == "Starfall"), It.IsAny<CancellationToken>())).Callback(stop.Cancel).ThrowsAsync(new OperationCanceledException());
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => Saga.Consume(context.Object));
        Assert.Equal(["Skyfall"], NamesAdded);
        _charts.Verify(charts => charts.ClearCache(), Times.Once);

        WhenAdded = _ => new SongAdded(Guid.NewGuid(), true);
        _mediator.Setup(m => m.Send(It.Is<AddSongCommand>(add => add.Song.Name == "Starfall"), It.IsAny<CancellationToken>())).ReturnsAsync((IRequest<SongAdded?> add, CancellationToken _) => Add((AddSongCommand)add));
        Assert.Equal([("Skyfall", true), ("Starfall", false), ("Moonfall", false)], (await Shown()).Plan!.Songs.Select(song => (song.Name, song.IsAdded)));
        await BringInAsync();

        Assert.Equal(["Skyfall", "Starfall", "Moonfall"], NamesAdded);
    }

    private void GivenTheNoticeListsNoCharts() => _notices[0] = _notices[0] with { Notice = _notices[0].Notice with { Songs = _notices[0].Notice.Songs.Select(song => song with { Charts = [] }).ToArray() } };

    [Fact]
    [Trait("Verifies", "PATCH-007")]
    [Trait("Verifies", "PATCH-010")]
    [Trait("Verifies", "PATCH-011")]
    public async Task ASongNamedWithoutItsChartsGoesInOnlyWithItsOwnPressAndWithWhatItsVideosShowByThen()
    {
        _model.SetupGet(m => m.IsConfigured).Returns(true);
        GivenANotice(370, "1.05.0", "Skyfall");
        GivenTheNoticeListsNoCharts();
        await BringInAsync();
        Assert.Equal((0, "S17 D20", new SettledInNumbers(0, 1), new AddedInNumbers(0, 0, 0, 1)), (_added.Count, ChartsOf(Kept("Skyfall")), (await Shown()).Gathering!.Settled, (await Shown()).Gathering!.Added));
        Assert.Equal(("Skyfall", 0, 1), ((await Shown()).Waiting.Single().Song.Name, (await Shown()).Waiting.Single().Questions.Count, (await Upkeep()).Waiting.Single().Songs));
        GivenAVideo("Skyfall CO-OP x2");

        await BringInAsync();

        Assert.Equal((0, "S17 D20 CO-OP x2"), (_added.Count, ChartsOf(Kept("Skyfall"))));
        Assert.IsType<ChartsFromVideosAlone>(Assert.Single(Kept("Skyfall").Disagreements));
        Assert.True((await AnswerAsync()).IsIn);
        Assert.Equal(3, Assert.Single(_added).Song.Charts.Count);
        Assert.Empty(_asked);
        Assert.Null(_kept.AskedAt);
    }

    [Fact]
    [Trait("Verifies", "PATCH-010")]
    public async Task APressThatLeftSomethingOpenLetsNoOtherChartsInLater()
    {
        GivenANotice(370, "1.05.0", "Skyfall");
        GivenTheNoticeListsNoCharts();
        _catalog.Add(new CatalogSong(Guid.NewGuid(), "Skyfell", "Example", [new CatalogChart(Guid.NewGuid(), MixEnum.Rise, new UpdateChart(ChartType.Single, 7), false), new CatalogChart(Guid.NewGuid(), MixEnum.Rise, new UpdateChart(ChartType.Single, 17), false)]));
        await BringInAsync();
        Assert.False((await AnswerAsync(("song", "Skyfell"))).IsIn);
        Assert.IsType<RiseSinglesLeft>(Assert.Single(Kept("Skyfall").Disagreements));
        GivenAVideo("Skyfall S7");

        await BringInAsync();

        Assert.Equal((PatchStanding.Joins, "S7 S17 D20"), (Kept("Skyfall").Standing, ChartsOf(Kept("Skyfall"))));
        Assert.IsType<ChartsFromVideosAlone>(Assert.Single(Kept("Skyfall").Disagreements));
        Assert.Empty(_added);
    }

    [Fact]
    [Trait("Verifies", "PATCH-006")]
    [Trait("Verifies", "PATCH-009")]
    public async Task AChartWhoseVideoCameLaterGoesInWithAnotherPress()
    {
        GivenANotice(370, "1.05.0", "Skyfall");
        GivenTheNoticeListsNoCharts();
        await BringInAsync();
        Assert.True((await AnswerAsync()).IsIn);
        GivenAVideo("Skyfall CO-OP x2");

        await BringInAsync();

        Assert.Equal(["S17 D20", "CoOp2"], _added.Select(add => string.Join(" ", add.Song.Charts.Select(chart => $"{chart.Type.GetShortHand()}{chart.Level}"))));
        Assert.Equal((true, _catalog.Single().Id), (_added[1].Song.IsPartlyIn, _added[1].Song.Joins!.Value));
        await BringInAsync();
        Assert.Equal(2, _added.Count);
    }

    private Task<PatchSongAnswer> AnswerAsync(params (string Key, string Typed)[] answers) =>
        new AddPatchSongHandler(_desk, _youTube.Object, _songs.Object, _kept, Writer, _charts.Object, _mediator.Object, NullLogger<AddPatchSongHandler>.Instance).Handle(new AddPatchSongCommand("1.05.0", Kept("Skyfall"), answers.ToDictionary(answer => answer.Key, answer => answer.Typed)), CancellationToken.None);

    private static string ChartsOf(PatchSongRecord song) => string.Join(" ", song.Charts.Select(chart => chart.Chart));

    private static string[] AskedOf(PatchSongRecord song) => PatchQuestions.Of(song).Select(question => question.Key).ToArray();

    [Fact]
    [Trait("Verifies", "PATCH-010")]
    public async Task WhatWasTypedForASongThatWaitsIsAskedForAgainByAnotherPress()
    {
        GivenANotice(370, "1.05.0", "Skyfall");
        _notices[0] = (370, "1.05.0", _notices[0].Notice with { Songs = [new NoticeSong("Skyfall") { Category = "XROSS" }] });
        _videos.Clear();
        _boards.Clear();
        _korean.Clear();
        await BringInAsync();
        var asked = AskedOf(Kept("Skyfall"));
        Assert.Equal(["artist", "bpm", "charts", "jacket", "korean name", "length"], asked.Order());
        Assert.False((await AnswerAsync(("artist", "Example"), ("bpm", "157"), ("charts", "S16, D18"), ("jacket", "https://piugame.com/a.png"), ("korean name", "스카이폴"), ("length", "2:10"))).IsIn);
        Assert.Equal(("S16 D18", Bpm.From(157)), (string.Join(" ", Kept("Skyfall").Charts.Select(chart => chart.Chart)), Kept("Skyfall").Bpm));

        await BringInAsync();

        var song = Kept("Skyfall");
        Assert.Equal(asked, AskedOf(song));
        Assert.DoesNotContain(song.Disagreements, about => about is ChangedSince);
        Assert.Equal((0, 0, null, null), (song.Settled.Count, song.Charts.Count, song.Bpm, song.Length));
        Assert.Empty(_added);
    }

    [Fact]
    [Trait("Verifies", "PATCH-009")]
    [Trait("Verifies", "PATCH-010")]
    public async Task WhatTheSourcesSayByNowIsComparedWithWhatWasTyped()
    {
        GivenANotice(370, "1.05.0", "Skyfall");
        _videos.Clear();
        GivenAVideo("Skyfall S17");
        await BringInAsync();
        Assert.Equal(["video of D20"], AskedOf(Kept("Skyfall")));
        var typed = Kept("Skyfall").Answered(new Dictionary<string, string> { ["video of D20"] = "mine" }, new Dictionary<string, PatchVideoRecord> { ["video of D20"] = new("mine", "Skyfall D20") { StepArtist = "SUNNY" } }).Song;
        _kept.Patches[0] = _kept.Patches[0] with { Songs = [_kept.Patches[0].Songs[0] with { Song = typed }] };
        GivenAVideo("Skyfall D20");

        await BringInAsync();

        var change = Assert.Single(Assert.IsType<ChangedSince>(Assert.Single(Kept("Skyfall").Disagreements)).Changes);
        Assert.Equal((PatchFact.Video, "mine", "v1"), (change.What, change.Was, change.Is));
        Assert.Empty(_added);
    }

    [Fact]
    [Trait("Verifies", "PATCH-009")]
    [Trait("Verifies", "PATCH-010")]
    public async Task WhatWasTypedForASongThatIsInStaysSoALateChartGoesInByItself()
    {
        GivenANotice(370, "1.05.0", "Skyfall");
        _korean.Clear();
        await BringInAsync();
        Assert.True((await AnswerAsync(("korean name", "스카이폴"))).IsIn);
        GivenTheNoticeListsNoCharts();
        GivenAVideo("Skyfall CO-OP x2");

        await BringInAsync();

        Assert.Equal(("스카이폴", 2), (_added[^1].Song.KoreanName.ToString(), _added.Count));
    }

    [Fact]
    [Trait("Verifies", "PATCH-008")]
    public async Task ASongFromRiseIsStillShownAsOneAfterAnotherPress()
    {
        GivenANotice(370, "1.05.0", "Skyfall");
        var single = new CatalogChart(Guid.NewGuid(), MixEnum.Rise, new UpdateChart(ChartType.Single, 17), false);
        _catalog.Add(new CatalogSong(Guid.NewGuid(), "Skyfall", "Example (예시)", [single]));
        await BringInAsync();
        Assert.Single(_added);

        await BringInAsync();

        var song = Assert.Single(_kept.Patches[0].Songs);
        Assert.Equal((true, PatchStanding.IsIn, single.Id), (song.IsIn, song.Song.Standing, song.Song.Charts.Single(chart => chart.Chart == single.Chart).Joins!.Value));
        Assert.Single(_added);
    }

    [Fact]
    [Trait("Verifies", "PATCH-009")]
    public async Task WhatChangedSinceItWasShownIsSaidAndWaitsForAnotherLook()
    {
        GivenANotice(370, "1.05.0", "Skyfall");
        _videos.Clear();
        GivenAVideo("Skyfall S17");
        await BringInAsync();
        Assert.IsType<NotOneVideo>(Assert.Single(Kept("Skyfall").Disagreements));
        GivenAVideo("Skyfall D20");
        _korean["Skyfall"] = "다른 이름";

        await BringInAsync();

        var change = Assert.Single(Assert.IsType<ChangedSince>(Assert.Single(Kept("Skyfall").Disagreements)).Changes);
        Assert.Equal((PatchFact.KoreanName, "Skyfall 한", "다른 이름"), (change.What, change.Was, change.Is));
        Assert.Empty(_added);
        await BringInAsync();
        Assert.Equal("다른 이름", Assert.Single(_added).Song.KoreanName.ToString());
    }

    [Fact]
    [Trait("Verifies", "PATCH-011")]
    public async Task NothingIsSentWhenEverythingAgrees()
    {
        _model.SetupGet(m => m.IsConfigured).Returns(true);
        GivenANotice(370, "1.05.0", "Skyfall");

        await BringInAsync();

        Assert.Empty(_asked);
        Assert.Null(_kept.AskedAt);
    }

    [Fact]
    [Trait("Verifies", "PATCH-011")]
    public async Task WhatTheModelChoosesGoesInWithBothSidesAndItsReasonKept()
    {
        _model.SetupGet(m => m.IsConfigured).Returns(true);
        GivenANotice(370, "1.05.0", "Skyfall");
        GivenTheVideosSay("119");
        TheModelSays = () => """{"q1":{"reason":"The notice repeats the line above.","answer":"2"}}""";

        await BringInAsync();

        Assert.Equal(Bpm.From(119), Assert.Single(_added).Song.Bpm);
        var settled = Assert.Single((await Shown()).Plan!.Songs[0].Settled);
        Assert.Equal(("175", "119", "119", "The notice repeats the line above."), (Assert.IsType<TwoSpeeds>(settled.Question.About).Notice, Assert.IsType<TwoSpeeds>(settled.Question.About).InVideos[0].Bpm, settled.Choice, settled.Reason));
        Assert.Equal(new SettledInNumbers(1, 0), (await Shown()).Gathering!.Settled);

        await BringInAsync();
        Assert.Equal((1, 1, "119"), (_asked.Count, _added.Count, Assert.Single((await Shown()).Plan!.Songs[0].Settled).Choice));
    }

    [Fact]
    [Trait("Verifies", "PATCH-011")]
    public async Task TheModelIsGivenWhatTheSourcesSayAndTheAnswersItMayGive()
    {
        _model.SetupGet(m => m.IsConfigured).Returns(true);
        GivenANotice(370, "1.05.0", "Skyfall");
        _videos.Clear();
        GivenAVideo("Skyfall S17");
        GivenAVideo("Skyfall S17");
        GivenAVideo("Beethoven D20");

        await BringInAsync();

        var request = Assert.Single(_asked);
        Assert.Equal("claude-opus-5-6", request.ModelId);
        using var message = JsonDocument.Parse(request.UserPrompt);
        using var schema = JsonDocument.Parse(request.JsonSchema!);
        Assert.Equal(["Several videos name its chart S17. Which one shows it?", "No video's title names its chart D20. Which of the update's videos that fit no chart shows it?"], message.RootElement.GetProperty("questions").EnumerateArray().Select(question => question.GetProperty("asks").GetString()));
        Assert.Equal(["1", "2", "maintainer"], schema.RootElement.GetProperty("properties").GetProperty("q1").GetProperty("properties").GetProperty("answer").GetProperty("enum").EnumerateArray().Select(answer => answer.GetString()));
        Assert.Equal(["1", "maintainer"], schema.RootElement.GetProperty("properties").GetProperty("q2").GetProperty("properties").GetProperty("answer").GetProperty("enum").EnumerateArray().Select(answer => answer.GetString()));
        Assert.Equal("[PUMP IT UP - PHOENIX 2] Beethoven D20", message.RootElement.GetProperty("questions")[1].GetProperty("answers")[0].GetProperty("means").GetString());
    }

    [Theory]
    [Trait("Verifies", "PATCH-011")]
    [InlineData("""{"q1":{"reason":"Neither.","answer":"124"}}""")]
    [InlineData("""{"q1":{"reason":"Neither.","answer":"3"}}""")]
    [InlineData("""{"q1":{"reason":"Neither.","answer":"0"}}""")]
    [InlineData("""{"q1":{"reason":"It's open.","answer":"maintainer"}}""")]
    [InlineData("""{"q1":{"reason":"Cut off","answ""")]
    [InlineData("""{"q1":"2"}""")]
    [InlineData("""["2"]""")]
    [InlineData("{}")]
    [InlineData("")]
    public async Task AnyOtherAnswerLeavesTheSongWaitingAndNobodyIsAskedAgain(string answer)
    {
        _model.SetupGet(m => m.IsConfigured).Returns(true);
        GivenANotice(370, "1.05.0", "Skyfall");
        GivenTheVideosSay("119");
        TheModelSays = () => answer;

        await BringInAsync();
        TheModelSays = () => """{"q1":{"reason":"Now it knows.","answer":"2"}}""";
        await BringInAsync();

        Assert.Single(_asked);
        Assert.Empty(_added);
        Assert.IsType<TwoSpeeds>(Assert.Single((await Shown()).Waiting.Single().Song.Disagreements));
    }

    [Fact]
    [Trait("Verifies", "PATCH-011")]
    public async Task NoAnswerAndACrashWhileAskingLeaveTheSongWaitingAndAreTheOneCall()
    {
        _model.SetupGet(m => m.IsConfigured).Returns(true);
        GivenANotice(370, "1.05.0", "Skyfall");
        GivenTheVideosSay("119");
        TheModelSays = () => throw new TaskCanceledException("two minutes are over");
        await BringInAsync();
        Assert.Single((await Shown()).Waiting);

        TheModelSays = () => """{"q1":{"reason":"Now it knows.","answer":"2"}}""";
        await BringInAsync();

        Assert.Equal((1, 0), (_asked.Count, _added.Count));
    }

    [Fact]
    [Trait("Verifies", "PATCH-011")]
    public async Task WithoutAKeyNobodyIsAskedAndOnceThereIsOneTheUpdateStillHasItsCall()
    {
        GivenANotice(370, "1.05.0", "Skyfall");
        GivenTheVideosSay("119");
        await BringInAsync();
        Assert.Equal((0, 1), (_asked.Count, (await Shown()).Waiting.Count));

        _model.SetupGet(m => m.IsConfigured).Returns(true);
        TheModelSays = () => """{"q1":{"reason":"It repeats the line above.","answer":"2"}}""";
        await BringInAsync();

        Assert.Equal((1, 1), (_asked.Count, _added.Count));
    }

    [Fact]
    [Trait("Verifies", "PATCH-008")]
    [Trait("Verifies", "PATCH-010")]
    public async Task ASongThatWaitsOutlastsTheNextUpdateUntilTheCatalogHasIt()
    {
        GivenANotice(370, "1.05.0", "Skyfall");
        GivenTheVideosSay("119");
        await BringInAsync();
        GivenTheCatalogHas("1.05.0", new DateOnly(2027, 1, 27));
        GivenANotice(380, "1.06.0", "Starfall");

        await LookAsync();
        await BringInAsync("1.06.0");

        var shown = await Shown();
        Assert.Equal(("1.06.0", "Starfall"), (shown.Plan!.Version, shown.Plan.Songs.Single().Name));
        Assert.Equal([("1.05.0", "Skyfall")], shown.Waiting.Select(waiting => (waiting.Version, waiting.Song.Name)));
        Assert.Equal([("1.05.0", 1)], (await Upkeep()).Waiting);

        var chart = new ChartBuilder().WithMix(MixEnum.Phoenix2).WithOriginalMix(MixEnum.Phoenix2).WithSongName("SKYFALL").WithAddedIn("1.05.0", new DateOnly(2027, 1, 27)).Build();
        _charts.Setup(c => c.GetCatalog(It.IsAny<CancellationToken>())).ReturnsAsync(new ChartCatalog([new ChartLineage(Guid.NewGuid(), [chart])], [new VersionStamp(MixEnum.Phoenix2, "1.05.0", new DateOnly(2027, 1, 27), 20)]));
        Assert.Empty((await Shown()).Waiting);
        Assert.Empty((await Upkeep()).Waiting);
    }

    private Task<ChartsUpkeepRecord> Upkeep() => new NewPatchHandler(_desk, _youTube.Object, _kept, _charts.Object).Handle(new GetChartsUpkeepQuery(), CancellationToken.None);
}
