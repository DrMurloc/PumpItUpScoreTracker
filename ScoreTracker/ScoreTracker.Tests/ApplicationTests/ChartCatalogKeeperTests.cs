using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using ScoreTracker.Catalog.Infrastructure;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Tests.TestData;
using ScoreTracker.Tests.TestHelpers;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class ChartCatalogKeeperTests
{
    private static readonly DateTimeOffset Morning = new(2027, 1, 1, 9, 0, 0, TimeSpan.Zero);
    private static readonly Guid Slam = Guid.NewGuid();

    private readonly Mock<IDateTimeOffsetAccessor> _clock = FakeDateTime.At(Morning);
    private readonly ChartCatalogKeeper _keeper;
    private readonly List<TaskCompletionSource<ChartCatalog>> _reads = [];

    public ChartCatalogKeeperTests()
    {
        _keeper = new ChartCatalogKeeper(() =>
        {
            var held = new TaskCompletionSource<ChartCatalog>();
            _reads.Add(held);
            return held.Task;
        }, _clock.Object, NullLogger<ChartCatalogKeeper>.Instance);
    }

    [Fact]
    [Trait("Verifies", "CATALOG-012")]
    public async Task HoweverManyAskTheresOneReadAndEverybodyWaitsForIt()
    {
        var waiting = Enumerable.Range(0, 50).Select(_ => Ask()).ToArray();

        Assert.Single(_reads);
        Assert.All(waiting, each => Assert.False(each.IsCompleted));

        var catalog = ACatalog();
        await Ends(_reads[0], catalog);
        Assert.All(await Task.WhenAll(waiting), each => Assert.Same(catalog, each));
        Assert.Same(catalog, await Ask());
        Assert.Single(_reads);
    }

    [Fact]
    [Trait("Verifies", "CATALOG-012")]
    public async Task WhoeverLeavesStopsWaitingAndTakesTheReadFromNobody()
    {
        using var leaving = new CancellationTokenSource();
        var first = _keeper.Get(leaving.Token);
        var second = Ask();

        await leaving.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => first);
        Assert.False(second.IsCompleted);
        var catalog = ACatalog();
        await Ends(_reads.Single(), catalog);
        Assert.Same(catalog, await second);
    }

    [Fact]
    [Trait("Verifies", "CATALOG-012")]
    public async Task ThePageThatStartedTheReadMayHangAndNobodyWaitsForIt()
    {
        var own = SynchronizationContext.Current;
        SynchronizationContext.SetSynchronizationContext(new NeverGetsToIt());
        _ = Ask();
        SynchronizationContext.SetSynchronizationContext(own);

        var catalog = ACatalog();
        await Ends(_reads.Single(), catalog);

        Assert.Same(catalog, await Ask());
    }

    [Fact]
    [Trait("Verifies", "CATALOG-012")]
    public async Task AReadThatFailedIsntKeptAndTheNextWhoAsksTriesAgain()
    {
        var waiting = new[] { Ask(), Ask() };
        await Fails(_reads[0]);
        foreach (var each in waiting) await Assert.ThrowsAsync<TimeoutException>(() => each);

        var next = Ask();

        var catalog = ACatalog();
        await Ends(_reads[1], catalog);
        Assert.Same(catalog, await next);
        Assert.Equal(2, _reads.Count);
    }

    [Fact]
    [Trait("Verifies", "CATALOG-012")]
    public async Task ACopyThatsADayOldAnswersUntilTheNewOneIsWhole()
    {
        var old = await Kept();
        _clock.SetupGet(c => c.Now).Returns(Morning.AddDays(1).AddTicks(-1));
        Assert.Same(old, await Ask());
        Assert.Single(_reads);

        _clock.SetupGet(c => c.Now).Returns(Morning.AddDays(1));
        Assert.Same(old, await Ask());
        Assert.Same(old, await Ask());
        Assert.Equal(2, _reads.Count);

        await Fails(_reads[1]);
        Assert.Same(old, await Ask());
        Assert.Equal(3, _reads.Count);

        var made = ACatalog();
        await Ends(_reads[2], made);
        Assert.Same(made, await Ask());
        Assert.Equal(3, _reads.Count);
    }

    [Fact]
    [Trait("Verifies", "CATALOG-013")]
    public async Task OnceItsForgottenEverybodyWaitsForTheNewOne()
    {
        await Kept();
        _clock.SetupGet(c => c.Now).Returns(Morning.AddDays(1));
        await Ask();

        _keeper.Forget();

        var waiting = new[] { Ask(), Ask() };
        Assert.Equal(3, _reads.Count);
        await Ends(_reads[1], ACatalog());
        Assert.All(waiting, each => Assert.False(each.IsCompleted));
        var made = ACatalog();
        await Ends(_reads[2], made);
        Assert.All(await Task.WhenAll(waiting), each => Assert.Same(made, each));
    }

    [Theory]
    [Trait("Verifies", "CATALOG-013")]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ForgettingDuringAReadGivesThatReadToNobodyWhoAsksAfterIt(bool theForgottenOneEndsFirst)
    {
        var before = Ask();

        _keeper.Forget();

        var after = Ask();
        Assert.Equal(2, _reads.Count);
        var (forgotten, made) = (ACatalog(), ACatalog());
        if (theForgottenOneEndsFirst)
        {
            await Ends(_reads[0], forgotten);
            Assert.False(after.IsCompleted);
            Assert.False(Ask().IsCompleted);
            await Ends(_reads[1], made);
        }
        else
        {
            await Ends(_reads[1], made);
            await Ends(_reads[0], forgotten);
        }

        Assert.Same(forgotten, await before);
        Assert.Same(made, await after);
        Assert.Same(made, await Ask());
        Assert.Equal(2, _reads.Count);
    }

    [Fact]
    [Trait("Verifies", "CATALOG-012")]
    public async Task ANoteCountLearnedShowsAtOnceWithoutANewRead()
    {
        var old = await Kept();

        _keeper.Learn(MixEnum.Phoenix, Slam, 712);
        _keeper.Learn(MixEnum.XX, Slam, 999);

        Assert.Equal(712, NoteCountIn(await Ask()));
        Assert.Null(NoteCountIn(old));
        Assert.Single(_reads);
    }

    [Theory]
    [Trait("Verifies", "CATALOG-012")]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ANoteCountLearnedDuringAReadIsInWhatItReads(bool anOldOneAnswersMeanwhile)
    {
        if (anOldOneAnswersMeanwhile)
        {
            await Kept();
            _clock.SetupGet(c => c.Now).Returns(Morning.AddDays(1));
        }

        var asked = Ask();
        _keeper.Learn(MixEnum.Phoenix, Slam, 711);
        _keeper.Learn(MixEnum.Phoenix, Slam, 712);
        if (anOldOneAnswersMeanwhile) Assert.Equal(712, NoteCountIn(await Ask()));
        await Ends(_reads[^1], ACatalog());

        await asked;
        Assert.Equal(712, NoteCountIn(await Ask()));
        Assert.Equal(anOldOneAnswersMeanwhile ? 2 : 1, _reads.Count);
    }

    private static Task Ends(TaskCompletionSource<ChartCatalog> read, ChartCatalog catalog)
    {
        return Task.Run(() => read.SetResult(catalog));
    }

    private static Task Fails(TaskCompletionSource<ChartCatalog> read)
    {
        return Task.Run(() => read.SetException(new TimeoutException()));
    }

    private async Task<ChartCatalog> Kept()
    {
        var asked = Ask();
        await Ends(_reads.Single(), ACatalog());
        return await asked;
    }

    private Task<ChartCatalog> Ask()
    {
        return _keeper.Get(CancellationToken.None);
    }

    private static ChartCatalog ACatalog()
    {
        return Catalogs.Of(new ChartBuilder().WithId(Slam).WithMix(MixEnum.Phoenix));
    }

    private static int? NoteCountIn(ChartCatalog catalog)
    {
        return catalog.In(MixEnum.Phoenix)[Slam].NoteCount;
    }

    private sealed class NeverGetsToIt : SynchronizationContext
    {
        public override void Post(SendOrPostCallback d, object? state)
        {
        }
    }
}
