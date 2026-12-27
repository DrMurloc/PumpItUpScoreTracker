using AngleSharp.Dom;
using Bunit;
using Microsoft.AspNetCore.Components;
using ScoreTracker.Components;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class LightMapTests : ComponentTestBase
{
    private const string AStrangersName = "<img src=x onerror=alert(1)>\"'";

    private static readonly LightPlace Spain = Place("es", "Spain", 90, 3, 15) with { Yours = "your country" };
    private static readonly LightPlace Oregon = Place("us-or", "Oregon", 3, 1, 0);
    private static readonly LightPlace Ohio = Place("us-oh", "Ohio", 0, 0, 0);

    private static readonly LightPlace[] Places =
    [
        Place("us", "United States", 0, 0, 0) with { Inside = [Oregon, Place("us-notset", "Not set", 117, 7, 7) with { IsNotSet = true }, Ohio], HasStates = true },
        Place("ca", "Canada", 63, 3, 6), Place("europe", "Europe", 0, 0, 0) with { Inside = [Spain, Place("fr", "France", 88, 4, 15)] }
    ];

    private static readonly LightCommunity World = Community("world", "World");

    private readonly List<string> _heard = [];

    public LightMapTests()
    {
        this.RenderInteractive();
    }

    [Fact]
    [Trait("Verifies", "GAMELIB-030")]
    public void EachPlaceIsAButtonNamedAfterItsNameItsMembersAndItsNumber()
    {
        var map = Draw();

        Assert.Equal(["United States, 0 members, 0 played. Opens its states", "Canada, 63 members, 9 played", "Europe, 0 members, 0 played. Opens its countries"], Named(map, ""));
        Assert.Equal(["Spain, 90 members, 18 played, your country", "France, 88 members, 19 played"], Named(map, "europe"));
        Assert.Equal(["0", "-1", "-1"], map.FindAll("[data-level=''] button").Select(place => place.GetAttribute("tabindex")));
        Assert.All(map.FindAll(".places button > :not(.piu-hide)"), drawn => Assert.Equal("true", drawn.GetAttribute("aria-hidden")));
    }

    [Fact]
    [Trait("Verifies", "GAMELIB-030")]
    public void ThereAreAsManyLightsAsItIsToldAndAPlaceWithOthersInsideHasTheirs()
    {
        var map = Draw();

        Assert.Equal(["120", "63", "178"], map.FindAll("[data-level=''] button").Select(place => place.GetAttribute("data-lights")));
        Assert.Equal(("90", "3", "15"), (Of(map, "es").GetAttribute("data-lights"), Of(map, "es").GetAttribute("data-bright"), Of(map, "es").GetAttribute("data-lit")));
    }

    [Fact]
    [Trait("Verifies", "GAMELIB-030")]
    public void AStateWithoutPlayersIsOnlyItsLettersUntilTheReadersOwnLightIsThere()
    {
        Assert.Equal((0, "OH"), (Draw().FindAll("[data-of=us-oh]").Count, Draw().Find("[data-level=us] > li[hidden]").GetAttribute("data-letters")));
        Assert.Equal("1", Of(Draw(p => p.Add(m => m.You, "us-oh")), "us-oh").GetAttribute("data-lights"));
    }

    [Theory]
    [Trait("Verifies", "GAMELIB-031")]
    [InlineData(null, "")]
    [InlineData("europe", "europe")]
    [InlineData("us", "us")]
    public void OnlyWhereTheReaderIsCanBeSeenAndTheWayBackOnlyInside(string? inside, string shown)
    {
        var map = Draw(p => p.Add(m => m.Inside, inside));

        Assert.Equal([shown], map.FindAll(".places:not([hidden])").Select(level => level.GetAttribute("data-level")));
        Assert.Equal((inside == null, "World"), (map.Find(".back").HasAttribute("hidden"), map.Find(".back").TextContent));
        Assert.Equal(inside == null, map.Find("[data-back]").HasAttribute("hidden"));
    }

    [Fact]
    public void EachLevelSaysWhatItIsAndHowToMoveOnIt()
    {
        Assert.Equal(
        [
            "The world in eight places. The arrow keys go from one to the next", "United States, its states. The arrow keys go from one to the next. Escape goes back to the world",
            "Europe, its countries. The arrow keys go from one to the next. Escape goes back to the world"
        ], Draw().FindAll(".places").Select(level => level.GetAttribute("aria-label")));
    }

    [Fact]
    public void WorldIsTheFirstAtTheFootAndTheOthersKnowWhereTheirMembersLive()
    {
        var foot = Draw(p => p.Add(m => m.Communities, [Community("step", "Step Society") with { Lights = 108, Yours = "you’re in it", Homes = new Dictionary<string, int> { ["es"] = 9 }, From = "{0} from Step Society" }])).FindAll(".row button");

        Assert.Equal(["World, 0 members, 0 played. Back to the whole world", "Step Society, 0 members, 0 played, you’re in it"], foot.Select(one => one.QuerySelector(".piu-hide")!.TextContent));
        Assert.Equal((null, "{\"es\":9}", "{0} from Step Society"), (foot[0].GetAttribute("data-homes"), foot[1].GetAttribute("data-homes"), foot[1].GetAttribute("data-from")));
        Assert.Equal(("108", true), (foot[1].QuerySelector("canvas")!.GetAttribute("data-lights"), foot[1].QuerySelector("canvas")!.HasAttribute("data-you")));
    }

    [Fact]
    public void ANameSomebodyTypedIsWordsAndNothingElse()
    {
        var map = Draw(p => p.Add(m => m.Communities, [Community(AStrangersName, AStrangersName) with { From = $"{{0}} from {AStrangersName}", Homes = new Dictionary<string, int> { [AStrangersName] = 1 } }]));

        Assert.Empty(map.FindAll("img"));
        Assert.Equal((AStrangersName, AStrangersName), (map.FindAll(".row .name")[1].TextContent, map.FindAll(".row button")[1].GetAttribute("data-of")));
    }

    [Theory]
    [Trait("Verifies", "GAMELIB-031")]
    [InlineData("europe", null, "inside europe")]
    [InlineData(null, "ca", "picked ca")]
    [InlineData("europe", "es", "inside europe, picked es")]
    [InlineData(null, null, "")]
    public async Task ThePageHearsWhatChangedAndOnlyThat(string? inside, string? picked, string heard)
    {
        await Draw().Find(".piu-lightmap").TriggerEventAsync("onlightpicked", new LightPickedEventArgs { Number = 1, Inside = inside, To = picked });

        Assert.Equal(heard, string.Join(", ", _heard));
    }

    [Fact]
    [Trait("Verifies", "LIB-014")]
    public void ItNeedsTheConnectionOnlyWhereThePageListens()
    {
        Assert.False(Draw().Find(".piu-lightmap").HasAttribute("data-local"));
        Assert.True(RenderComponent<LightMap>(Settings).Find(".piu-lightmap").HasAttribute("data-local"));
    }

    [Theory]
    [InlineData(null, false)]
    [InlineData("us", false)]
    [InlineData("europe", true)]
    public void ALightThatWaitsOpensItsDialogOnTheWholeMapAndInsideTheOnePlace(string? inside, bool isHidden)
    {
        var waits = Draw(p => p.Add(m => m.Inside, inside).Add(m => m.Waiting, new WaitingLight("Set your state", "home") { AlsoInside = "us" })).Find(".waiting");

        Assert.Equal(("Your lightSet your state", "home", "show-modal", isHidden), (waits.TextContent, waits.GetAttribute("commandfor"), waits.GetAttribute("command"), waits.HasAttribute("hidden")));
        Assert.Empty(Draw().FindAll(".waiting"));
    }

    [Fact]
    public void TheWordsUnderItAreThePagesAndItsOwnForADayAndAStat()
    {
        Assert.Equal("Each light is a player|today|that day|last 7 days|the week before|before|the others", string.Join('|', Draw().FindAll(".legend b, .legend i").Select(word => word.TextContent)));
    }

    private static string[] Named(IRenderedFragment map, string level) => map.FindAll($"[data-level='{level}'] .piu-hide").Select(words => words.TextContent).ToArray();

    private static IElement Of(IRenderedFragment map, string key) => map.Find($"[data-of={key}]");

    private static LightPlace Place(string key, string name, int lights, int bright, int lit) =>
        new(key, name, key[^2..].ToUpperInvariant(), .5, .5) { About = $"{lights} members", Lights = lights, Bright = bright, Lit = lit, Figure = bright + lit == 0 ? null : $"{bright + lit}", Said = $"{bright + lit} played" };

    private static LightCommunity Community(string key, string name) => new(key, name) { About = "0 members", Said = "0 played" };

    private static void Settings(ComponentParameterCollectionBuilder<LightMap> p) => p.Add(m => m.Label, "Where people play").Add(m => m.Places, Places).Add(m => m.World, World).Add(m => m.Legend, new LightLegend("today", "last 7 days", "before"));

    private IRenderedComponent<LightMap> Draw(Action<ComponentParameterCollectionBuilder<LightMap>>? more = null) => RenderComponent<LightMap>(p =>
    {
        Settings(p);
        p.Add(m => m.InsideChanged, EventCallback.Factory.Create<string?>(this, inside => _heard.Add($"inside {inside}"))).Add(m => m.ValueChanged, EventCallback.Factory.Create<string?>(this, picked => _heard.Add($"picked {picked}")));
        more?.Invoke(p);
    });
}
