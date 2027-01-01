using Bunit;
using ScoreTracker.Components;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class PartMapTests : ComponentTestBase
{
    private static readonly MapTie[] Ties = [new("cards", "bookings") { Condition = Condition.Broken }, new("bookings", "prices") { Condition = Condition.GoesOn }, new("machines", "prices"), new("server", "bookings") { Condition = Condition.Broken }];

    [Fact]
    [Trait("Verifies", "STATLIB-002")]
    public void EachPartIsOneLinkInItsColumnWithItsNameWhatItHoldsAndThreeLinesOfNewsAtMost()
    {
        var map = Map(news: [new(Condition.Broken, "Reminders crashed 9:57 AM"), new(Condition.WaitsForYou, "2 refunds to approve"), new(Condition.WaitsForYou, "1 press owed"), new(Condition.WaitsForYou, "a fourth")]);
        var part = map.Find("[data-node=bookings]");

        Assert.Equal(("A", "/bookings"), (part.TagName, part.GetAttribute("href")));
        Assert.Equal(["Bookings", "Tickets, refunds", "Reminders crashed 9:57 AM", "2 refunds to approve", "1 press owed"], part.QuerySelectorAll("b, .holds, .news").Select(words => words.TextContent));
        Assert.Equal(["--c:2;--r:2", "--c:2;--r:3", "--c:3;--r:2"], map.FindAll(".part").Select(each => each.GetAttribute("style")));
        Assert.Equal("true", map.Find(".ties").GetAttribute("aria-hidden"));
        Assert.Equal("""[["cards","bookings","broken"],["bookings","prices","goes-on"],["machines","prices",""],["server","bookings","broken"]]""", map.Find(".ties").GetAttribute("data-ties"));
    }

    [Fact]
    [Trait("Verifies", "STATLIB-003")]
    public void WhatTheCauseTakesWithItComesFirstUnderOneSentenceAndTheRestUnderNotTouched()
    {
        var map = Map(cause: new MapCause("server", "The database takes this with it"), taken: ["bookings", "prices"]);

        Assert.Equal(["The database takes this with it", "Bookings", "Prices", "Not touched", "Machines"], map.FindAll(".takes, .rest, .part b").Select(each => each.TextContent));
        Assert.Equal("real", map.Find(".ground").GetAttribute("data-cause"));
        Assert.Equal(["", "last"], map.FindAll("[data-taken]").Select(part => part.GetAttribute("data-taken")));
        Assert.Empty(map.FindAll("[data-back]"));
    }

    [Fact]
    [Trait("Verifies", "STATLIB-003")]
    public void WhereNothingHasStoppedTheServerThatIsAskedAboutIsMarkedAndThePartsItWouldNotTouchStepBack()
    {
        var map = Map(cause: new MapCause("cards", "Card payments take this with them") { WhatIf = true }, taken: ["bookings"]);

        Assert.Equal(("what-if", "true"), (map.Find("[data-node=cards]").GetAttribute("data-cause"), map.Find("[data-node=cards]").GetAttribute("aria-current")));
        Assert.Equal(["prices", "machines"], map.FindAll(".part[data-back]").Select(part => part.GetAttribute("data-node")).Order().Reverse());
    }

    [Fact]
    [Trait("Verifies", "STATLIB-003")]
    public void WhatWasFoundSaysHowMuchAndEveryOtherPartStepsBackAndStaysALink()
    {
        var map = Map(news: [new(Condition.Broken, "Reminders crashed")], cause: new MapCause("server", "The database takes this with it"), taken: ["bookings"], found: new Dictionary<string, int> { ["prices"] = 2 });

        Assert.Equal("2", map.Find("[data-node=prices] em").TextContent);
        Assert.Equal(["/bookings", "/machines"], map.FindAll(".part[data-back]").Select(part => part.GetAttribute("href")));
        Assert.Empty(map.FindAll(".news, .takes, .rest, [data-cause]"));
        Assert.DoesNotContain("broken", map.Find(".ties").GetAttribute("data-ties"));
    }

    [Theory]
    [Trait("Verifies", "STATLIB-001")]
    [InlineData(".part .news")]
    [InlineData(".server small")]
    [InlineData(".figure b")]
    public void EveryConditionHasASignOfItsOwnBesideItsWords(string place)
    {
        var conditions = Enum.GetValues<Condition>().Where(condition => condition != Condition.Plain).ToArray();
        var signs = conditions.Select(condition => Map(news: [new(condition, "What it means")], server: condition, figure: condition).Find($"{place} svg")).ToArray();

        Assert.Equal(conditions.Length, signs.Select(sign => sign.InnerHtml).Distinct().Count());
        Assert.All(signs, sign =>
        {
            Assert.Equal("true", sign.GetAttribute("aria-hidden"));
            Assert.NotEmpty(sign.ParentElement!.TextContent);
        });
        Assert.Equal(RenderComponent<Icon>(p => p.Add(i => i.Name, IconName.Wrong)).Find("svg").InnerHtml, signs[Array.IndexOf(conditions, Condition.Broken)].InnerHtml);
        Assert.Empty(Map(news: [new(Condition.Plain, "Nothing to see")]).FindAll($"{place} svg"));
    }

    private IRenderedComponent<PartMap> Map(MapNews[]? news = null, MapCause? cause = null, string[]? taken = null, IReadOnlyDictionary<string, int>? found = null, Condition server = Condition.Plain, Condition figure = Condition.Plain)
    {
        return RenderComponent<PartMap>(p => p.Add(m => m.Label, "How Example Arcade is doing").Add(m => m.Columns, [new("What comes in", [Part("bookings", "Bookings") with { Holds = "Tickets, refunds", News = news ?? [] }, Part("machines", "Machines")]), new("What’s made of it", [Part("prices", "Prices")])])
            .Add(m => m.Left, new MapEdge("Other people’s servers", [new("cards", "Card payments", "Answers", "/map?if=cards") { Condition = server }])).Add(m => m.Right, new MapEdge("Other people’s servers", []))
            .Add(m => m.Ground, new MapGround("server", "The server", IconName.Server, "/server") { Figures = [new("37", "timeouts") { Condition = figure }] }).Add(m => m.Ties, Ties).Add(m => m.Cause, cause).Add(m => m.Found, found));

        MapPart Part(string id, string name) => new(id, name, IconName.Event, $"/{id}") { Taken = taken?.Contains(id) == true };
    }
}
