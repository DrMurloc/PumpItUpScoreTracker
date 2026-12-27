using Bunit;
using ScoreTracker.Components;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class TriesTests : ComponentTestBase
{
    private static readonly Try[] OnTheFifth =
    [
        new(38, "19 Oct", "Stage break, 38% in"), new(60, "19 Oct", "Stage break, 60% in"), new(12, "27 Oct", "Walk off, 12% in"), new(81, "2 Nov", "Stage break, 81% in"), new(100, "9 Nov", "951,284")
    ];

    [Fact]
    [Trait("Verifies", "GAMELIB-026")]
    public void EachPlayIsAColumnAsHighAsItGotAndOnlyThePassIsFullAndLit()
    {
        var tries = Tries(OnTheFifth);

        Assert.Equal(["--b:0.38", "--b:0.6", "--b:0.12", "--b:0.81", "--b:1"], Heights(tries));
        Assert.Equal([false, false, false, false, true], tries.FindAll(".try").Select(one => one.HasAttribute("data-now")));
    }

    [Fact]
    [Trait("Verifies", "GAMELIB-026")]
    public void WithoutAPassNoColumnReachesTheTopAlsoWhenTheSongWasPlayedToItsEnd()
    {
        Assert.Equal(["--b:0.38", "--b:0.94"], Heights(Tries([OnTheFifth[0], new(100, "27 Oct", "Broken at 884,130")], isOpen: true)));
    }

    [Theory]
    [Trait("Verifies", "GAMELIB-026")]
    [InlineData("19 Oct|19 Oct|27 Oct|2 Nov|9 Nov", "19 Oct||27 Oct|2 Nov|9 Nov")]
    [InlineData("19 Oct|27 Oct|27 Oct|27 Oct", "19 Oct|||27 Oct")]
    [InlineData("21 Nov|21 Nov|21 Nov", "||21 Nov")]
    [InlineData("21 Nov", "21 Nov")]
    public void ADayStandsOnceAndTheFirstAndTheLastAlwaysDo(string played, string shown)
    {
        var tries = Tries([.. played.Split('|').Select(day => new Try(50, day, "Stage break"))]);

        Assert.Equal(shown, string.Join('|', tries.FindAll(".try > small").Select(day => day.TextContent)));
    }

    [Fact]
    public void AScreenReaderHearsTheDayAndWhatItWasOfEachAndALargeOneShowsItToo()
    {
        const string heard = "19 Oct: Stage break, 38% in, 19 Oct: Stage break, 60% in, 27 Oct: Walk off, 12% in, 2 Nov: Stage break, 81% in, 9 Nov: 951,284";
        var (small, large) = (Tries(OnTheFifth), Tries(OnTheFifth, Size.Large));

        Assert.Equal(("img", heard), (small.Find(".piu-tries").GetAttribute("role"), small.Find(".piu-tries").GetAttribute("aria-label")));
        Assert.Empty(small.FindAll(".what"));
        Assert.Equal(OnTheFifth.Select(one => one.What), large.FindAll(".what").Select(what => what.TextContent));
    }

    [Fact]
    public void APlayThatHadJustBegunCanStillBeSeenAndWithoutAPlayThereIsNothing()
    {
        Assert.Equal(["--b:0.04", "--b:1"], Heights(Tries([new(0, "19 Oct", "Stage break"), OnTheFifth[^1]])));
        Assert.Empty(Tries([]).Markup.Trim());
    }

    private static IEnumerable<string?> Heights(IRenderedComponent<Tries> tries) => tries.FindAll(".try > i").Select(column => column.GetAttribute("style"));

    private IRenderedComponent<Tries> Tries(IReadOnlyList<Try> items, Size size = Size.Medium, bool isOpen = false) =>
        RenderComponent<Tries>(p => p.Add(t => t.Items, items).Add(t => t.Size, size).Add(t => t.Open, isOpen));
}
