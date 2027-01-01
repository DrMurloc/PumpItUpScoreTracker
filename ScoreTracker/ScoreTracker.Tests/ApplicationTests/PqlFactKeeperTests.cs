using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using ScoreTracker.Catalog.Application;
using ScoreTracker.Catalog.Domain.Pql;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Tests.TestData;
using ScoreTracker.Tests.TestHelpers;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class PqlFactKeeperTests : FilterHandlerTestBase
{
    private static readonly MixEnum[] EveryMix = Enum.GetValues<MixEnum>();
    private static readonly MixEnum[] TwoMixes = [MixEnum.Phoenix2, MixEnum.XX];

    private readonly MemoryCache _cache = new(new MemoryCacheOptions());
    private readonly PqlFactKeeper _keeper;
    private readonly List<(ChartCatalog Catalog, TaskCompletionSource<PqlSheet> Facts)> _laidOut = [];
    private readonly Chart _odin = AChart("Odin", 22);

    public PqlFactKeeperTests()
    {
        _keeper = new PqlFactKeeper(catalog =>
        {
            _laidOut.Add((catalog, new TaskCompletionSource<PqlSheet>()));
            return _laidOut[^1].Facts.Task;
        }, _cache, Clock.Object, NullLogger<PqlFactKeeper>.Instance);
    }

    [Fact]
    [Trait("Verifies", "PQL-015")]
    public async Task HoweverManyAskTheMixesAreLaidOutOnceAndEverybodyWaitsForThat()
    {
        var catalog = Catalogs.Of(_odin);
        var all = Enumerable.Range(0, 10)
            .Select(i => _keeper.Get(catalog, i % 2 == 0 ? EveryMix : TwoMixes, CancellationToken.None)).ToArray();

        Assert.Single(_laidOut);
        Assert.DoesNotContain(all, asked => asked.IsCompleted);

        await FinishAsync(0);
        Assert.All(await Task.WhenAll(all), mixes => Assert.Equal(1, mixes.All.Count));
        Assert.True(_keeper.Get(catalog, TwoMixes, CancellationToken.None).IsCompletedSuccessfully);
        Assert.Single(_laidOut);
    }

    [Fact]
    [Trait("Verifies", "PQL-015")]
    public async Task WhoeverAskedFirstMayLeaveAndTheOthersStillGetTheirAnswer()
    {
        var catalog = Catalogs.Of(_odin);
        using var first = new CancellationTokenSource();
        var left = _keeper.Get(catalog, EveryMix, first.Token);
        var stayed = _keeper.Get(catalog, EveryMix, CancellationToken.None);

        await first.CancelAsync();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => left);
        Assert.False(stayed.IsCompleted);

        await FinishAsync(0);
        Assert.Equal(1, (await stayed).All.Count);
        Assert.Single(_laidOut);
    }

    [Fact]
    [Trait("Verifies", "PQL-015")]
    public async Task WhatFailedIsToldToEverybodyWhoWaitedAndNotKept()
    {
        var catalog = Catalogs.Of(_odin);
        var waited = new[] { EveryMix, TwoMixes }
            .Select(mixes => _keeper.Get(catalog, mixes, CancellationToken.None)).ToArray();

        _laidOut[0].Facts.SetException(new TimeoutException());
        foreach (var asked in waited) await Assert.ThrowsAsync<TimeoutException>(() => asked);

        var again = _keeper.Get(catalog, EveryMix, CancellationToken.None);
        Assert.Equal(2, _laidOut.Count);
        await FinishAsync(1);
        Assert.Equal(1, (await again).All.Count);
    }

    [Fact]
    [Trait("Verifies", "PQL-015")]
    public async Task ANoteCountLearnedMeanwhileIsInTheAnswerOfWhoeverAskedAfterwards()
    {
        var before = Catalogs.Of(_odin);
        var early = _keeper.Get(before, EveryMix, CancellationToken.None);
        var after = before.With(_odin with { NoteCount = 1234 });
        var late = _keeper.Get(after, EveryMix, CancellationToken.None);
        Assert.Single(_laidOut);

        await FinishAsync(0);

        Assert.Null((await early).Charts.Single().Chart.NoteCount);
        Assert.Equal(1234, (await late).Charts.Single().Chart.NoteCount);
        Assert.Equal(1, (await late).Column(PqlFields.NoteCount).Known.Count);
        Assert.Same(await _keeper.Get(after, EveryMix, CancellationToken.None),
            await _keeper.Get(after, EveryMix, CancellationToken.None));
        Assert.Single(_laidOut);
    }

    [Fact]
    [Trait("Verifies", "PQL-015")]
    public async Task ACatalogReadAnewIsLaidOutAnewAndTheOldOneIsNeverKeptInItsPlace()
    {
        var (before, after) = (Catalogs.Of(_odin), Catalogs.Of(_odin with { Level = 23 }));
        var old = _keeper.Get(before, EveryMix, CancellationToken.None);
        var now = _keeper.Get(after, EveryMix, CancellationToken.None);
        Assert.Equal([before, after], _laidOut.Select(each => each.Catalog));

        await FinishAsync(1);
        await FinishAsync(0);

        Assert.Equal(22, (int)(await old).Charts.Single().Chart.Level);
        Assert.Equal(23, (int)(await now).Charts.Single().Chart.Level);
        Assert.Equal(23, (int)(await _keeper.Get(after, EveryMix, CancellationToken.None)).Charts.Single().Chart.Level);
        Assert.Equal(2, _laidOut.Count);
    }

    [Fact]
    [Trait("Verifies", "PQL-015")]
    public async Task FactsLaidOutWhileTheRecountComesAreAskedForAgain()
    {
        var recount = new DateTimeOffset(2026, 12, 27, 13, 0, 0, TimeSpan.Zero);
        var catalog = Catalogs.Of(_odin);
        Clock.SetupGet(c => c.Now).Returns(recount.AddSeconds(-1));
        var asked = _keeper.Get(catalog, EveryMix, CancellationToken.None);

        Clock.SetupGet(c => c.Now).Returns(recount.AddSeconds(1));
        await FinishAsync(0);

        Assert.Equal(1, (await asked).All.Count);
        _ = _keeper.Get(catalog, EveryMix, CancellationToken.None);
        Assert.Equal(2, _laidOut.Count);
    }

    private async Task FinishAsync(int which)
    {
        var (catalog, facts) = _laidOut[which];
        facts.SetResult(await Facts().LayOut(catalog, EveryMix, CancellationToken.None));
    }
}
