using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MassTransit;
using Microsoft.Extensions.Caching.Memory;
using Moq;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Recaps.Application;
using ScoreTracker.Recaps.Contracts;
using ScoreTracker.Recaps.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Tests.TestData;
using ScoreTracker.Tests.TestHelpers;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class InPlaceOfARecapTests : RecapSagaTestBase
{
    private static readonly DateTimeOffset February = new(2027, 2, 6, 20, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset In2023 = new(2023, 5, 1, 0, 0, 0, TimeSpan.Zero);
    private static readonly Guid Somebody = Guid.NewGuid();

    private readonly Chart _easier = new ChartBuilder().WithSongName("Slam").WithLevel(18).Build();

    public InPlaceOfARecapTests()
    {
        _charts.Setup(c => c.GetCharts(It.IsAny<MixEnum>(), null, null, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => new[] { _chart, _easier });
    }

    private async Task<InPlaceOfARecap?> Open()
    {
        var users = new Mock<IUserReader>();
        users.Setup(u => u.GetUser(Somebody, It.IsAny<CancellationToken>())).ReturnsAsync(new UserBuilder().WithId(Somebody).Build());
        var signedIn = Mock.Of<ICurrentUserAccessor>(c => c.IsLoggedIn && c.User == new UserBuilder().WithId(Somebody).Build());
        var seen = await new GetRecapHandler(users.Object, Mock.Of<IPlayerVisibilityReader>(), Mock.Of<ICommunityReader>(), NoBoard.Reader, signedIn,
                _recaps.Object,
                new EverybodysSummaries(_recaps.Object, new MemoryCache(new MemoryCacheOptions())),
                new WhatToShowInstead(Reader(), _recaps.Object, _clock.Object), Mock.Of<IBus>(), _clock.Object)
            .Handle(new GetRecapQuery("2026", Somebody), CancellationToken.None);
        Assert.True(seen!.IsYours);
        return seen.InItsPlace;
    }

    private void GivenARecord(MixEnum mix, Chart chart, int? score, DateTimeOffset? at = null)
    {
        _records.Add(new KeptRecord(Somebody, mix, chart.Id, score, null, false, at ?? In2023));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(12)]
    [Trait("Verifies", "Y26OTHER-013")]
    public async Task WithoutOnePassedChartThereIsNothingOnRecord(int fails)
    {
        for (var i = 0; i < fails; i++) _plays.Add(new PlayBuilder().By(Somebody).On(_chart).At(Played.AddMinutes(3 * i)).Broken());
        _recaps.Setup(r => r.GetShared("2026", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new RecapShared(720) { UsualImport = new UsualImport(89, 72, 15) });

        Assert.Equal(new InPlaceOfARecap.NothingOnRecord(new UsualImport(89, 72, 15)), await Open());
    }

    [Fact]
    [Trait("Verifies", "DECK-004")]
    [Trait("Verifies", "Y26OTHER-013")]
    public async Task AnAccountWithMorePlaysThanAnybodyMakesFindsTheSamePageAndNothingOfItIsRead()
    {
        _plays.Add(new PlayBuilder().By(Somebody).On(_chart).At(Played));
        _playsOnRecord[Somebody] = 20_001;

        Assert.Equal(new InPlaceOfARecap.NothingOnRecord(null), await Open());

        VerifyRead(Somebody, Times.Never());
    }

    [Fact]
    [Trait("Verifies", "Y26OTHER-013")]
    public async Task BeforeTheFirstRunNobodyKnowsWhatAnImportUsuallyBrings()
    {
        Assert.Equal(new InPlaceOfARecap.NothingOnRecord(null), await Open());
    }

    [Fact]
    [Trait("Verifies", "Y26OTHER-014")]
    public async Task WithoutAScoreThisYearItIsWhatTheyLeftOnPhoenixAndTheHardestOfIt()
    {
        GivenARecord(MixEnum.Phoenix, _chart, 960_200);
        GivenARecord(MixEnum.Phoenix, _easier, 1_000_000);
        GivenARecord(MixEnum.XX, _easier, null);

        Assert.Equal(new InPlaceOfARecap.NothingThisYear(2, 1, new ScoreOnAMix(MixEnum.Phoenix, _chart.Id, 960_200)), await Open());
    }

    [Fact]
    [Trait("Verifies", "Y26OTHER-014")]
    public async Task WithNothingOnPhoenixTheyReadNoNumbers()
    {
        GivenARecord(MixEnum.XX, _chart, null);

        Assert.Equal(new InPlaceOfARecap.NothingThisYear(0, 0, null), await Open());
    }

    [Theory]
    [InlineData(MixEnum.Phoenix2)]
    [InlineData(MixEnum.Phoenix)]
    [InlineData(MixEnum.Rise)]
    [Trait("Verifies", "Y26OTHER-016")]
    public async Task WhoeverHasTheScoresAndNoRecapYetIsToldItIsOnItsWay(MixEnum mix)
    {
        _plays.Add(new PlayBuilder().By(Somebody).Playing(mix).On(_chart).At(Played));

        Assert.Equal(new InPlaceOfARecap.OnItsWay(), await Open());
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(120)]
    [Trait("Verifies", "Y26OTHER-015")]
    public async Task OnceItIsFinalEverybodyWithoutOneIsTooLateAndToldHowManyPlaysOf2026Stay(int plays)
    {
        _clock.SetupGet(c => c.Now).Returns(February);
        for (var i = 0; i < plays; i++)
            _plays.Add(new PlayBuilder().By(Somebody).Playing(i % 3 == 0 ? MixEnum.Phoenix : MixEnum.Phoenix2).On(_chart).At(Played.AddMinutes(3 * i)));
        _plays.Add(new PlayBuilder().By(Somebody).On(_chart).At(RecapEditions.Year2026.Until.AddDays(3)));
        GivenARecord(MixEnum.Phoenix, _chart, 960_200);

        Assert.Equal(new InPlaceOfARecap.TooLate(plays), await Open());
    }
}
