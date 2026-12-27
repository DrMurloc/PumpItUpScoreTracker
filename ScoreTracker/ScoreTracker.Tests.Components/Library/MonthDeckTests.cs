using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Moq;
using ScoreTracker.Components;
using ScoreTracker.Storybook;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class MonthDeckTests : ComponentTestBase
{
    private readonly Dictionary<string, string> _words = [];

    public MonthDeckTests()
    {
        var language = new Mock<IStringLocalizer>();
        language.Setup(l => l[It.IsAny<string>()]).Returns((string key) => new LocalizedString(key, key));
        language.Setup(l => l[It.IsAny<string>(), It.IsAny<object[]>()]).Returns((string key, object[] with) => new LocalizedString(key, string.Format(_words.GetValueOrDefault(key, key), with)));
        Services.AddSingleton(language.Object);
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
        Assert.Equal(["Combined, you’re #6 of 164, ZEROMISS leads", "Singles, you’re #12 of 117, TWISTR leads", "Doubles, you’re #27 of 91, ZEROMISS leads", "Co-op, Leaderboards: 14 players, Luzia leads"],
            deck.FindAll(".key > .piu-hide").Select(aloud => aloud.TextContent));
    }

    [Fact]
    public void SomebodySignedOutHasNoPlaceAndABoardWithoutPlayersSaysSo()
    {
        var deck = RenderComponent<MonthDeck>(p => p.Add(d => d.Deck, "month").Add(d => d.Boards, [new MonthKey("coop", "Co-op")]).Add(d => d.SignedOut, true));

        Assert.Equal(("", "Weekly Charts: Nobody yet"), (deck.Find(".mine").TextContent, deck.Find(".led").TextContent));
    }

    [Fact]
    [Trait("Verifies", "WEEKPAGE-012")]
    public void WithAGroupPickedEachKeySaysItForTheGroupAndNamesNobodyElse()
    {
        var deck = RenderComponent<MonthDeck>(p => p.Add(d => d.Deck, "month").Add(d => d.Boards, SampleOpenBoard.MonthInGroups).Add(d => d.Groups, SampleWeek.EveryoneOrRivals).Add(d => d.Size, Size.Large));

        Assert.Equal(["You#1 of 5", "You#2 of 5", "You#3 of 5", "–"], deck.FindAll(".mine:not([hidden])").Select(yours => yours.TextContent));
        Assert.Equal(["1NIGHTJAR", "1TWISTR", "1TWISTR", "Weekly Charts: Nobody yet"], deck.FindAll(".led:not([hidden])").Select(leader => leader.TextContent));
        Assert.Equal("Combined, you’re #1 of 5, NIGHTJAR leads", deck.Find(".key > .piu-hide:not([hidden])").TextContent);
        Assert.All(deck.FindAll(".led[hidden]"), leader => Assert.Equal("everyone", leader.GetAttribute("data-whose")));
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
    [InlineData("{0}\u4f4d", "{0}\u4f4d", "\u3042\u306a\u305f {0}\u4f4d / {1}", Size.Medium, "6\u4f4d")]
    [InlineData("{0}\u4f4d", "{0}\u4f4d", "\u3042\u306a\u305f {0}\u4f4d / {1}", Size.Large, "<em>\u3042\u306a\u305f</em>6\u4f4d<small> / 164</small>")]
    [InlineData("{0}\uc704", "\ub098 {0}\uc704", "\ub098 {1}\uba85 \uc911 {0}\uc704", Size.Large, "<em>\ub098 164\uba85 \uc911</em>6\uc704")]
    [InlineData("#{0}", "Vous #{0}", "Vous #{0} sur {1}", Size.Medium, "<em>Vous</em>#6")]
    public void TheWordsAroundThePlaceStandWhereTheLanguageHasThem(string place, string you, string youOf, Size size, string yours)
    {
        (_words["#{0}"], _words["You #{0}"], _words["You #{0} of {1}"]) = (place, you, youOf);

        Assert.Equal(yours, Deck(size, SampleOpenBoard.Month).Find(".mine").InnerHtml);
    }

    private IRenderedComponent<MonthDeck> Deck(Size size, IReadOnlyList<MonthKey> boards) => RenderComponent<MonthDeck>(p => p.Add(d => d.Deck, "month").Add(d => d.Boards, boards).Add(d => d.Size, size));
}
