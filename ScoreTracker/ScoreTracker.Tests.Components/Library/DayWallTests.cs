using Bunit;
using ScoreTracker.Components;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class DayWallTests : ComponentTestBase
{
    private const int Christmas = 29;

    private static readonly DateOnly Today = new(2026, 12, 24);

    [Fact]
    [Trait("Verifies", "STATLIB-004")]
    public void AWeeklyJobHasABoxOnEachSundayAndAThinLineOnEveryOtherDay()
    {
        var days = Days(Wall(Row("Stocktake", at => Today.AddDays(at - 29).DayOfWeek == DayOfWeek.Sunday ? WallDay.Ran : WallDay.None)));

        Assert.Equal(30, days.Length);
        Assert.Equal([4, 11, 18, 25], Enumerable.Range(0, 30).Where(at => days[at] == "ran"));
        Assert.Equal(26, days.Count(day => day == "none"));
    }

    [Fact]
    [Trait("Verifies", "STATLIB-004")]
    public void TheDaysBeforeTheFirstOneThatIsKnownAreUnknownAndNotDaysItDidNotRun()
    {
        var wall = Wall(new WallRow("New", "/new", [WallDay.Ran, WallDay.None]) { Last = "Wed" });

        Assert.Equal([.. Enumerable.Repeat("unknown", 28), "ran", "none"], Days(wall));
    }

    [Fact]
    [Trait("Verifies", "STATLIB-004")]
    public void TheRowsStandInTheirGroupsEachOneLinkThatEndsInWhenItLastRanUnderTheAmountsOfTheSameDays()
    {
        var wall = RenderComponent<DayWall>(p => p.Add(w => w.Label, "Every job").Add(w => w.Today, Today)
            .Add(w => w.Groups, [new("Bookings", [Row("Reminders", _ => WallDay.Ran)]), new("Prices", [Row("Weekend prices", _ => WallDay.Ran), new WallRow("Never ran", "/Never ran", [])])])
            .Add(w => w.Amounts, [new("Timeouts", [new(8) { Tone = Tone.Caution }, null, new(0), new(2), new(40)]) { Top = 16, Now = "40 today" }]));

        Assert.Equal(["Bookings", "Prices"], wall.FindAll("ul").Select(group => group.GetAttribute("aria-label")));
        Assert.Equal(["/Reminders", "/Weekend prices", "/Never ran"], wall.FindAll("li > a").Select(row => row.GetAttribute("href")));
        Assert.Equal(["5:45 AM", "5:45 AM", ""], wall.FindAll("li > a > :last-child").Select(last => last.TextContent));
        Assert.Equal(["26 Nov", "3 Dec", "10 Dec", "17 Dec", "24 Dec"], wall.FindAll(".axis small").Select(day => day.TextContent));

        var amounts = wall.FindAll(".amounts .days i").Skip(25).ToArray();
        Assert.Equal(["--h:0.5", null, "--h:0", "--h:0.125", "--h:1"], amounts.Select(bar => bar.GetAttribute("style")));
        Assert.Equal([null, "unknown", "none", null, null], amounts.Select(bar => bar.GetAttribute("data-is")));
        Assert.Equal("40 today", wall.Find(".amounts .last").TextContent);
    }

    [Fact]
    [Trait("Verifies", "STATLIB-001")]
    public void TheDayAJobCrashedIsAShapeOfItsOwnAndAWordForWhoeverCannotSeeIt()
    {
        var wall = Wall(Row("Season ratings", at => at == Christmas ? WallDay.Broke : WallDay.Ran) with { LastBroke = true });

        Assert.Equal([Christmas], Enumerable.Range(0, 30).Where(at => Days(wall)[at] == "broke"));
        Assert.Equal("Crashed on 1 of the last 30 days", wall.Find("li .piu-hide").TextContent);
        Assert.Equal("Crashed", wall.Find("li .last svg").GetAttribute("aria-label"));
        Assert.Equal("true", wall.Find("li .days").GetAttribute("aria-hidden"));
        Assert.Equal(["ran Finished", "broke Crashed"], wall.FindAll(".key > span").Select(key => $"{key.QuerySelector("i")!.GetAttribute("data-is")} {key.TextContent}"));
    }

    private static WallRow Row(string name, Func<int, WallDay> day) => new(name, $"/{name}", Enumerable.Range(0, 30).Select(day).ToArray()) { Last = "5:45 AM" };

    private IRenderedComponent<DayWall> Wall(WallRow row) => RenderComponent<DayWall>(p => p.Add(w => w.Label, "Every job").Add(w => w.Today, Today).Add(w => w.Groups, [new("All", [row])]));

    private static string?[] Days(IRenderedComponent<DayWall> wall) => wall.FindAll("li .days i").Select(day => day.GetAttribute("data-is")).ToArray();
}
