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

    private static readonly GlowingCharts Glowing = new(new HashSet<Guid> { SampleCharts.CapriceOfDjOtada.Id }, new HashSet<Guid> { SampleCharts.IoliteSky.Id });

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
    public void WhatTheNextPlaceTakesIsReadToo()
    {
        Assert.Equal(["Caprice of DJ Otada, Single 21, 17 players, you’re #6, a rival is on it, 3,310 to #5"],
            Aloud(Deck(DeckSize.Reel, [Otada with { Hint = "3,310 to #5" }])));
    }

    [Fact]
    [Trait("Verifies", "GAMELIB-019")]
    public void OneThatIsSwitchedOffStaysAndSaysThatNobodyFromTheGroupIsOnIt()
    {
        var deck = Deck(DeckSize.Reel, [Otada, new DeckKey("d21", SampleCharts.IoliteSky) { Off = true }], "Rivals");

        Assert.Equal("Iolite Sky, Double 21, Rivals: nobody yet", Aloud(deck)[1]);
        Assert.Equal("off", deck.Find("[data-key=d21]").GetAttribute("data-is"));
    }

    [Theory]
    [Trait("Verifies", "GAMELIB-028")]
    [InlineData(DeckSize.Reel)]
    [InlineData(DeckSize.Ladder)]
    public void OfTheGroupsInThePageItSaysWhatThePickedOneSeesAsIfItWereAlone(DeckSize size)
    {
        foreach (var (picked, alone, group) in new[] { ("everyone", SampleWeek.Keys, null), ("rivals", SampleWeek.KeysOfRivals, SampleWeek.Rivals) })
        {
            var together = RenderComponent<WeekDeck>(p => p.Add(d => d.Deck, "week").Add(d => d.Keys, SampleWeek.KeysInGroups).Add(d => d.Open, SampleWeek.Open).Add(d => d.Size, size).Add(d => d.Mix, MixEnum.Phoenix2)
                .Add(d => d.Groups, SampleWeek.EveryoneOrRivals with { Picked = picked }));

            Assert.Equal(Seen(Deck(size, alone, group)), Seen(together));
        }

        static IEnumerable<string> Seen(IRenderedComponent<WeekDeck> deck) => deck.FindAll(".key").Select(key => string.Join(" | ", new[] { "data-key", "data-is", "data-you", "data-busy", "data-tip" }.Select(key.GetAttribute)
            .Concat(key.QuerySelectorAll(".piu-hide, .you, .facts, small").Where(part => !part.HasAttribute("hidden")).Select(part => part.TextContent)).Append($"{key.QuerySelectorAll(".piu-sign").Count(sign => sign.Closest("[hidden]") == null)}")));
    }

    [Theory]
    [Trait("Verifies", "GAMELIB-032")]
    [InlineData("14 10 7 6 1", "3 2 1 - -")]
    [InlineData("14 12 11 10 9 0", "3 3 2 2 1 -")]
    [InlineData("8 5 4", "3 1 -")]
    [InlineData("4 4 2", "- - -")]
    [InlineData("0 0", "- -")]
    public void AChartWithHalfThePlayersOfTheBusiestGlowsTheMoreTheStronger(string players, string busy)
    {
        var keys = players.Split(' ').Select((count, at) => new DeckKey($"s{20 - at}", SampleCharts.Stager with { Level = 20 - at }) { Players = int.Parse(count, CultureInfo.InvariantCulture) }).ToArray();

        foreach (var size in new[] { DeckSize.Reel, DeckSize.Ladder }) Assert.Equal(busy, BusyOn(Deck(size, keys), ".key"));
        Assert.Equal(busy, BusyOn(RenderComponent<ActivityLine>(p => p.Add(line => line.Deck, "week").Add(line => line.Keys, keys).Add(line => line.Open, "s20")), ".piu-activity > i"));

        static string BusyOn(IRenderedFragment deck, string what) => string.Join(' ', deck.FindAll(what).Select(each => each.GetAttribute("data-busy") ?? "-"));
    }

    [Fact]
    [Trait("Verifies", "GAMELIB-032")]
    public void WithAGroupPickedOnlyItsPlayersMakeAChartBusy()
    {
        DeckKey[] keys =
        [
            new("s21", SampleCharts.CapriceOfDjOtada) { Players = 17, InGroups = new Dictionary<string, DeckKey> { ["only"] = new("s21", SampleCharts.CapriceOfDjOtada) { Players = 2 } } },
            new("d21", SampleCharts.IoliteSky) { Players = 6, InGroups = new Dictionary<string, DeckKey> { ["only"] = new("d21", SampleCharts.IoliteSky) { Players = 6 } } }
        ];

        Assert.Equal(["3", null], Deck(DeckSize.Ladder, keys).FindAll(".key").Select(key => key.GetAttribute("data-busy")));
        Assert.Equal([null, "3"], Deck(DeckSize.Ladder, keys, "Rivals").FindAll(".key").Select(key => key.GetAttribute("data-busy")));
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

    [Fact]
    [Trait("Verifies", "GAMELIB-028")]
    public void TheReelAndTheLadderSayTheSameAboutEveryChart()
    {
        foreach (var keys in new[] { SampleWeek.Keys, SampleWeek.KeysOfRivals })
            Assert.Equal(Aloud(Deck(DeckSize.Reel, keys, SampleWeek.Rivals)), Aloud(Deck(DeckSize.Ladder, keys, SampleWeek.Rivals)));
    }

    [Fact]
    [Trait("Verifies", "GAMELIB-028")]
    public void TheLadderHasALineForEachLevelWithAChartThenCoOpAndTheDailyStep()
    {
        var ladder = Deck(DeckSize.Ladder, [Otada, new("d21", SampleCharts.IoliteSky), new("s19", SampleCharts.Stager), Together("coop2"), Together("coop3"), new("daily", SampleCharts.EightSix) { Daily = true }]);

        Assert.Equal(["s21", "d21", "s19", "coop2", "coop2", "s20"], Bubbles(ladder));
        Assert.Equal(("Daily", "--at:3"), (ladder.Find(".daily").TextContent, ladder.Find(".daily").GetAttribute("style")));
        Assert.Equal(["PlayersSingles", "DoublesPlayers"], ladder.FindAll(".side").Select(side => side.TextContent));
        Assert.Equal(["s21 0 s", "d21 0 d", "s19 1 s", "coop2 2 s", "coop3 2 d", "daily 3 d"], Places(ladder));
        Assert.Equal("--lines:4", ladder.Find(".lines").GetAttribute("style"));
    }

    [Fact]
    public void MoreChartsThanALineHoldsGoOnTheNextOne()
    {
        var ladder = Deck(DeckSize.Ladder, [Otada, new("other", SampleCharts.Infinity), Together("a"), Together("b"), Together("c"), new("daily", SampleCharts.EightSix) { Daily = true }]);

        Assert.Equal(["s21 0 s", "other 1 s", "a 2 s", "b 2 d", "c 3 s", "daily 4 d"], Places(ladder));
    }

    [Fact]
    public void OnRiseTheRightSideIsHalfDoubles()
    {
        var ladder = RenderComponent<WeekDeck>(p => p.Add(d => d.Deck, "week").Add(d => d.Keys, SampleWeek.KeysOnRise).Add(d => d.Open, SampleWeek.Open).Add(d => d.Size, DeckSize.Ladder).Add(d => d.Mix, MixEnum.Rise));

        Assert.Equal("H. DoublesPlayers", ladder.FindAll(".side")[1].TextContent);
        Assert.Empty(ladder.FindAll(".daily"));
        Assert.Contains("d21 6 d", Places(ladder));
        Assert.Contains("hdb21", Bubbles(ladder));
    }

    [Theory]
    [Trait("Verifies", "HMLIST-010")]
    [Trait("Verifies", "GAMELIB-028")]
    [InlineData(DeckSize.Reel)]
    [InlineData(DeckSize.Ladder)]
    public void ABubbleGlowsRedOrMintInBothSizesAndOnlyOnPhoenix2(DeckSize size)
    {
        DeckKey[] keys = [Otada, new("d21", SampleCharts.IoliteSky), new("s20", SampleCharts.EightSix)];

        Assert.Equal(["rare", "held", null], Glows(MixEnum.Phoenix2));
        Assert.Equal([null, null, null], Glows(MixEnum.Phoenix));

        IEnumerable<string?> Glows(MixEnum mix) => RenderComponent<WeekDeck>(p => p.AddCascadingValue<IBubbleGlows>(Glowing).Add(d => d.Deck, "week").Add(d => d.Keys, keys).Add(d => d.Open, "s21").Add(d => d.Size, size).Add(d => d.Mix, mix))
            .FindAll("img.piu-bubble").Select(bubble => bubble.GetAttribute("data-glow"));
    }

    [Fact]
    [Trait("Verifies", "HMLIST-010")]
    public void TheTipSaysWhyABubbleGlowsAlsoWhenItsChartIsSwitchedOff()
    {
        DeckKey[] keys = [Otada with { Hint = "3,310 to #5" }, new("d21", SampleCharts.IoliteSky) { Off = true }, new("s20", SampleCharts.EightSix)];

        var ladder = RenderComponent<WeekDeck>(p => p.AddCascadingValue<IBubbleGlows>(Glowing).Add(d => d.Deck, "week").Add(d => d.Keys, keys).Add(d => d.Open, "s21").Add(d => d.Size, DeckSize.Ladder).Add(d => d.Mix, MixEnum.Phoenix2));

        Assert.Equal(
        [
            "Caprice of DJ Otada · 3,310 to #5 · Almost nobody holds this in a PUMBILITY top 50 — one of this week's Hardmode charts.",
            "Iolite Sky · One of the most-held charts in this folder's PUMBILITY top 50s.", "8 6"
        ], ladder.FindAll(".key").Select(key => key.GetAttribute("data-tip")));
    }

    [Fact]
    public void WhatTheNextPlaceTakesIsUnderTheNameAndInTheTip()
    {
        var key = Deck(DeckSize.Ladder, [Otada with { Hint = "3,310 to #5" }, new DeckKey("daily", SampleCharts.EightSix) { Daily = true, Hint = "Your best would be #4" }]).FindAll(".key");

        Assert.Equal(["Caprice of DJ OtadaYou #6 · 3,310 to #5", "Daily StepYour best would be #4"], key.Select(each => each.QuerySelector(".name")!.TextContent));
        Assert.Equal(["Caprice of DJ Otada · 3,310 to #5", "8 6 · Your best would be #4"], key.Select(each => each.GetAttribute("data-tip")));
    }

    [Theory]
    [InlineData(DeckSize.Reel)]
    [InlineData(DeckSize.Ladder)]
    public async Task ThePageHearsWhichChartCameToRest(DeckSize size)
    {
        var heard = "";
        var deck = RenderComponent<WeekDeck>(p => p.Add(d => d.Deck, "week").Add(d => d.Keys, Three).Add(d => d.Open, "s21").Add(d => d.Size, size).Add(d => d.Mix, MixEnum.Phoenix2).Add(d => d.OpenChanged, open => heard = open));
        Assert.Equal("0", deck.Find(".piu-deck").GetAttribute("data-heard"));

        await deck.Find(".piu-deck").TriggerEventAsync("onchartopened", new ChartOpenedEventArgs { Open = "s20", Number = 3 });

        Assert.Equal("s20", heard);
        Assert.Equal("3", deck.Find(".piu-deck").GetAttribute("data-heard"));
    }

    [Theory]
    [InlineData("en-US", "|17|\u00a0players", "You\u00a0|#6|", "|Daily|\u00a0Step")]
    [InlineData("ja-JP", "|17|\u4eba", "|6\u4f4d|", "|\u30c7\u30a4\u30ea\u30fc|\u30b9\u30c6\u30c3\u30d7")]
    [InlineData("fr-FR", "|17|\u00a0joueurs", "Vous\u00a0|#6|", "Pas\u00a0|du Jour|")]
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

    private static DeckKey Together(string id) => new(id, SampleCharts.EightSix with { Type = ChartType.CoOp, Level = 2 });

    private static string[] Places(IRenderedFragment ladder) => ladder.FindAll(".key").Select(key => $"{key.GetAttribute("data-key")} {key.GetAttribute("style")!["--at:".Length..]} {key.GetAttribute("data-t")}").ToArray();

    private static string[] Bubbles(IRenderedFragment ladder) => ladder.FindAll(".key > img.piu-bubble").Select(bubble => Path.GetFileNameWithoutExtension(bubble.GetAttribute("src")!)).ToArray();

    private static string Parted(IRenderedFragment deck, string part)
    {
        var words = deck.Find(part).ChildNodes.Where(node => node.TextContent.Trim('\r', '\n', '\t', ' ').Length > 0).ToArray();
        var number = Array.FindIndex(words, node => node.NodeType == AngleSharp.Dom.NodeType.Text);
        return string.Join('|', string.Concat(words[..number].Select(node => node.TextContent)), words[number].TextContent, string.Concat(words[(number + 1)..].Select(node => node.TextContent)));
    }

    private static string[] Selected(IRenderedFragment deck) => deck.FindAll("[aria-selected=true][tabindex='0']").Select(key => key.GetAttribute("data-key")!).ToArray();

    private static string[] Aloud(IRenderedFragment deck) => deck.FindAll(".key > .piu-hide").Select(key => key.TextContent).ToArray();

    private IRenderedComponent<WeekDeck> Deck(DeckSize size, IReadOnlyList<DeckKey> keys, string? group = null, string? open = "s21") =>
        RenderComponent<WeekDeck>(p => p.Add(d => d.Deck, "week").Add(d => d.Keys, keys).Add(d => d.Open, open).Add(d => d.Size, size).Add(d => d.Mix, MixEnum.Phoenix2).Add(d => d.Groups, group == null ? null : new PlayerGroups([new PlayerGroup("only", group)], "only")));
}
