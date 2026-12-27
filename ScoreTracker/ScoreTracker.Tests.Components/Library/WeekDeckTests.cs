using System.Globalization;
using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using ScoreTracker.Components;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Storybook;
using ScoreTracker.Web;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class WeekDeckTests : ComponentTestBase
{
    private static readonly DeckKey Otada = new("s21", SampleCharts.CapriceOfDjOtada) { Players = 17, YourPlace = 6, Sign = PlayerMark.Rival };

    private static readonly DeckKey[] Three = [Otada, new("d21", SampleCharts.IoliteSky) { Players = 1, Sign = PlayerMark.Community }, new("s20", SampleCharts.EightSix)];

    private readonly CultureInfo _language = CultureInfo.CurrentUICulture;

    public WeekDeckTests()
    {
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("en-US");
        Services.AddSingleton<IStringLocalizer>(new StringLocalizer<App>(new ResourceManagerStringLocalizerFactory(Options.Create(new LocalizationOptions { ResourcesPath = "Resources" }), NullLoggerFactory.Instance)));
        this.RenderInteractive();
    }

    [Fact]
    public void AKeySaysItsChartHowManyPlayersYourPlaceAndWhoYouKnowOnIt()
    {
        Assert.Equal(["Caprice of DJ Otada, Single 21, 17 players, you’re #6, a rival is on it", "Iolite Sky, Double 21, 1 player, somebody from your communities is on it", "8 6, Single 20, nobody yet"],
            Aloud(Deck(DeckSize.Reel, Three)));
    }

    [Fact]
    public void WhatTheNextPlaceTakesAndACountrymanAreReadToo()
    {
        Assert.Equal(["Caprice of DJ Otada, Single 21, 17 players, you’re #6, somebody from Brazil is on it, 3,310 to #5"],
            Aloud(Deck(DeckSize.Reel, [Otada with { Sign = PlayerMark.None, Country = "Brazil", Flag = SamplePlayers.FlagOf("Brazil"), Hint = "3,310 to #5" }])));
    }

    [Fact]
    [Trait("Verifies", "GAMELIB-019")]
    public void OneThatIsSwitchedOffStaysAndSaysThatNobodyFromTheGroupIsOnIt()
    {
        var deck = Deck(DeckSize.Reel, [Otada, new DeckKey("d21", SampleCharts.IoliteSky) { Off = true }], "Rivals");

        Assert.Equal("Iolite Sky, Double 21, Rivals: nobody yet", Aloud(deck)[1]);
        Assert.Equal("off", deck.Find("[data-key=d21]").GetAttribute("data-is"));
    }

    [Fact]
    public void OneChartIsOpenAndItIsTheFirstWhenThePageNamesNone()
    {
        Assert.Equal(["d21"], Selected(Deck(DeckSize.Reel, Three, open: "d21")));
        Assert.Equal(["s21"], Selected(Deck(DeckSize.Reel, Three, open: null)));
        Assert.Equal(["s21"], Selected(Deck(DeckSize.Reel, Three, open: "s26")));
    }

    [Fact]
    public void AWeekWithoutChartsIsAnEmptyRail()
    {
        Assert.Empty(Deck(DeckSize.Reel, [], open: null).FindAll(".key"));
    }

    [Theory]
    [InlineData("en-US", "|17|\u00a0players", "You\u00a0|#6|", "|Daily|\u00a0Step")]
    [InlineData("ja-JP", "|17|\u4eba", "|6\u4f4d|", "|\u30c7\u30a4\u30ea\u30fc|\u30b9\u30c6\u30c3\u30d7")]
    public void TheNumbersStandAloneAndTheWordsAroundThemComeOutAsAJacketOpens(string language, string players, string you, string daily)
    {
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(language);

        var deck = Deck(DeckSize.Reel, [Otada with { Daily = true }]);

        Assert.Equal((players, you, daily), (Parted(deck, ".n"), Parted(deck, ".you"), Parted(deck, ".day")));
    }

    protected override void Dispose(bool disposing)
    {
        CultureInfo.CurrentUICulture = _language;
        base.Dispose(disposing);
    }

    private static string Parted(IRenderedFragment deck, string part)
    {
        var words = deck.Find(part).ChildNodes.Where(node => node.TextContent.Trim('\r', '\n', '\t', ' ').Length > 0).ToArray();
        var number = Array.FindIndex(words, node => node.NodeType == AngleSharp.Dom.NodeType.Text);
        return string.Join('|', string.Concat(words[..number].Select(node => node.TextContent)), words[number].TextContent, string.Concat(words[(number + 1)..].Select(node => node.TextContent)));
    }

    private static string[] Selected(IRenderedFragment deck) => deck.FindAll("[aria-selected=true][tabindex='0']").Select(key => key.GetAttribute("data-key")!).ToArray();

    private static string[] Aloud(IRenderedFragment deck) => deck.FindAll(".key").Select(key => key.GetAttribute("aria-label")!).ToArray();

    private IRenderedComponent<WeekDeck> Deck(DeckSize size, IReadOnlyList<DeckKey> keys, string? group = null, string? open = "s21") =>
        RenderComponent<WeekDeck>(p => p.Add(d => d.Deck, "week").Add(d => d.Keys, keys).Add(d => d.Open, open).Add(d => d.Size, size).Add(d => d.Mix, MixEnum.Phoenix2).Add(d => d.Group, group));
}
