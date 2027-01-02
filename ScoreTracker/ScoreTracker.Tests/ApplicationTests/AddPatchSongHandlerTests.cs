using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using ScoreTracker.Catalog.Application;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Commands;
using ScoreTracker.Catalog.Contracts.Events;
using ScoreTracker.Catalog.Domain.Patches;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Tests.TestHelpers;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class AddPatchSongHandlerTests
{
    private static readonly UpdateChart CoOp = new(ChartType.CoOp, 2);

    private static readonly PatchSongRecord Waits = new("Undefined", PatchStanding.New, [new PatchChartRecord(new UpdateChart(ChartType.Single, 12), "und1", "refos", null), new PatchChartRecord(CoOp, null, null, null)], [new NotOneVideo(CoOp, [])])
    {
        KoreanName = "언디파인드", Artist = "Palami", Bpm = Bpm.From(180), Type = SongType.Arcade, Length = TimeSpan.FromSeconds(116), Jacket = new Uri("https://piugame.com/undefined.png")
    };

    private readonly PatchDesk _desk = new();
    private readonly PatchesInMemory _kept = new();
    private readonly Mock<ICatalogSongRepository> _songs = new();
    private readonly Mock<IOfficialChannelClient> _youTube = new();
    private readonly Mock<IChartRepository> _charts = new();
    private readonly Mock<IMediator> _mediator = new();
    private readonly List<CatalogSong> _catalog = [];
    private readonly List<AddSongCommand> _added = [];

    public AddPatchSongHandlerTests()
    {
        _charts.Setup(c => c.GetCatalog(It.IsAny<CancellationToken>())).ReturnsAsync(new ChartCatalog([], [new VersionStamp(MixEnum.Phoenix2, "v1.02.0", new DateOnly(2026, 10, 15), 20)]));
        _songs.Setup(s => s.GetAll(It.IsAny<CancellationToken>())).ReturnsAsync(() => new SongCatalog(_catalog.ToArray(), []));
        _mediator.Setup(m => m.Send(It.IsAny<AddSongCommand>(), It.IsAny<CancellationToken>())).ReturnsAsync((IRequest<SongAdded?> add, CancellationToken _) =>
        {
            _added.Add((AddSongCommand)add);
            return new SongAdded(Guid.NewGuid(), true);
        });
        _kept.Keep(new KeptPatch("1.02.0", new DateOnly(2026, 10, 15), [], [new KeptSong(1, Waits, false)]), CancellationToken.None);
    }

    private Task<PatchSongAnswer> AddAsync(PatchSongRecord? shown = null, string video = "", string version = "1.02.0", string name = "")
    {
        var handler = new AddPatchSongHandler(_desk, _youTube.Object, _songs.Object, _kept, new PatchSongWriter(_songs.Object, _charts.Object, _mediator.Object), _charts.Object, _mediator.Object, NullLogger<AddPatchSongHandler>.Instance);
        return handler.Handle(new AddPatchSongCommand(version, shown ?? Waits, new Dictionary<string, string> { ["video of CO-OP x2"] = video, ["name on rise"] = name }), CancellationToken.None);
    }

    private KeptSong Kept => _kept.Patches[0].Songs[0];

    [Fact]
    [Trait("Verifies", "PATCH-010")]
    public async Task ItGoesInAsItWasShownUnderTheVersionTheCatalogHas()
    {
        Assert.True((await AddAsync()).IsIn);

        Assert.Equal(("v1.02.0", new DateOnly(2026, 10, 15), "Undefined", 2, null), (Assert.Single(_added).Version, _added[0].Day!.Value, _added[0].Song.Name.ToString(), _added[0].Song.Charts.Count, _added[0].Song.Charts[1].Video));
        Assert.Equal((true, 1), (Kept.IsIn, Kept.Song.Settled.Count));
        _charts.Verify(charts => charts.ClearCache(), Times.Once);
        _mediator.Verify(m => m.Publish(It.IsAny<PatchGatheringChangedEvent>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "PATCH-010")]
    public async Task AVideoNobodyHasIsNotTaken()
    {
        Assert.Equal(["video of CO-OP x2"], (await AddAsync(video: "nobodys")).Wrong);

        Assert.Empty(_added);
        Assert.False(Kept.IsIn);
    }

    [Fact]
    [Trait("Verifies", "PATCH-009")]
    public async Task WhatWasNotShownIsNeverWritten()
    {
        Assert.Contains("has changed since", (await AddAsync(Waits with { Bpm = Bpm.From(181) })).Why);
        Assert.Contains("has changed since", (await AddAsync(version: "1.01.0")).Why);

        var rise = new CatalogSong(Guid.NewGuid(), "UNDEFINED", "Palami", [new CatalogChart(Guid.NewGuid(), MixEnum.Rise, new UpdateChart(ChartType.Single, 12), false)]);
        _catalog.Add(rise);
        Assert.Contains("has changed since", (await AddAsync()).Why);
        Assert.Empty(_added);
        Assert.Equal((PatchStanding.Joins, rise.Id), (Kept.Song.Standing, Kept.Song.SongId!.Value));

        Assert.True((await AddAsync(Kept.Song)).IsIn);
        Assert.Equal(rise.Id, Assert.Single(_added).Song.Joins);
    }

    [Fact]
    [Trait("Verifies", "PATCH-010")]
    [Trait("Verifies", "PATCH-012")]
    public async Task AnAnswerThatSettlesNothingIsSaidAndNotKept()
    {
        var halfDoubles = new PatchSongRecord("L", PatchStanding.OfRiseMix, [], [new NotOnRise(null, [])]) { HalfDoubles = [] };
        await _kept.Keep(new KeptPatch("1.02.0", new DateOnly(2026, 10, 15), [], [new KeptSong(1, halfDoubles, false)]), CancellationToken.None);
        var single = new CatalogChart(Guid.NewGuid(), MixEnum.Rise, new UpdateChart(ChartType.HalfDouble, 18), false);
        _catalog.Add(new CatalogSong(Guid.NewGuid(), "L (PIU Edit)", "Ice", [single]));

        Assert.Equal(["name on rise"], (await AddAsync(halfDoubles, name: "Somebody")).Wrong);
        Assert.Empty(Kept.Song.Settled);

        Assert.True((await AddAsync(halfDoubles, name: "L (PIU Edit)")).IsIn);
        var ghosts = new[] { (single.Id, 18) };
        _songs.Verify(s => s.AddGhosts(MixEnum.Phoenix2, ghosts, It.IsAny<CancellationToken>()), Times.Once);
        Assert.True(Kept.IsIn);
    }

    [Fact]
    [Trait("Verifies", "PATCH-010")]
    public async Task OneThatGotThereAnotherWayStopsWaiting()
    {
        _catalog.Add(new CatalogSong(Guid.NewGuid(), "Undefined", "Palami", [new CatalogChart(Guid.NewGuid(), MixEnum.Phoenix2, new UpdateChart(ChartType.Single, 12), false) { AddedIn = "1.02.0" }, new CatalogChart(Guid.NewGuid(), MixEnum.Phoenix2, CoOp, false) { AddedIn = "1.02.0" }]));

        Assert.True((await AddAsync()).IsIn);

        Assert.Empty(_added);
        Assert.True(Kept.IsIn);
    }

    [Fact]
    [Trait("Verifies", "PATCH-010")]
    public async Task AFailureIsSaidAndTheSongStaysAsItWas()
    {
        _youTube.Setup(y => y.GetVideo("typed", It.IsAny<CancellationToken>())).ThrowsAsync(new HttpRequestException("YouTube answered 403, quotaExceeded."));
        Assert.Equal("YouTube answered 403, quotaExceeded.", (await AddAsync(video: "typed")).Why);

        _mediator.Setup(m => m.Send(It.IsAny<AddSongCommand>(), It.IsAny<CancellationToken>())).ThrowsAsync(new InvalidOperationException("outer", new InvalidOperationException("No room for it.")));
        Assert.Equal("No room for it.", (await AddAsync()).Why);

        Assert.Equal((false, PatchJson.Write(Waits)), (Kept.IsIn, PatchJson.Write(Kept.Song)));
    }

    [Fact]
    [Trait("Verifies", "PATCH-009")]
    public async Task ItWaitsWhileAnUpdateComesIn()
    {
        using (_desk.TryBegin(DateTimeOffset.UnixEpoch, "1.05.0")) Assert.StartsWith("Something is going in right now. Press again once it’s done.", (await AddAsync()).Why);

        Assert.Empty(_added);
        Assert.True((await AddAsync()).IsIn);
    }
}
