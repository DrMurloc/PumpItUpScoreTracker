using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using MassTransit;
using MediatR;
using Moq;
using ScoreTracker.Catalog.Application;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Events;
using ScoreTracker.Catalog.Contracts.Messages;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Catalog.Domain.Patches;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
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
    private readonly Mock<IDisposable> _hold = new();
    private readonly List<string> _said = [];
    private readonly List<(int Id, string Version, UpdateNotice Notice)> _notices = [];

    public PatchSagaTests()
    {
        GivenTheCatalogHas("1.04.0", new DateOnly(2026, 12, 23));
        _youTube.SetupGet(y => y.HasKey).Returns(true);
        _youTube.Setup(y => y.GetVideos(It.IsAny<DateTimeOffset>(), It.IsAny<CancellationToken>())).ReturnsAsync(
        [
            new ChannelVideo("one", "[PUMP IT UP - PHOENIX 2] Skyfall (스카이폴) S17, D20", "Artist : Example\nBPM : 175\nStep Artist : SUNNY", TimeSpan.FromSeconds(130))
        ]);
        _songs.Setup(s => s.GetAll(It.IsAny<CancellationToken>())).ReturnsAsync(new SongCatalog([], []));
        _piuGame.Setup(p => p.TryKeepTheImportOut()).Returns(_hold.Object);
        _piuGame.Setup(p => p.GetNotices(MixEnum.Phoenix2, It.IsAny<CancellationToken>())).ReturnsAsync(() => _notices.Select(notice => new UpdateNoticeTitle(notice.Id, "", notice.Version)).ToArray());
        _piuGame.Setup(p => p.GetNotice(MixEnum.Phoenix2, It.IsAny<int>(), It.IsAny<CancellationToken>())).ReturnsAsync((MixEnum _, int id, CancellationToken _) => _notices.Single(notice => notice.Id == id).Notice);
        _piuGame.Setup(p => p.GetBoards(MixEnum.Phoenix2, It.IsAny<CancellationToken>())).ReturnsAsync([new OfficialBoard("board", "Skyfall", new Uri("https://piugame.com/skyfall.png"), new UpdateChart(ChartType.Double, 20))]);
        _piuGame.Setup(p => p.GetKoreanNames(MixEnum.Phoenix2, new[] { "board" }, It.IsAny<CancellationToken>())).ReturnsAsync(new Dictionary<string, string> { ["board"] = "스카이폴" });
        _mediator.Setup(m => m.Publish(It.IsAny<PatchGatheringChangedEvent>(), It.IsAny<CancellationToken>())).Callback(() => _said.Add(Short(_desk.Now.Gathering!))).Returns(Task.CompletedTask);
        GivenANotice(349, "1.01.0");
        GivenANotice(362, "1.04.0");
    }

    private PatchSaga Saga => new(_desk, _piuGame.Object, _youTube.Object, _songs.Object, _charts.Object, FakeDateTime.At(Now).Object, _mediator.Object);

    private static string Short(PatchGatheringRecord gathering) => gathering.StoppedBy != null ? $"{gathering.Step} failed" : gathering.IsOver ? "over" : $"{gathering.Step}";

    private void GivenTheCatalogHas(string version, DateOnly day)
    {
        var chart = new ChartBuilder().WithMix(MixEnum.Phoenix2).WithOriginalMix(MixEnum.Phoenix2).WithSongName("Onslaught").WithAddedIn(version, day).Build();
        var stamps = new[] { new VersionStamp(MixEnum.Phoenix2, "1.00.0", new DateOnly(2026, 7, 9), 10), new VersionStamp(MixEnum.Phoenix2, version, day, 20) };
        _charts.Setup(c => c.GetCatalog(It.IsAny<CancellationToken>())).ReturnsAsync(new ChartCatalog([new ChartLineage(Guid.NewGuid(), [chart])], stamps));
    }

    private void GivenANotice(int id, string version, params string[] songs)
    {
        _notices.Insert(0, (id, version, new UpdateNotice(new DateOnly(2027, 1, 27), songs.Select(song => new NoticeSong(song) { Bpm = "175", Category = "XROSS", Charts = [new UpdateChart(ChartType.Single, 17), new UpdateChart(ChartType.Double, 20)] }).ToArray(), songs.Length, [])));
    }

    private Task GatherAsync()
    {
        var context = new Mock<ConsumeContext<GatherPatchCommand>>();
        context.SetupGet(c => c.Message).Returns(new GatherPatchCommand());
        return Saga.Consume(context.Object);
    }

    private Task<NewPatchRecord> Shown() => Saga.Handle(new GetNewPatchQuery(), CancellationToken.None);

    [Fact]
    [Trait("Verifies", "PATCH-001")]
    public async Task ItSaysWhichUpdateCameInLastAndWhetherThereIsAKey()
    {
        Assert.Equal(new NewPatchRecord(new PatchInBrief("1.04.0", new DateOnly(2026, 12, 23), 1, 1), true, null, null), await Shown());

        _youTube.SetupGet(y => y.HasKey).Returns(false);
        Assert.False((await Shown()).HasKey);
    }

    [Fact]
    [Trait("Verifies", "PATCH-001")]
    public async Task WithNothingNewerItStopsAfterTheNoticesAndSaysSo()
    {
        await GatherAsync();

        var shown = await Shown();
        Assert.Equal(("1.04.0", 0), (shown.Gathering!.Nothing!.Than, shown.Gathering.Nothing.WithoutSongs.Count));
        Assert.Null(shown.Plan);
        _youTube.Verify(y => y.GetVideos(It.IsAny<DateTimeOffset>(), It.IsAny<CancellationToken>()), Times.Never);
        _piuGame.Verify(p => p.GetNotice(It.IsAny<MixEnum>(), It.IsAny<int>(), It.IsAny<CancellationToken>()), Times.Never);
        _hold.Verify(h => h.Dispose(), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "PATCH-002")]
    [Trait("Verifies", "PATCH-008")]
    public async Task ANewerUpdateIsGatheredStepByStepAndIsThereOnTheNextVisit()
    {
        GivenANotice(370, "1.05.0", "Skyfall");

        await GatherAsync();

        var shown = await Shown();
        Assert.Equal(["Notice", "Videos", "Boards", "Catalog", "Agreement", "over"], _said);
        Assert.Equal((new NoticeInNumbers("1.05.0", 1, 1, 2), new VideosInNumbers(1, 2, 2), new BoardsInNumbers(1, 1), new CatalogInNumbers(1, 0, 0, 0), 0),
            (shown.Gathering!.Notice, shown.Gathering.Videos, shown.Gathering.Boards, shown.Gathering.Catalog, shown.Gathering.Disagreements));
        Assert.Equal(("1.05.0", "Skyfall", true), (shown.Plan!.Version, shown.Plan.Songs.Single().Name, shown.Plan.Songs.Single().IsReady));
        _hold.Verify(h => h.Dispose(), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "PATCH-004")]
    public async Task VideosAreAskedForFromTheKoreanDayOfTheLastUpdateOn()
    {
        GivenANotice(370, "1.05.0", "Skyfall");

        await GatherAsync();

        _youTube.Verify(y => y.GetVideos(new DateTimeOffset(2026, 12, 22, 15, 0, 0, TimeSpan.Zero), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "PATCH-001")]
    public async Task OfTwoNewerUpdatesTheFirstWithSongsIsTheNextOne()
    {
        GivenANotice(369, "1.04.1");
        GivenANotice(371, "1.05.0", "Skyfall");
        GivenANotice(375, "1.10.0", "Starfall");

        await GatherAsync();

        Assert.Equal("1.05.0", (await Shown()).Plan!.Version);
    }

    [Fact]
    [Trait("Verifies", "PATCH-001")]
    public async Task AnUpdateWithoutSongsIsNothingToBringInAndIsNamed()
    {
        GivenANotice(369, "1.04.1");

        await GatherAsync();

        Assert.Equal(["1.04.1"], (await Shown()).Gathering!.Nothing!.WithoutSongs);
    }

    [Fact]
    [Trait("Verifies", "PATCH-001")]
    [Trait("Verifies", "PATCH-007")]
    public async Task AnUpdateWhoseSongsCouldNotBeReadIsNeverTakenForOneWithoutSongs()
    {
        _notices.Insert(0, (370, "1.05.0", new UpdateNotice(new DateOnly(2027, 1, 27), [], 0, ["1) Title : Skyfall"])));

        await GatherAsync();

        var shown = await Shown();
        Assert.Null(shown.Gathering!.Nothing);
        Assert.Contains(new NoticeUnread("1) Title : Skyfall"), shown.Plan!.Loose);
    }

    [Fact]
    [Trait("Verifies", "PATCH-002")]
    public async Task AStepThatFailsStopsThereWithItsReasonAndCanBePressedAgain()
    {
        GivenANotice(370, "1.05.0", "Skyfall");
        _piuGame.Setup(p => p.GetKoreanNames(MixEnum.Phoenix2, It.IsAny<IReadOnlyCollection<string>>(), It.IsAny<CancellationToken>())).ThrowsAsync(new HttpRequestException("PIUGAME didn't answer in time"));

        await Assert.ThrowsAsync<HttpRequestException>(GatherAsync);

        var stopped = (await Shown()).Gathering!;
        Assert.Equal((PatchStep.Boards, "PIUGAME didn't answer in time", true), (stopped.Step, stopped.StoppedBy, stopped.IsOver));
        Assert.NotNull(stopped.Videos);
        Assert.Equal("Boards failed", _said[^1]);
        _hold.Verify(h => h.Dispose(), Times.Once);

        _piuGame.Setup(p => p.GetKoreanNames(MixEnum.Phoenix2, It.IsAny<IReadOnlyCollection<string>>(), It.IsAny<CancellationToken>())).ReturnsAsync(new Dictionary<string, string> { ["board"] = "스카이폴" });
        await GatherAsync();
        Assert.Equal("스카이폴", (await Shown()).Plan!.Songs[0].KoreanName);
    }

    [Fact]
    [Trait("Verifies", "PATCH-008")]
    public async Task WhatWasGatheredStaysWhileItIsGatheredAgainAlsoWhenThatFails()
    {
        GivenANotice(370, "1.05.0", "Skyfall");
        await GatherAsync();
        _youTube.Setup(y => y.GetVideos(It.IsAny<DateTimeOffset>(), It.IsAny<CancellationToken>())).ThrowsAsync(new HttpRequestException("YouTube answered 403, quotaExceeded."));

        await Assert.ThrowsAsync<HttpRequestException>(GatherAsync);

        Assert.NotNull((await Shown()).Plan);
    }

    [Fact]
    [Trait("Verifies", "PATCH-008")]
    public async Task OnceTheUpdateIsInNothingOfTheGatheringIsShown()
    {
        GivenANotice(370, "1.05.0", "Skyfall");
        await GatherAsync();

        GivenTheCatalogHas("1.05.0", new DateOnly(2027, 1, 27));

        var shown = await Shown();
        Assert.Equal(("1.05.0", null, null), (shown.LastIn!.Version, shown.Gathering, shown.Plan));
    }

    [Fact]
    [Trait("Verifies", "PATCH-002")]
    public async Task ASecondPressWhileOneRunsDoesNothing()
    {
        GivenANotice(370, "1.05.0", "Skyfall");
        var boards = new TaskCompletionSource<IReadOnlyList<OfficialBoard>>();
        _piuGame.Setup(p => p.GetBoards(MixEnum.Phoenix2, It.IsAny<CancellationToken>())).Returns(boards.Task);

        var first = GatherAsync();
        var inTheMiddle = (await Shown()).Gathering!;
        await GatherAsync();

        Assert.Equal((PatchStep.Boards, false, "1.05.0"), (inTheMiddle.Step, inTheMiddle.IsOver, inTheMiddle.Notice!.Version));
        Assert.Equal(inTheMiddle, (await Shown()).Gathering);
        boards.SetResult([]);
        await first;
        _piuGame.Verify(p => p.GetNotices(MixEnum.Phoenix2, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "PATCH-005")]
    public async Task NothingIsReadWhileTheWeeklyImportRuns()
    {
        _piuGame.Setup(p => p.TryKeepTheImportOut()).Returns((IDisposable?)null);

        await Assert.ThrowsAsync<InvalidOperationException>(GatherAsync);

        Assert.Equal("The weekly import is reading PIUGAME’s boards. Look again once it has finished.", (await Shown()).Gathering!.StoppedBy);
        _piuGame.Verify(p => p.GetNotices(It.IsAny<MixEnum>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "PATCH-001")]
    public async Task WithoutAKeyNothingIsAsked()
    {
        _youTube.SetupGet(y => y.HasKey).Returns(false);

        await Assert.ThrowsAsync<InvalidOperationException>(GatherAsync);

        _piuGame.Verify(p => p.TryKeepTheImportOut(), Times.Never);
    }
}
