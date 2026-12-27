using System.Globalization;
using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using ScoreTracker.Components;
using ScoreTracker.Storybook;
using ScoreTracker.Web;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class MonthDeckTests : ComponentTestBase
{
    private readonly CultureInfo _language = CultureInfo.CurrentUICulture;

    public MonthDeckTests()
    {
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("en-US");
        Services.AddSingleton<IStringLocalizer>(new StringLocalizer<App>(new ResourceManagerStringLocalizerFactory(Options.Create(new LocalizationOptions { ResourcesPath = "Resources" }), NullLoggerFactory.Instance)));
        this.RenderInteractive();
    }

    [Theory]
    [InlineData(Size.Medium, "You#6")]
    [InlineData(Size.Large, "You#6 of 164")]
    public void EachKeyHasYourPlaceAndWhoLeads(Size size, string yours)
    {
        var deck = Deck(size, SampleOpenBoard.Month);

        Assert.Equal(["Combined", "Singles", "Doubles", "Co-op"], deck.FindAll(".key > b").Select(name => name.TextContent));
        Assert.Equal((yours, "–"), (deck.FindAll(".mine")[0].TextContent, deck.FindAll(".mine")[3].TextContent));
        Assert.Equal(["1ZEROMISS", "1TWISTR", "1ZEROMISS", "1Luzia"], deck.FindAll(".led").Select(leader => leader.TextContent));
        Assert.Equal(["Combined, you’re #6 of 164, ZEROMISS leads", "Singles, you’re #12 of 117, TWISTR leads", "Doubles, you’re #27 of 91, ZEROMISS leads", "Co-op, 14 players, Luzia leads"],
            deck.FindAll(".key > .piu-hide").Select(aloud => aloud.TextContent));
    }

    [Fact]
    public void SomebodySignedOutHasNoPlaceAndABoardWithoutPlayersSaysSo()
    {
        var deck = RenderComponent<MonthDeck>(p => p.Add(d => d.Deck, "month").Add(d => d.Boards, [new MonthKey("coop", "Co-op")]).Add(d => d.SignedOut, true));

        Assert.Equal(("", "Nobody yet"), (deck.Find(".mine").TextContent, deck.Find(".led").TextContent));
    }

    [Fact]
    public async Task OneKeyIsOpenAndTakesTheKeyboardAndThePageHearsOfTheNext()
    {
        var heard = "";
        var deck = RenderComponent<MonthDeck>(p => p.Add(d => d.Deck, "month").Add(d => d.Boards, SampleOpenBoard.Month).Add(d => d.Open, "singles").Add(d => d.OpenChanged, open => heard = open));
        Assert.Equal("singles", Assert.Single(deck.FindAll("[aria-selected=true][tabindex='0']")).GetAttribute("data-key"));
        Assert.Equal(3, deck.FindAll("[aria-selected=false][tabindex='-1']").Count);

        await deck.Find(".piu-monthdeck").TriggerEventAsync("onchartopened", new ChartOpenedEventArgs { Open = "coop", Number = 1 });

        Assert.Equal(("coop", "1"), (heard, deck.Find(".piu-monthdeck").GetAttribute("data-heard")));
    }

    [Theory]
    [InlineData("ja-JP", Size.Medium, "6\u4f4d")]
    [InlineData("ko-KR", Size.Large, "<em>\ub098 164\uba85 \uc911</em>6\uc704")]
    [InlineData("fr-FR", Size.Large, "<em>Vous</em>#6<small> sur 164</small>")]
    public void TheWordsAroundThePlaceStandWhereTheLanguageHasThem(string language, Size size, string yours)
    {
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(language);

        Assert.Equal(yours, Deck(size, SampleOpenBoard.Month).Find(".mine").InnerHtml);
    }

    protected override void Dispose(bool disposing)
    {
        CultureInfo.CurrentUICulture = _language;
        base.Dispose(disposing);
    }

    private IRenderedComponent<MonthDeck> Deck(Size size, IReadOnlyList<MonthKey> boards) => RenderComponent<MonthDeck>(p => p.Add(d => d.Deck, "month").Add(d => d.Boards, boards).Add(d => d.Size, size));
}
