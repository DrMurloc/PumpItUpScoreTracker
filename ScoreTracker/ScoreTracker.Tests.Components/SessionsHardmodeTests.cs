using Bunit;
using Microsoft.AspNetCore.Components.Web;
using Moq;
using ScoreTracker.Domain.Models;
using ScoreTracker.Leaderboards.Contracts;
using ScoreTracker.Leaderboards.Contracts.Queries;
using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.PlayerProgress.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Web.Components.SessionsPage;
using Xunit;
using static ScoreTracker.Tests.Components.SkylineNights;
using ChartType = ScoreTracker.SharedKernel.Enums.ChartType;

namespace ScoreTracker.Tests.Components;

public sealed class SessionsHardmodeTests : LiveSessionsTestBase
{
    private const string TheOffer = "The same formula, priced over the charts almost nobody holds in a top 50. The list is new every Sunday.";
    private const string ItIsOff = "It’s off for you, so it stays out of your sessions and Discord cards.";

    private HardmodeStandingRecord _standing = new(10_559.79, 41, 68, 400, 810);

    public SessionsHardmodeTests() => Answer<GetHardmodeStandingQuery, HardmodeStandingRecord>(_ => _standing);

    private static string[] Cards(IRenderedFragment page) => page.FindAll(".sn-built > .piu-built .name").Select(name => name.TextContent.Trim()).ToArray();

    private static string[] Marks(IRenderedFragment page) => page.FindAll(".sn-plays .piu-earned .mark").Select(mark => mark.GetAttribute("aria-label") ?? "").ToArray();

    private static string[] Offers(IRenderedFragment page) => page.FindAll("[data-sn-offer] .text > p").Select(words => words.TextContent).ToArray();

    private void ANightThatMovedHardmode()
    {
        Nights.Night(At(6, 1), [.. Nights.New(ChartType.Single, 20, 5), .. Nights.New(ChartType.Double, 20, 5)]);
        var chart = Chart(ChartType.Single, 19, "INFINITY");
        var night = Nights.Night(At(6, 9), New(chart), New(Nights.Chart(ChartType.Single, 18)));
        Nights.Moved(night, MilestoneKind.HardmodePumbilityGain, 14_300, 14_641, "68|400");
        Nights.Moved(night, MilestoneKind.HardmodeSinglesPumbilityGain, 9_000, 9_341);
        Nights.Earned(chart, HighlightFlags.HardmodeTop50, new HighlightDetail(HardmodeRank: 12, HardmodeGain: 341));
    }

    private void PutAway() => Settings["Sessions__HardmodeBannerDismissed"] = "true";

    private void TurnedOn() => Settings[HardmodeOptIn.SettingKey] = "true";

    [Theory]
    [Trait("Verifies", "BUILTON-020")]
    [Trait("Verifies", "SESSION-020")]
    [Trait("Verifies", "HARDMODE-015")]
    [InlineData(true)]
    [InlineData(false)]
    public void WhoeverLooksThePlayersOwnSwitchDecidesWhetherAnythingSpeaksOfHardmode(bool isYours)
    {
        ANightThatMovedHardmode();
        PutAway();
        var off = Live(isYours);

        Assert.DoesNotContain("Hardmode", off.Markup, StringComparison.OrdinalIgnoreCase);

        TurnedOn();
        var on = Live(isYours);

        Assert.Equal("[P.B] GOLD Hardmode", Cards(on)[0]);
        Assert.Equal(2, Marks(on).Count(mark => mark.Contains("Hardmode", StringComparison.Ordinal)));
        Assert.Contains("Hardmode +341", on.Find(".sn-every").TextContent, StringComparison.Ordinal);
    }

    [Fact]
    [Trait("Verifies", "BUILTON-020")]
    public void AnotherMixHasNothingOfHardmodeWhateverTheSwitchSays()
    {
        Nights = new SkylineNights(MixEnum.Rise);
        ANightThatMovedHardmode();
        TurnedOn();

        Assert.DoesNotContain("Hardmode", Live().Markup, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    [Trait("Verifies", "HARDMODE-016")]
    [Trait("Verifies", "SESSION-021")]
    public void ThePlayerIsOfferedItUnderWhatTheSessionBuiltOnWithWhereTheyStand()
    {
        ANightThatMovedHardmode();

        var page = Live();

        Assert.Equal("Hardmode: PUMBILITY on the charts nobody plays", page.Find("[data-sn-offer] b").TextContent);
        Assert.Equal([$"{TheOffer} You stand at 10,560, 68th of 400. {ItIsOff}"], Offers(page));
        Assert.Equal("/Pumbility/Hardmode", page.Find("[data-sn-offer] a").GetAttribute("href"));
        Assert.Equal(["What it built on", "", "Plays"], page.Find("[data-sn-offer]").ParentElement!.Children.SkipWhile(part => part.GetAttribute("aria-label") != "What it built on").Take(3).Select(part => part.GetAttribute("aria-label") ?? ""));
    }

    [Theory]
    [Trait("Verifies", "HARDMODE-016")]
    [InlineData(0, null, $"{TheOffer} {ItIsOff}")]
    [InlineData(3_412.75, null, $"{TheOffer} You stand at 3,413. {ItIsOff}")]
    [InlineData(3_412.75, 57, $"{TheOffer} You stand at 3,413, 57th of 240. {ItIsOff}")]
    public void WithoutAScoreOrAPlaceItSaysNothingOfThem(double total, int? place, string says)
    {
        ANightThatMovedHardmode();
        _standing = new HardmodeStandingRecord(total, 18, place, 240, 810);

        Assert.Equal([says], Offers(Live()));
    }

    [Fact]
    [Trait("Verifies", "HARDMODE-016")]
    public void OnceTheLeaderboardsAreThereThePlaceIsTheOneOnThePlayersOwnBoard()
    {
        ANightThatMovedHardmode();
        Toggles.Set(FeatureToggle.Leaderboards, FeatureState.Live);
        Answer<GetLeaderboardQuery, LeaderboardPage>(_ => HardmodeBoardPage.Of(LeaderboardKind.Hardmode, 57, 240, new PlayerFigures { Hardmode = 3_412.75, HardmodeHeld = 18 }));

        Assert.Equal([$"{TheOffer} You stand at 3,413, 57th of 240. {ItIsOff}"], Offers(Live()));
        Mediator.Verify(m => m.Send(It.IsAny<GetHardmodeStandingQuery>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "HARDMODE-016")]
    [Trait("Verifies", "SESSION-021")]
    public void NobodyIsOfferedItWhoIsSomebodyElseOrHasItOnOrPutItAwayOrLooksAtAnotherMix()
    {
        ANightThatMovedHardmode();
        Assert.Empty(Offers(Live(isYours: false)));

        PutAway();
        Assert.Empty(Offers(Live()));

        Settings.Clear();
        TurnedOn();
        Assert.Empty(Offers(Live()));

        Settings.Clear();
        Nights = new SkylineNights(MixEnum.Phoenix);
        Nights.Night(At(6, 1), Passes(3));
        Assert.Empty(Offers(Live()));
        Mediator.Verify(m => m.Send(It.IsAny<GetHardmodeStandingQuery>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "HARDMODE-016")]
    public async Task PuttingItAwayIsKeptOnTheAccount()
    {
        ANightThatMovedHardmode();
        var page = Live();

        await page.Find("[data-sn-offer] button[data-remove]").ClickAsync(new MouseEventArgs());

        UiSettings.Verify(s => s.SetSetting("Sessions__HardmodeBannerDismissed", "true", It.IsAny<CancellationToken>()), Times.Once);
    }
}
