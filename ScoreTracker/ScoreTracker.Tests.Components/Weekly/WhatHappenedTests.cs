using System.Globalization;
using AngleSharp.Dom;
using AngleSharp.Html.Dom;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web;
using ScoreTracker.Web.Components.Weekly;
using ScoreTracker.WeeklyChallenge.Contracts;
using Xunit;
using ChartType = ScoreTracker.SharedKernel.Enums.ChartType;

namespace ScoreTracker.Tests.Components.Weekly;

public sealed class WhatHappenedTests : ComponentTestBase
{
    private static readonly DateTimeOffset Now = WeekOf.Friday;
    private static readonly DateOnly Today = new(2026, 11, 27);

    private static readonly User Me = WeekOf.Player("PlayerSeven", country: "Brazil");
    private static readonly User Rival = WeekOf.Player("RivalOne");
    private static readonly User Clubmate = WeekOf.Player("CrewOne");
    private static readonly User Stranger = WeekOf.Player("StrangerOne");
    private static readonly User Hidden = WeekOf.Player("HiddenOne", isPublic: false, country: "Brazil");

    private static readonly Chart S21 = WeekOf.Chart(ChartType.Single, 21, "Hi Bi");
    private static readonly Chart D20 = WeekOf.Chart(ChartType.Double, 20, "Napalm");
    private static readonly Chart S18 = WeekOf.Chart(ChartType.Single, 18);

    public WhatHappenedTests()
    {
        SetRendererInfo(new RendererInfo("Static", false));
    }

    [Theory]
    [Trait("Verifies", "WEEKPAGE-017")]
    [InlineData(19, 7, "19 players, 7 since yesterday")]
    [InlineData(3, 3, "3 players, all since yesterday")]
    [InlineData(1, 1, "1 player, since yesterday")]
    [InlineData(19, 0, "Leaderboards: 19 players")]
    [InlineData(1, 0, "Leaderboards: 1 player")]
    [InlineData(0, 0, "Weekly Charts: Nobody yet")]
    public void TheHeadSaysHowManyAreNewAndWithAGroupPickedHowManyAreItsOwn(int players, int isNew, string says)
    {
        var rows = Enumerable.Range(1, players).Select(place => WeekOf.Row(place, place == 1 ? Rival : WeekOf.Player($"Player{place}"), 990_000 - place)).ToArray();
        var week = WeekOf.InGroups(WeekOf.Boards(new WeekBoard(S21, rows) { SinceYesterday = isNew }), Me, (WeekCrowd.Rivals, null, [Rival]));

        Assert.Equal(says, Words(Shown(Open(week).Find(".piu-openboard"), ".piu-eyebrow").Single()));
        if (players > 1) Assert.Equal($"1 of {players} players", Words(Shown(Open(week, crowd: "rivals").Find(".piu-openboard"), ".piu-eyebrow").Single()));
    }

    [Theory]
    [Trait("Verifies", "WEEKPAGE-017")]
    [InlineData(BoardStoryKind.PassedYou, 0, "RivalOne passed you", null)]
    [InlineData(BoardStoryKind.IsBehindYou, 4_128, "RivalOne is 4,128 behind you", null)]
    [InlineData(BoardStoryKind.SharesFirstPlace, 0, "RivalOne shares first place with CrewOne", "You share first place with CrewOne")]
    [InlineData(BoardStoryKind.LeadsBy, 4_463, "RivalOne leads by 4,463", "You lead by 4,463")]
    [InlineData(BoardStoryKind.IsTheOnlyOne, 0, "RivalOne is the only one so far", "You are the only one so far")]
    [InlineData(BoardStoryKind.CameIn, 8, "RivalOne came in #8", "You came in #8")]
    public void EachThingThatHappensHasItsSentenceAndOneOfItsOwnAboutYou(BoardStoryKind kind, int number, string theirs, string? yours)
    {
        foreach (var (who, says) in new[] { (Rival, theirs), (Me, yours) })
        {
            if (says == null) continue;
            var line = Open(On(new BoardStory(kind, who.Id, who, number) { With = Clubmate, At = Now.AddHours(-1) })).Find(".piu-openboard > .story");

            Assert.Equal($"{says} · Friday", Words(line));
            Assert.Equal(says.Split(' ').Where(word => word is "You" or "RivalOne" or "CrewOne"), line.QuerySelectorAll("b").Select(Words));
            Assert.Equal(says.Split(' ').Where(word => word is "RivalOne" or "CrewOne"), line.QuerySelectorAll("b[translate=no]").Select(Words));
            Assert.Equal($"https://piu.test/{who.Name}.png", line.QuerySelector(".piu-face img")!.GetAttribute("src"));
            Assert.Equal("in-week", line.QuerySelector("time")!.GetAttribute("data-as"));
        }
    }

    [Theory]
    [Trait("Verifies", "WEEKPAGE-009")]
    [Trait("Verifies", "WEEKPAGE-017")]
    [InlineData(BoardStoryKind.SharesFirstPlace, 0, "RivalOne shared first place with CrewOne", "You shared first place with CrewOne")]
    [InlineData(BoardStoryKind.LeadsBy, 5_993, "RivalOne won by 5,993", "You won by 5,993")]
    [InlineData(BoardStoryKind.IsTheOnlyOne, 0, "RivalOne was the only one", "You were the only one")]
    [InlineData(BoardStoryKind.CameIn, 4, "RivalOne came in #4", "You came in #4")]
    public void OnAFinishedWeekItIsOverAndHasNoWhen(BoardStoryKind kind, int number, string theirs, string yours)
    {
        foreach (var (who, says) in new[] { (Rival, theirs), (Me, yours) })
        {
            var page = Open(On(new BoardStory(kind, who.Id, who, number) { With = Clubmate }) with { FinishedOn = WeekOf.End.AddDays(-7), EndsAt = null });

            Assert.Equal(says, Words(page.Find(".piu-openboard > .story")));
            Assert.Empty(page.FindAll(".story time, .wk-latest"));
            Assert.Equal(["Weekly Charts: Week", "Month"], page.FindAll(".wk-line .piu-tabs > a").Select(Words));
        }
    }

    [Fact]
    [Trait("Verifies", "WEEKPAGE-012")]
    [Trait("Verifies", "WEEKPAGE-017")]
    public void EachGroupHasALineOfItsOwnAndSomebodyWhoLeftIsStillSomebody()
    {
        var week = Know(WeekOf.Boards(new WeekBoard(S21, [WeekOf.Row(1, Stranger, 990_000), WeekOf.Row(2, Rival, 980_000)]) { Story = Told(BoardStoryKind.LeadsBy, Stranger, 10_000) }, new WeekBoard(D20, [WeekOf.Row(1, null, 990_000)]) { Story = new BoardStory(BoardStoryKind.IsTheOnlyOne, Guid.NewGuid(), null) }));
        week = week with { Groups = week.Groups.Select(group => group with { Boards = group.Boards.Select(board => board with { Story = board.Rows.Count == 0 ? null : Told(BoardStoryKind.IsTheOnlyOne, Rival) }).ToArray() }).ToArray() };

        Assert.Equal("StrangerOne leads by 10,000", StoryOn("s21", null));
        Assert.Equal("RivalOne is the only one so far", StoryOn("s21", "rivals"));
        Assert.Equal("Someone who left is the only one so far", StoryOn("d20", null));
        Assert.Null(StoryOn("d20", "rivals"));

        string? StoryOn(string board, string? crowd) => Shown(Open(week, crowd: crowd).Find($".wk-boards [data-key={board}]"), ".story > .wk-told").Select(Words).SingleOrDefault();
    }

    [Fact]
    [Trait("Verifies", "WEEKPAGE-005")]
    [Trait("Verifies", "WEEKPAGE-018")]
    public void TheTabsSayWhichOneIsOpenAndHowManyAreNewInTheGroupThatIsPicked()
    {
        var week = Know(WeekOf.Boards(new WeekBoard(S21, [WeekOf.Row(1, Rival, 990_000)])) with { SinceYesterday = 13 });
        week = week with { Groups = week.Groups.Select(group => group with { SinceYesterday = group.Crowd == WeekCrowd.Rivals ? 4 : group.Crowd == WeekCrowd.Known ? 13 : 0 }).ToArray() };

        Assert.Equal([("Weekly Charts: Week", "/WeeklyCharts", true), ("Month", "/WeeklyCharts?tab=month", false), ("Weekly Charts: Latest13", "/WeeklyCharts?tab=latest", false)], Tabs(Open(week)));
        Assert.Equal([("Weekly Charts: Week", "/WeeklyCharts?who=rivals", false), ("Month", "/WeeklyCharts?who=rivals&tab=month", false), ("Weekly Charts: Latest4", "/WeeklyCharts?who=rivals&tab=latest", true)], Tabs(Open(week, crowd: "rivals", tab: "latest")));
        Assert.Equal("Weekly Charts: Latest", Tabs(Open(week, community: "Example Crew"))[2].Words);

        foreach (var (tab, isLatest) in new[] { ("latest", true), ("LATEST", true), (null, false), ("year", false), ("", false) })
            Assert.Equal((isLatest, !isLatest), (Open(week, tab: tab).Find(".wk-boards").HasAttribute("hidden"), Open(week, tab: tab).Find(".wk-latest").HasAttribute("hidden")));
        Assert.Equal((false, 2), (Open(week with { FinishedOn = WeekOf.End.AddDays(-7) }, tab: "latest").Find(".wk-boards").HasAttribute("hidden"), Open(week with { FinishedOn = WeekOf.End.AddDays(-7) }, tab: "latest").FindAll(".wk-line .piu-tabs > a").Count));
        Assert.Empty(Open(new WeekView([]), tab: "latest").FindAll(".piu-tabs, .wk-latest"));

        static (string Words, string? Href, bool IsOpen)[] Tabs(IRenderedFragment page) => page.FindAll(".wk-line .piu-tabs > a")
            .Select(tab => (string.Concat(tab.ChildNodes.Where(part => part is not IElement { } count || !count.HasAttribute("hidden")).Select(part => part.TextContent)), tab.GetAttribute("href"), tab.HasAttribute("aria-current"))).ToArray();
    }

    [Fact]
    [Trait("Verifies", "WEEKPAGE-018")]
    public void ARowSaysWhoOnWhichChartWithWhatTheirPlaceNowAndWhenAndLeadsToTheirRow()
    {
        var latest = Open(Lately([Entry(S21, Rival, 2, 3)])).Find(".wk-latest");

        var row = Shown(latest, ".piu-news").Single();
        Assert.Equal(("RivalOne", "Hi Bi", "988,000", "Weekly Charts: #2 of 3 · Friday"), (Words(row.QuerySelector(".piu-player")!), Words(row.QuerySelector(".on > .name")!), Words(row.QuerySelector(".piu-score > .n")!), Words(row.QuerySelector(".end > small")!)));
        Assert.Equal(("rival", "/WeeklyCharts?chart=s21#1", $"/Player/{Rival.Id}"), (row.GetAttribute("data-mark"), row.QuerySelector(".on")!.GetAttribute("href"), row.QuerySelector("a.piu-player")!.GetAttribute("href")));
        Assert.Equal("Today", Words(Shown(latest, "h2").Single()));
    }

    [Theory]
    [Trait("Verifies", "WEEKPAGE-018")]
    [InlineData(NewsKind.PassedYou, "Passed you")]
    [InlineData(NewsKind.FirstOnIt, "First on it")]
    [InlineData(NewsKind.TookFirstPlace, "Took first place")]
    public void WhatWasTrueAsItCameInStandsInPlaceOfThePlaceButNotOverSeveralBoards(NewsKind kind, string says)
    {
        var entry = Entry(S21, Rival, 2, 3) with { Kind = kind };

        Assert.Equal($"{says} · Friday", Words(Open(Lately([entry])).Find(".piu-news .end > small")));

        var several = Open(Lately([entry, Entry(D20, Rival, 1, 1)])).Find(".piu-news");
        Assert.Equal("Weekly Charts: 2 boards · Friday", Words(several.QuerySelector(".end")!));
        Assert.Equal([("/WeeklyCharts?chart=s21#1", "#2"), ("/WeeklyCharts?chart=d20#0", "#1")], several.QuerySelectorAll(".one").Select(key => (key.GetAttribute("href"), Words(key.QuerySelector(":scope > b")!))));
    }

    [Fact]
    [Trait("Verifies", "WEEKPAGE-012")]
    [Trait("Verifies", "WEEKPAGE-018")]
    public void TheDaysAreTodayYesterdayAndTheirNamesTheOlderOnesWaitAndOnlyEveryoneCountsTheOthers()
    {
        var latest = Open(Lately()).Find(".wk-latest");

        Assert.Equal(["Today: RivalOne, 10 more from players you don’t know", "Yesterday: PlayerSeven, CrewOne"], Days(latest));
        Assert.Equal(["Wednesday: RivalOne", "Tuesday: 3 more from players you don’t know"], Days(Waiting(latest)));
        Assert.Equal("Show the whole week", Words(Shown(latest, "button").Single()));

        Assert.Equal(["Today: RivalOne", "Yesterday: PlayerSeven"], Days(Open(Lately(), crowd: "rivals").Find(".wk-latest")));
        Assert.Equal(["Wednesday: RivalOne"], Days(Waiting(Open(Lately(), crowd: "rivals").Find(".wk-latest"))));
        var crew = Open(Lately(), community: "Example Crew").Find(".wk-latest");
        Assert.Equal(["Yesterday: PlayerSeven, CrewOne"], Days(crew));
        Assert.Empty(Shown(crew, "button"));
        Assert.DoesNotContain("StrangerOne", latest.InnerHtml + string.Concat(Waiting(latest).Children.Select(day => day.OuterHtml)));
    }

    [Fact]
    [Trait("Verifies", "WEEKPAGE-012")]
    [Trait("Verifies", "WEEKPAGE-018")]
    public void WhoeverHasNothingSinceYesterdayGetsTheWholeWeekAtOnceAndAGroupWithNothingYetSaysSo()
    {
        var week = Lately() with
        {
            Latest = [new DayOfNews(Today, true, [News(Now, Entry(S21, Clubmate, 3, 3))]), new DayOfNews(Today.AddDays(-2), false, [News(Now.AddDays(-2), Entry(D20, Rival, 1, 1)), News(Now.AddDays(-2), Entry(S18, Me, 1, 1))])]
        };

        var rivals = Open(week, crowd: "rivals").Find(".wk-latest");
        Assert.Equal(["Wednesday: RivalOne, PlayerSeven"], Days(rivals));
        Assert.Empty(rivals.QuerySelectorAll("template"));
        Assert.Empty(Shown(rivals, "button, .piu-empty"));
        Assert.Single(Shown(Open(week).Find(".wk-latest"), "button"));

        var quiet = week with { Latest = [week.Latest[0] with { FromStrangers = 2 }, new DayOfNews(Today.AddDays(-1), true, [News(Now.AddDays(-1), Entry(S18, Me, 1, 1))])] };
        var nothing = Open(quiet, crowd: "rivals").Find(".wk-latest");
        Assert.Equal("Rivals: nothing yet this week", Words(Shown(nothing, ".piu-empty").Single()));
        Assert.Equal(["Yesterday: PlayerSeven"], Days(nothing));
        Assert.Empty(Shown(Open(quiet).Find(".wk-latest"), ".piu-empty"));
        Assert.Equal("Everyone: nothing yet this week", Words(Shown(Open(quiet with { Latest = [] }).Find(".wk-latest"), ".piu-empty").Single()));
        Assert.Equal("Everyone: nothing yet this week", Words(Open(new WeekView([new WeekBoard(S21, [])], WeekOf.End), reader: null).Find(".wk-latest .piu-empty")));
    }

    [Fact]
    [Trait("Verifies", "WEEKPAGE-018")]
    public void SignedOutTheLastTwentySinceYesterdayShowAndADayThatIsCutGoesOnInTheRest()
    {
        NewsOnABoard[] Many(int at, int boards) => Enumerable.Range(0, boards).Select(_ => Entry(S21, at == 1 ? Hidden : Stranger, 1, 1)).ToArray();
        var today = new[] { 1, 2, 3 }.Select(at => News(Now.AddHours(-at), Many(at, 4))).Append(News(Now.AddHours(-4), Many(4, 7))).Append(News(Now.AddHours(-5), Many(5, 3))).ToArray();
        var week = WeekOf.Boards(new WeekBoard(S21, [WeekOf.Row(1, Hidden, 990_000), WeekOf.Row(2, Stranger, 980_000)])) with
        {
            Latest = [new DayOfNews(Today, true, today), new DayOfNews(Today.AddDays(-1), true, [News(Now.AddDays(-1), Entry(S21, Stranger, 2, 2))]), new DayOfNews(Today.AddDays(-2), false, [News(Now.AddDays(-2), Entry(S21, Stranger, 2, 2))])]
        };

        var latest = Open(week, reader: null).Find(".wk-latest");

        Assert.Equal(["Today: HiddenOne, StrangerOne, StrangerOne, StrangerOne"], Days(latest));
        Assert.Equal(19, latest.QuerySelectorAll(".one").Length);
        Assert.Equal(["Today: StrangerOne", "Yesterday: StrangerOne", "Wednesday: StrangerOne"], Days(Waiting(latest)));
        Assert.Equal([true, false, false], Waiting(latest).Children.Select(day => day.HasAttribute("data-goes-on")));
        Assert.Null(latest.QuerySelector(".piu-news")!.QuerySelector("a.piu-player"));
        Assert.DoesNotContain(Hidden.Id.ToString(), latest.OuterHtml);

        var import = week with { Latest = [new DayOfNews(Today, true, [News(Now, Many(1, 25)), News(Now.AddHours(-1), Many(2, 1))])] };
        Assert.Equal(["Today: HiddenOne"], Days(Open(import, reader: null).Find(".wk-latest")));
    }

    [Fact]
    [Trait("Verifies", "WEEKPAGE-019")]
    public void HowLastWeekEndedForYouStandsOverTheBoardAndLeadsToItsWeek()
    {
        var week = Know(WeekOf.Boards(new WeekBoard(S21, [WeekOf.Row(1, Rival, 990_000)])));
        var last = new LastWeeksBest(WeekOf.End.AddDays(-7), WeekOf.Chart(ChartType.Single, 20, "Dignity"), 2, 7);

        var line = Open(week with { LastWeek = last }, crowd: "rivals").Find(".wk-last");

        Assert.Equal("Last week Weekly Charts: #2 of 7", Words(line.QuerySelector("span")!));
        Assert.Equal(("Weekly Charts: #2 of 7", "Dignity", "Single 20"), (Words(line.QuerySelector("b")!), Words(line.QuerySelector(".name")!), line.QuerySelector("img")!.GetAttribute("alt")));
        Assert.Equal(("A", "/WeeklyCharts?week=2026-11-23&who=rivals"), (line.TagName, line.GetAttribute("href")));
        Assert.Empty(Open(week).FindAll(".wk-last"));
    }

    [Theory]
    [Trait("Verifies", "WEEKPAGE-018")]
    [InlineData("en-US", "Wednesday")]
    [InlineData("pt-BR", "quarta")]
    [InlineData("ja-JP", "水曜日")]
    public void ADaysNameIsTheOnePeopleSay(string culture, string name)
    {
        var (was, wasUi) = (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture);
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);
            Assert.Equal(name, WeekWords.DayOf(Today.AddDays(-2), Now, Services.GetRequiredService<IStringLocalizer<App>>()));
        }
        finally
        {
            (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture) = (was, wasUi);
        }
    }

    private static BoardStory Told(BoardStoryKind kind, User who, int number = 0) => new(kind, who.Id, who, number);

    private static WeekView On(BoardStory story) => Know(WeekOf.Boards(new WeekBoard(S21, [WeekOf.Row(1, Stranger, 990_000)]) { Story = story }));

    private static WeekView Know(WeekView week) => WeekOf.InGroups(week, Me, (WeekCrowd.Rivals, null, [Rival]), (WeekCrowd.Community, "Example Crew", [Clubmate]));

    private static NewsOnABoard Entry(Chart chart, User player, int place, int of) => new(chart, WeekOf.Row(place, player, 990_000 - place * 1_000), of);

    private static PlayerNews News(DateTimeOffset at, params NewsOnABoard[] boards) => new(boards[0].Row.UserId, boards[0].Row.Player, at, boards);

    private static WeekView Lately(params NewsOnABoard[] boards) => boards.Length > 0
        ? Board() with { Latest = [new DayOfNews(Today, true, [News(Now, boards)])] }
        : Board() with
        {
            Latest =
            [
                new DayOfNews(Today, true, [News(Now, Entry(S21, Rival, 2, 3))], 10),
                new DayOfNews(Today.AddDays(-1), true, [News(Now.AddDays(-1), Entry(S18, Me, 1, 1)), News(Now.AddDays(-1).AddHours(-1), Entry(S21, Clubmate, 3, 3))]),
                new DayOfNews(Today.AddDays(-2), false, [News(Now.AddDays(-2), Entry(D20, Rival, 1, 1))]), new DayOfNews(Today.AddDays(-3), false, [], 3)
            ]
        };

    private static WeekView Board() => Know(WeekOf.Boards(new WeekBoard(S21, [WeekOf.Row(1, Stranger, 990_000), WeekOf.Row(2, Rival, 988_000), WeekOf.Row(3, Clubmate, 987_000)]), new WeekBoard(D20, [WeekOf.Row(1, Rival, 989_000)]), new WeekBoard(S18, [WeekOf.Row(1, Me, 989_000)])));

    private static IParentNode Waiting(IElement latest) => ((IHtmlTemplateElement)latest.QuerySelector("template")!).Content;

    private static string[] Days(IParentNode within) => within.QuerySelectorAll("section").Where(IsShown).Select(day =>
        $"{Words(day.QuerySelector("h2")!)}: {string.Join(", ", day.QuerySelectorAll("li").Where(IsShown).Select(line => Words(line.QuerySelector(".piu-player > .name") ?? line)))}").ToArray();

    private IRenderedComponent<WeekPage> Open(WeekView week, string? crowd = null, string? community = null, string? tab = null) => Open(week, Me, crowd, community, tab);

    private IRenderedComponent<WeekPage> Open(WeekView week, User? reader, string? crowd = null, string? community = null, string? tab = null)
    {
        return RenderComponent<WeekPage>(page => page.Add(p => p.Week, week).Add(p => p.Mix, MixEnum.Phoenix2).Add(p => p.Theme, MixEnum.Phoenix2).Add(p => p.Now, Now)
            .Add(p => p.Reader, reader).Add(p => p.Crowd, crowd).Add(p => p.Community, community).Add(p => p.Tab, tab));
    }

    private static bool IsShown(IElement part) => part.Closest(":not(.wk-latest)[hidden]") == null;

    private static IEnumerable<IElement> Shown(IElement within, string what) => within.QuerySelectorAll(what).Where(IsShown);

    private static string Words(IElement element) => string.Join(' ', element.TextContent.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
}
