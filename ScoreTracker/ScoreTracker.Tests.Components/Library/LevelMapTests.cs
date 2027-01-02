using AngleSharp.Dom;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using ScoreTracker.Components;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Storybook;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class LevelMapTests : ComponentTestBase
{
    private static readonly IReadOnlyList<FolderCount> OnPhoenix2 = SampleLevels.Of(MixEnum.Phoenix2);

    private readonly List<string> _heard = [];

    public LevelMapTests()
    {
        this.RenderInteractive();
    }

    [Fact]
    [Trait("Verifies", "CHOOSE-001")]
    public void ABarIsAsTallAsItsFolderHasChartsAndFilledAsFarAsTheFiltersLeaveThem()
    {
        var map = Draw(folders: SampleLevels.ArcadeOnly());

        Assert.Equal(Style(Draw(), "d21")[0], Style(map, "d21")[0]);
        Assert.Equal(["--tall:0.6402", "--in:0.8832"], Style(map, "d21"));
        Assert.Equal("121", Bar(map, "d21").QuerySelector(".n")!.TextContent);
        Assert.Equal(["--tall:1", "--in:1"], Style(Draw(), "s18"));
    }

    [Fact]
    [Trait("Verifies", "CHOOSE-001")]
    public void RiseEndsAt28AndItsLowerRowIsCalledHalfDoubles()
    {
        var map = Draw(mix: MixEnum.Rise, folders: SampleLevels.Of(MixEnum.Rise));

        Assert.Equal(["Singles", "Half-Doubles"], map.FindAll(".lane").Select(lane => lane.GetAttribute("aria-label")));
        Assert.Equal(["Singles", "Half-Doubles"], map.FindAll(".name > span:last-child").Select(name => name.TextContent));
        Assert.Equal("28", map.FindAll(".strip .spine > span")[^1].TextContent);
        Assert.Equal("Half-Double 28, 1 chart", Aloud(map, "hd28"));
        Assert.Empty(map.FindAll("[data-folder=s27], [data-folder=hd1]"));
    }

    [Fact]
    [Trait("Verifies", "CHOOSE-001")]
    public void CoOpStandsByItsNumberOfPlayersAndAMixWithoutItHasNoRowForIt()
    {
        var early = OnPhoenix2.Where(folder => folder.Folder is { Type: not ChartType.CoOp, Level: <= 10 }).ToArray();

        Assert.Equal(["×2", "×3", "×4", "×5"], Draw().FindAll(".coop .spine > span").Select(players => players.TextContent));
        Assert.Empty(Draw(mix: MixEnum.Extra, folders: early).FindAll("[data-row=coop]"));
        Assert.Equal("10", Draw(mix: MixEnum.Extra, folders: early).FindAll(".spine > span")[^1].TextContent);
    }

    [Fact]
    public void AMixWithoutAChartHasOnlyTheLine()
    {
        var map = Draw(mix: MixEnum.Pro, folders: []);

        Assert.Empty(map.FindAll(".field, .bar"));
        Assert.Equal("0 charts", map.Find(".count").TextContent);
    }

    [Theory]
    [Trait("Verifies", "CHOOSE-004")]
    [InlineData(true, "s19 s20", 1)]
    [InlineData(true, "s15 s16 s17 s18", 1)]
    [InlineData(false, "s15 s16 s17 s18", 0)]
    public async Task APickOfWhatWasOnlySuggestedIsHeardEvenWhenItIsTheSame(bool isSuggested, string picked, int heard)
    {
        var map = Draw(p => p.Add(m => m.Lit, SampleLevels.S(15, 18)).Add(m => m.Suggested, isSuggested));

        await PickAsync(map, new LevelsPickedEventArgs { Number = 1, To = picked });

        Assert.Equal(heard, _heard.Count);
    }

    [Fact]
    [Trait("Verifies", "CHOOSE-004")]
    public void WhileNoLevelIsAskedForEveryBarIsLit()
    {
        var map = Draw();

        Assert.All(map.FindAll(".bar"), bar => Assert.Equal("true", bar.GetAttribute("aria-pressed")));
        Assert.Equal("4,940 charts", map.Find(".count").TextContent);
    }

    [Fact]
    [Trait("Verifies", "CHOOSE-004")]
    public void WhereNoLevelIsNeededNoBarIsLitUntilOneIsAskedFor()
    {
        var map = Draw(p => p.AddUnmatched("data-optional", ""));

        Assert.Empty(map.FindAll(".field [aria-pressed=true]"));
        Assert.Equal("4,940 charts", map.Find(".count").TextContent);
    }

    [Theory]
    [Trait("Verifies", "CHOOSE-003")]
    [InlineData("s20 d21", "S20 D21")]
    [InlineData("s28", "")]
    [InlineData("s20 s28 <b> d", "S20")]
    [InlineData("", "")]
    [InlineData("s20 s21 s22", "")]
    public async Task ThePageHearsOfFoldersTheMapHasAndNeverOfNone(string sent, string heard)
    {
        var map = Draw(p => p.Add(m => m.Lit, SampleLevels.S(20, 22)));

        await PickAsync(map, new LevelsPickedEventArgs { Number = 1, To = sent });

        Assert.Equal(heard, string.Join(", ", _heard));
        Assert.Equal("1", map.Find("[data-hears]").GetAttribute("data-hears"));
    }

    [Theory]
    [Trait("Verifies", "CHOOSE-007")]
    [InlineData(0, true)]
    [InlineData(1, true)]
    [InlineData(2, false)]
    [InlineData(30, false)]
    [InlineData(31, true)]
    public void OneEachAndOddsAreOfferedWhileTwoToThirtyFoldersAreLit(int many, bool isOff)
    {
        var map = Draw(p => p.Add(m => m.Lit, OnPhoenix2.Take(many).Select(folder => folder.Folder).ToHashSet()).Add(m => m.Spread, CardSpread.OneEach).Add(m => m.SpreadChanged, _ => { }));

        Assert.All(map.FindAll(".spread > button"), button => Assert.Equal(isOff, button.HasAttribute("disabled")));
        Assert.Equal(isOff ? "false" : "true", map.Find(".spread > button").GetAttribute("aria-pressed"));
        Assert.Equal(isOff ? 0 : OnPhoenix2.Count, map.FindAll(".give").Count);
    }

    [Fact]
    [Trait("Verifies", "CHOOSE-007")]
    public void APageThatDealsNoCardsHasNeitherOfThem()
    {
        Assert.Empty(Draw(p => p.Add(m => m.Lit, SampleLevels.S(20, 22))).FindAll(".spread, .give, .steps"));
    }

    [Fact]
    [Trait("Verifies", "CHOOSE-007")]
    public async Task OneOfThemIsOnAtMostAndASecondPressTakesItOff()
    {
        var heard = new List<CardSpread>();
        var map = Draw(p => p.Add(m => m.Lit, SampleLevels.S(20, 22)).Add(m => m.Spread, CardSpread.OneEach).Add(m => m.SpreadChanged, heard.Add));

        foreach (var at in new[] { 1, 0 }) await map.FindAll(".spread > button")[at].ClickAsync(new MouseEventArgs());

        Assert.Equal(["true", "false"], map.FindAll(".spread > button").Select(button => button.GetAttribute("aria-pressed")));
        Assert.Equal([CardSpread.Odds, CardSpread.Together], heard);
    }

    [Fact]
    [Trait("Verifies", "CHOOSE-007")]
    public async Task ALevelWithTwoPartsMoreComesThreeTimesAsOften()
    {
        IReadOnlyDictionary<Folder, int> odds = new Dictionary<Folder, int>();
        var map = Odds(odds, changed => odds = changed);
        Assert.Equal(["33%", "33%", "33%"], Shares(map));

        for (var press = 0; press < 2; press++)
        {
            await map.Find("[data-hears]").TriggerEventAsync("onoddspicked", new OddsPickedEventArgs { Folder = "s22", By = 1 });
            map.SetParametersAndRender(p => p.Add(m => m.Odds, odds));
        }

        Assert.Equal(["20%", "20%", "60%"], Shares(map));
        Assert.Equal(["--tall:0.3333", "--in:1"], Style(map, "s20"));
        Assert.Equal(["--tall:1", "--in:1"], Style(map, "s22"));
        Assert.Equal("Single 22, 118 charts, 60%", Aloud(map, "s22"));
        Assert.Equal(["S22: More", "S22: Less"], Column(map, "s22").QuerySelectorAll(".steps > button").Select(step => step.GetAttribute("aria-label")));
        Assert.Empty(_heard);
    }

    [Fact]
    [Trait("Verifies", "CHOOSE-007")]
    public async Task OnePartFewerThanOneTurnsTheLevelOff()
    {
        var map = Odds(new Dictionary<Folder, int> { [new(ChartType.Single, 22)] = 2 }, _ => _heard.Add("odds"));

        await map.Find("[data-hears]").TriggerEventAsync("onoddspicked", new OddsPickedEventArgs { Folder = "s20", By = -1 });
        await map.Find("[data-hears]").TriggerEventAsync("onoddspicked", new OddsPickedEventArgs { Folder = "s22", By = -1 });
        await map.Find("[data-hears]").TriggerEventAsync("onoddspicked", new OddsPickedEventArgs { Folder = "d22", By = 1 });

        Assert.Equal(["S21 S22", "odds"], _heard);
    }

    [Fact]
    [Trait("Verifies", "CHOOSE-008")]
    public void WhatAnotherGroupAsksForIsMarkedOnceForEachGroupAndSaidWhereItIsNotLit()
    {
        var map = Draw(p => p.Add(m => m.Lit, SampleLevels.D(21, 23)).Add(m => m.Others, [new LevelGroup(SampleLevels.S(18, 22).And(SampleLevels.D(23, 23)), 4)]));

        Assert.Equal(6, map.FindAll("[data-other]").Count);
        Assert.Equal(["s18 s19 s20 s21 s22", "d23"], map.FindAll(".other").Select(number => number.GetAttribute("data-levels")));
        Assert.All(map.FindAll(".other"), number => Assert.Equal("4", number.TextContent));
        Assert.Equal("Single 18, 214 charts, In another bucket", Aloud(map, "s18"));
        Assert.Equal("Double 23, 136 charts", Aloud(map, "d23"));
    }

    [Fact]
    [Trait("Verifies", "CHOOSE-010")]
    public void AScreenReaderHearsTheFolderItsChartsAndWhetherItIsLit()
    {
        var map = Draw(p => p.Add(m => m.Lit, SampleLevels.D(21, 23)).Add(m => m.LeftOutBy, "Arcade only"), folders: SampleLevels.ArcadeOnly());

        Assert.Equal(("Double 21, 121 of 137 charts", "true"), (Aloud(map, "d21"), Bar(map, "d21").GetAttribute("aria-pressed")));
        Assert.Equal(("Single 1, 19 charts", "false"), (Aloud(map, "s1"), Bar(map, "s1").GetAttribute("aria-pressed")));
        Assert.Equal("Co-op, 5 players, 0 of 1 charts", Aloud(map, "coop5"));
        Assert.Equal("{0} of {1} left out: Arcade only", map.Find(".peek").GetAttribute("data-out"));
    }

    [Fact]
    [Trait("Verifies", "CHOOSE-009")]
    public void TheBarsAreOneStopOnTheFirstThatIsLit()
    {
        Assert.Equal(["d21"], Draw(p => p.Add(m => m.Lit, SampleLevels.D(21, 23))).FindAll(".bar[tabindex='0']").Select(bar => bar.ParentElement!.GetAttribute("data-folder")));
        Assert.Equal(["s1"], Draw().FindAll(".bar[tabindex='0']").Select(bar => bar.ParentElement!.GetAttribute("data-folder")));
    }

    [Theory]
    [InlineData(false, 0)]
    [InlineData(true, 1)]
    public void TheKeysAreExplainedWhereEnterDoesSomething(bool enters, int explained)
    {
        var map = Draw(p =>
        {
            if (enters) p.Add(m => m.OnEnter, () => { });
        });

        Assert.Equal(explained, map.FindAll("p.piu-hide").Count);
        Assert.Equal(enters, map.Find(".bar").HasAttribute("aria-describedby"));
        Assert.Equal(enters, map.Find("[data-hears]").HasAttribute("data-enters"));
    }

    [Fact]
    public async Task ANumberAndEnterReachThePageAndTouchNoLevel()
    {
        var map = Draw(p => p.Add(m => m.Lit, SampleLevels.S(15, 18)).Add(m => m.Suggested, true).Add(m => m.OnNumber, cards => _heard.Add($"{cards} cards")).Add(m => m.OnEnter, () => _heard.Add("enter")));

        await PickAsync(map, new LevelsPickedEventArgs { Number = 1, Typed = 12 });
        await PickAsync(map, new LevelsPickedEventArgs { Number = 2, Typed = 31 });
        await PickAsync(map, new LevelsPickedEventArgs { Number = 3, Enters = true });

        Assert.Equal(["12 cards", "enter"], _heard);
    }

    [Fact]
    public void AFilterThatIsOnlyLookedAtSaysWhatItIsAPartOf()
    {
        var map = Draw(p => p.Add(m => m.Lit, SampleLevels.S(20, 22)));

        map.SetParametersAndRender(p => p.Add(m => m.Folders, SampleLevels.ArcadeOnly()).Add(m => m.Peeking, true));

        Assert.Equal("396 of 449 charts", map.Find(".count").TextContent);
        Assert.Equal("396", map.Find(".count > b").TextContent);
        Assert.True(map.Find("[data-hears]").HasAttribute("data-peeking"));
    }

    [Theory]
    [InlineData(null, "P")]
    [InlineData("charts", "BUTTON")]
    public void TheNumberIsAButtonWhereAListLiesBehindIt(string? opens, string element)
    {
        var count = Draw(p => p.Add(m => m.Opens, opens).Add(m => m.Lit, SampleLevels.S(26, 26))).Find(".count");

        Assert.Equal((element, opens, "2 charts"), (count.TagName, count.GetAttribute("commandfor"), count.TextContent));
    }

    [Fact]
    [Trait("Verifies", "CHOOSE-006")]
    public async Task TheSignsAreThereWhereAPressOnThemDoesSomething()
    {
        var map = Draw(p => p.Add(m => m.Slim, true).Add(m => m.OnWhole, () => _heard.Add("whole")));

        await map.Find(".signs").ClickAsync(new MouseEventArgs());

        Assert.Equal(["whole"], _heard);
        Assert.Equal("All levels", map.Find(".signs").GetAttribute("aria-label"));
        Assert.Empty(Draw(p => p.Add(m => m.Slim, true)).FindAll(".signs"));
    }

    [Fact]
    public void WhatThePageAddsStandsBeforeTheNumberAndAtTheEndOfItsLine()
    {
        var map = Draw(p => p.Add(m => m.Start, "<i>first</i>").Add(m => m.End, "<i>last</i>").Add(m => m.SpreadChanged, _ => { }));

        Assert.Equal(["start", "says", "spread", "end"], map.FindAll(".top > div").Select(part => part.ClassName));
        Assert.Equal(["says"], Draw().FindAll(".top > div").Select(part => part.ClassName));
    }

    private IRenderedComponent<LevelMap> Odds(IReadOnlyDictionary<Folder, int> odds, Action<IReadOnlyDictionary<Folder, int>> changed) =>
        Draw(p => p.Add(m => m.Lit, SampleLevels.S(20, 22)).Add(m => m.Spread, CardSpread.Odds).Add(m => m.Odds, odds).Add(m => m.OddsChanged, changed));

    private IRenderedComponent<LevelMap> Draw(Action<ComponentParameterCollectionBuilder<LevelMap>>? more = null, MixEnum mix = MixEnum.Phoenix2, IReadOnlyList<FolderCount>? folders = null) => RenderComponent<LevelMap>(p =>
    {
        p.Add(m => m.Mix, mix).Add(m => m.Folders, folders ?? OnPhoenix2).Add(m => m.LitChanged, lit => _heard.Add(string.Join(' ', lit.OrderBy(folder => folder.Type).ThenBy(folder => folder.Level))));
        more?.Invoke(p);
    });

    private static Task PickAsync(IRenderedFragment map, LevelsPickedEventArgs pick) => map.Find("[data-hears]").TriggerEventAsync("onlevelspicked", pick);

    private static IElement Column(IRenderedFragment map, string folder) => map.Find($"[data-folder={folder}]");

    private static IElement Bar(IRenderedFragment map, string folder) => map.Find($"[data-folder={folder}] > .bar");

    private static string Aloud(IRenderedFragment map, string folder) => map.Find($"[data-folder={folder}] > .bar > .piu-hide").TextContent;

    private static string[] Style(IRenderedFragment map, string folder) => Column(map, folder).GetAttribute("style")!.Split(';');

    private static string[] Shares(IRenderedFragment map) => map.FindAll(".bar[aria-pressed=true] > .n").Select(share => share.TextContent).ToArray();
}
