using AngleSharp.Dom;
using AngleSharp.Html.Dom;
using Bunit;
using Microsoft.AspNetCore.Components;
using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web.Components.Weekly;
using ScoreTracker.WeeklyChallenge.Contracts;
using Xunit;
using ChartType = ScoreTracker.SharedKernel.Enums.ChartType;

namespace ScoreTracker.Tests.Components.Weekly;

public sealed class BestsFromBeforeTests : ComponentTestBase
{
    private const string TheStates = "United States of America";

    private static readonly DateTimeOffset InOctober = new(2026, 10, 12, 18, 0, 0, TimeSpan.Zero);

    private static readonly User Me = WeekOf.Player("PlayerSeven", country: TheStates);
    private static readonly User Rival = WeekOf.Player("RivalOne", country: "Peru");
    private static readonly User Both = WeekOf.Player("BothOne", isPublic: false);
    private static readonly User[] Crew = Enumerable.Range(1, 6).Select(at => WeekOf.Player($"CrewOne{at}")).ToArray();
    private static readonly User Countryman = WeekOf.Player("StatesOne", country: TheStates);
    private static readonly User Stranger = WeekOf.Player("StrangerOne");

    private static readonly User[] FromTheBestDown = [Crew[0], Rival, Me, Crew[1], Both, Countryman, .. Crew[2..]];

    private static readonly BestFromBefore[] Bests = FromTheBestDown.Select((player, at) => new BestFromBefore(player, 969_966 - at * 1_000, InOctober.AddDays(-at))).ToArray();

    public BestsFromBeforeTests()
    {
        SetRendererInfo(new RendererInfo("Static", false));
    }

    [Theory]
    [Trait("Verifies", "WEEKPAGE-015")]
    [InlineData("", "People you know, not on this week’s board", "CrewOne1, RivalOne, PlayerSeven, CrewOne2", "Weekly Charts: 6 more")]
    [InlineData("who=rivals", "Rivals, not on this week’s board", "RivalOne, PlayerSeven, BothOne", null)]
    [InlineData("community=Example Crew", "Example Crew, not on this week’s board", "CrewOne1, PlayerSeven, CrewOne2, BothOne", "Weekly Charts: 4 more")]
    [InlineData("who=country", "United States, not on this week’s board", "PlayerSeven, StatesOne", null)]
    [InlineData("who=known", "People you know, not on this week’s board", "CrewOne1, RivalOne, PlayerSeven, CrewOne2", "Weekly Charts: 6 more")]
    public void UnderAThinBoardStandTheFirstFourOfWhomeverIsPickedWithWhoseTheyAreAndHowManyMore(string address, string whose, string first, string? more)
    {
        var before = Open(Week(), address).Find(".wk-boards [data-key=d25] .after > .piu-earlier");

        Assert.Equal("Best scores from before", Words(before.QuerySelector("h3")!));
        Assert.Equal(whose, Words(Shown(before, ".note").Single()));
        Assert.Equal(first, string.Join(", ", Shown(before, "ul > li .name").Select(Words)));
        Assert.Equal(more, Shown(before, "button").Select(Words).SingleOrDefault());
        Assert.Empty(before.QuerySelectorAll(".place"));
    }

    [Fact]
    [Trait("Verifies", "WEEKPAGE-015")]
    public void EachHasItsGradeItsScoreAndTheDayItWasSetAndItsSignIsNamedAtTheFoot()
    {
        var board = Open(Week()).Find(".wk-boards [data-key=d25]");

        var first = Shown(board, ".piu-earlier li").First();
        Assert.Equal(("969,966", "2026-10-12T18:00:00Z", $"/Player/{Crew[0].Id}"), (Words(first.QuerySelector(".piu-score > .n")!), first.QuerySelector("time[data-as=date]")!.GetAttribute("datetime"), first.QuerySelector("a")!.GetAttribute("href")));
        Assert.NotNull(first.QuerySelector(".piu-grade"));
        Assert.Null(first.QuerySelector(".piu-plate"));
        Assert.Equal("Rival, In your communities, United States", string.Join(", ", Shown(board, ".piu-marks > span").Select(sign => sign.LastChild!.TextContent)));
    }

    [Fact]
    [Trait("Verifies", "WEEKPAGE-012")]
    [Trait("Verifies", "WEEKPAGE-015")]
    public void EveryScoreOnThePageAndInTheTemplateSaysInWhichGroupsItShowsAndAPrivatePlayerIsOnlyAName()
    {
        var page = Open(Week(), "who=rivals");
        var before = page.Find(".wk-boards [data-key=d25] .piu-earlier");

        var lines = before.QuerySelectorAll("ul > li").Concat(((IHtmlTemplateElement)before.QuerySelector("template")!).Content.QuerySelectorAll("li")).ToDictionary(line => Words(line.QuerySelector(".name")!),
            line => $"{line.GetAttribute("data-whose")} {line.GetAttribute("data-later")}".Split(' ', StringSplitOptions.RemoveEmptyEntries).Order());
        Assert.Equal(Bests.Length, lines.Count);
        Assert.Equal(["everyone", "known", "rivals"], lines["RivalOne"]);
        Assert.Equal(["c1", "everyone", "known", "rivals"], lines["BothOne"]);
        Assert.Equal(["country", "everyone", "known"], lines["StatesOne"]);
        Assert.Equal(["c1", "everyone", "known"], lines["CrewOne6"]);
        Assert.DoesNotContain(Both.Id.ToString(), page.Markup);
    }

    [Fact]
    [Trait("Verifies", "WEEKPAGE-006")]
    [Trait("Verifies", "WEEKPAGE-016")]
    public void YourRowSaysWhereYourBestWouldStandAmongTheGroupThatIsPicked()
    {
        var everybodys = Open(Week()).Find(".wk-boards [data-key=d25] .row.pinned");
        Assert.Equal("Your best, 967,966, would be #2", Words(Shown(everybodys, ".under > span > span").Single()));
        Assert.Equal("967,966", Words(Shown(everybodys, ".under b").Single()));
        Assert.Empty(everybodys.QuerySelectorAll(".piu-score, time"));

        Assert.Equal("Your best, 900,000, would be #6", Words(Shown(Open(Week()).Find(".wk-boards [data-key=s21] .row.pinned"), ".under > span > span").Single()));
        Assert.Equal("Your best, 900,000, would be #2", Words(Shown(Open(Week(), "who=country").Find(".wk-boards [data-key=s21] .row.pinned"), ".under > span > span").Single()));
        Assert.Equal("You’re not on it yet", Words(Open(Week()).Find(".wk-boards [data-key=s18] .row.pinned .under > span")));
    }

    [Fact]
    [Trait("Verifies", "WEEKPAGE-016")]
    public void InTheListOfAllChartsOnlyAChartThatSuitsYouSaysWhereYourBestWouldBeAndOnADeskItIsTheKeysTip()
    {
        var page = Open(Week());

        Assert.Equal(["Your best would be #2", ""], new[] { "d25", "s21" }.Select(key => string.Join("|", Shown(page.Find($"#wk-all [data-key={key}]"), "small").Select(Words))));
        Assert.EndsWith(" · Your best would be #2", page.Find(".wk-side [data-key=d25]").GetAttribute("data-tip"));
        Assert.DoesNotContain("best", page.Find(".wk-side [data-key=s21]").GetAttribute("data-tip"));
        Assert.Equal("Your best would be #1", Words(Shown(Open(Week(), "who=known").Find("#wk-all [data-key=d25]"), "small").Single()));
    }

    [Theory]
    [Trait("Verifies", "WEEKPAGE-015")]
    [InlineData(319, "319 players have a score on it from another week.")]
    [InlineData(1, "1 player has a score on it from another week.")]
    [InlineData(1_204, "1,204 players have a score on it from another week.")]
    [InlineData(0, null)]
    public void WithNobodyOnItAndNoBestItSaysHowManyHaveAScoreFromAnotherWeekOrNothing(int players, string? says)
    {
        var page = Open(WeekOf.Boards(new WeekBoard(WeekOf.Chart(ChartType.Double, 25), []) { PlayersBefore = players }));

        Assert.Equal(says, page.FindAll(".piu-openboard > .after > .wk-ever").Select(Words).SingleOrDefault());
        Assert.Empty(page.FindAll(".piu-earlier"));
    }

    private static WeekView Week()
    {
        var d25 = new WeekBoard(WeekOf.Chart(ChartType.Double, 25), [WeekOf.Row(1, Stranger, 990_000, isImported: false)]) { YourBest = new BestStanding(967_966, 2, true), Before = Bests };
        var s21 = new WeekBoard(WeekOf.Chart(ChartType.Single, 21), Enumerable.Range(1, 5).Select(place => WeekOf.Row(place, place == 3 ? Countryman : WeekOf.Player($"Other{place}"), 990_000 - place)).ToArray()) { YourBest = new BestStanding(900_000, 6, false) };
        var s18 = new WeekBoard(WeekOf.Chart(ChartType.Single, 18), [WeekOf.Row(1, Stranger, 990_000)]);
        (WeekCrowd Crowd, string? Community, User[] Players)[] groups = [(WeekCrowd.Rivals, null, [Rival, Both]), (WeekCrowd.Community, "Example Crew", [Both, .. Crew]), (WeekCrowd.Country, null, [Countryman])];
        var week = WeekOf.InGroups(WeekOf.Boards(d25, s21, s18), Me, groups);
        return week with { Groups = week.Groups.Select(group => group with { Boards = [Among(group), group.Boards[1] with { YourBest = new BestStanding(900_000, 1 + group.Boards[1].Rows.Count, false) }, group.Boards[2]] }).ToArray() };

        WeekBoard Among(WeekGroup group)
        {
            var players = group.Crowd == WeekCrowd.Known ? groups.SelectMany(each => each.Players) : groups.Single(each => each.Crowd == group.Crowd).Players;
            return group.Boards[0] with { YourBest = new BestStanding(967_966, 1, true), Before = Bests.Where(best => best.Player == Me || players.Contains(best.Player)).ToArray() };
        }
    }

    private IRenderedComponent<WeekPage> Open(WeekView week, string address = "")
    {
        string? Of(string name) => address.StartsWith($"{name}=", StringComparison.Ordinal) ? address[(name.Length + 1)..] : null;
        return RenderComponent<WeekPage>(page => page.Add(p => p.Week, week).Add(p => p.Mix, MixEnum.Phoenix2).Add(p => p.Theme, MixEnum.Phoenix2).Add(p => p.Now, WeekOf.Friday)
            .Add(p => p.Reader, Me).Add(p => p.Crowd, Of("who")).Add(p => p.Community, Of("community")).Add(p => p.Flags, new Dictionary<Name, Uri> { [TheStates] = new("https://piu.test/states.png") }));
    }

    private static IEnumerable<IElement> Shown(IElement within, string what) => within.QuerySelectorAll(what).Where(part => part.Closest("[hidden]") == null);

    private static string Words(IElement element) => string.Join(' ', element.TextContent.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
}
