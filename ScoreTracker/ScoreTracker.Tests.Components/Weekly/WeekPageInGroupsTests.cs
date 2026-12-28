using System.Globalization;
using AngleSharp.Dom;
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

public sealed class WeekPageInGroupsTests : ComponentTestBase
{
    private const string TheStates = "United States of America";

    private static readonly User Me = WeekOf.Player("PlayerSeven", country: TheStates);
    private static readonly User Rival = WeekOf.Player("RivalOne", country: "Peru");
    private static readonly User Both = WeekOf.Player("BothOne", isPublic: false);
    private static readonly User Clubmate = WeekOf.Player("CrewOne");
    private static readonly User Second = WeekOf.Player("SecondOne", country: TheStates);
    private static readonly User Countryman = WeekOf.Player("StatesOne", country: TheStates);
    private static readonly User Hidden = WeekOf.Player("HiddenOne", isPublic: false, country: TheStates);
    private static readonly User Stranger = WeekOf.Player("StrangerOne", country: "Brazil");

    private static readonly User[] Everybody = [Me, Rival, Both, Clubmate, Second, Countryman, Hidden, Stranger];

    private static readonly IReadOnlyDictionary<string, User[]> ByAddress = new Dictionary<string, User[]>
    {
        ["who=rivals"] = [Rival, Both], ["community=Example Crew"] = [Both, Clubmate], ["community=Second Crew"] = [Second], ["who=country"] = [Second, Countryman], ["who=known"] = [Rival, Both, Clubmate, Second, Countryman]
    };

    public WeekPageInGroupsTests()
    {
        SetRendererInfo(new RendererInfo("Static", false));
    }

    public static TheoryData<string> Addresses() => new(ByAddress.Keys);

    [Fact]
    [Trait("Verifies", "WEEKPAGE-012")]
    public void OverTheBoardStandEveryoneRivalsEachCommunityTheCountryAndPeopleYouKnowEachWithTheAddressPeopleKnow()
    {
        var who = Open(Week()).Find(".wk-who");

        Assert.Equal(new[] { "Everyone", "Rivals", "Example Crew", "Second Crew", "United States", "People you know" }, who.QuerySelectorAll(".piu-chip").Select(Words));
        Assert.Equal(new[] { "/WeeklyCharts", "/WeeklyCharts?who=rivals", "/WeeklyCharts?community=Example%20Crew", "/WeeklyCharts?community=Second%20Crew", "/WeeklyCharts?who=country", "/WeeklyCharts?who=known" },
            who.QuerySelectorAll(".piu-chip").Select(chip => chip.GetAttribute("href")));
        Assert.Equal("Everyone", Words(Assert.Single(who.QuerySelectorAll("[aria-current]"))));
        Assert.Equal("Whose scores", who.GetAttribute("aria-label"));
    }

    [Fact]
    [Trait("Verifies", "WEEKPAGE-011")]
    [Trait("Verifies", "WEEKPAGE-012")]
    public void WhoeverKnowsNobodyHasNoChipsAndReadsWhatRivalsAndCommunitiesAreForWithTheWayToBoth()
    {
        var week = WeekOf.Boards(new WeekBoard(WeekOf.Chart(ChartType.Single, 21), [WeekOf.Row(1, Stranger, 990_000)]));

        var page = Open(week);
        Assert.Empty(page.FindAll(".wk-who"));
        var line = page.Find(".piu-openboard .wk-invite");
        Assert.Equal("Rivals and the players of your communities stand out on every board.", Words(line.QuerySelector("p")!));
        Assert.Equal(new[] { ("Rivals", "/Rivals"), ("Communities", "/Communities") }, line.QuerySelectorAll("a").Select(way => (Words(way), way.GetAttribute("href"))));

        Assert.Empty(Open(Week()).FindAll(".wk-invite"));
        Assert.Empty(Open(week with { FinishedOn = WeekOf.End.AddDays(-7) }).FindAll(".wk-invite"));
        Assert.Empty(Open(week, reader: null).FindAll(".wk-who"));
    }

    [Theory]
    [Trait("Verifies", "WEEKPAGE-012")]
    [MemberData(nameof(Addresses))]
    public void WhileAGroupIsPickedNoBoardNamesAnybodyFromOutsideIt(string address)
    {
        var page = Open(Week(), address);
        var inIt = ByAddress[address].Append(Me).ToArray();

        var boards = page.FindAll(".wk-boards .lies");
        Assert.Equal(4, boards.Count);
        foreach (var board in boards)
        {
            var named = Shown(board, ".piu-player > .name").Select(Words).ToArray();
            Assert.Empty(named.Except(inIt.Select(player => player.Name.ToString())));
            Assert.True(named.Length > 0 || Shown(board, ".piu-openplace").Any());
        }

        foreach (var outsider in Everybody.Except(inIt).Select(player => player.Name.ToString()))
        {
            Assert.DoesNotContain(page.FindAll(".wk-page *").Where(IsShown), part => part.ChildNodes.OfType<IText>().Any(text => text.Data.Contains(outsider, StringComparison.Ordinal)));
            Assert.DoesNotContain(page.FindAll(".wk-page *").Where(IsShown), part => part.Attributes.Any(attribute => attribute.Value.Contains(outsider, StringComparison.Ordinal)));
        }
    }

    [Fact]
    [Trait("Verifies", "WEEKPAGE-012")]
    public void AGroupsPlayersArePlacedAmongThemselvesWithTheirPlaceAmongEverybodyBesideIt()
    {
        var page = Open(Week(), "community=Example Crew");

        var board = page.Find(".wk-boards [data-key=s21]");
        Assert.Equal(new[] { "1 BothOne #3 overall", "2 CrewOne #4 overall", "3 PlayerSeven #7 overall" },
            Shown(board, ".row").Select(row => $"{Words(Shown(row, ".place").Single())} {Words(row.QuerySelector(".piu-player > .name")!)} {Words(Shown(row, ".cell").First()).Replace("Overall ", "")}"));
        Assert.Equal("3 of 8 players", Words(Shown(board, ".piu-eyebrow").Single()));
        Assert.Contains("first", Shown(board, ".row").First().ClassList);
        Assert.Equal(1, Shown(board, ".row.first").Count());
        Assert.Contains("--cols:4", board.QuerySelector(".piu-board")!.GetAttribute("style"));

        var everybodys = Open(Week()).Find(".wk-boards [data-key=s21]");
        Assert.Equal("Leaderboards: 8 players", Words(Shown(everybodys, ".piu-eyebrow").Single()));
        Assert.Equal(Enumerable.Range(1, 8).Select(place => $"{place}"), Shown(everybodys, ".row").Select(row => Words(Shown(row, ".place").Single())));
        Assert.DoesNotContain(Shown(everybodys, ".cell, .brief"), cell => Words(cell).Contains("overall", StringComparison.Ordinal));
        Assert.Contains("--cols:3", everybodys.QuerySelector(".piu-board")!.GetAttribute("style"));
    }

    [Theory]
    [Trait("Verifies", "WEEKPAGE-013")]
    [Trait("Verifies", "VISIBLE-005")]
    [InlineData("", "RivalOne rival, StrangerOne, BothOne both, CrewOne community, SecondOne community, StatesOne land, HiddenOne", "Rival, In your communities, Imported, United States")]
    [InlineData("who=rivals", "RivalOne, BothOne community", "In your communities, Imported")]
    [InlineData("community=Example Crew", "BothOne rival, CrewOne", "Rival, Imported")]
    [InlineData("who=country", "SecondOne community, StatesOne", "In your communities, Imported")]
    [InlineData("who=known", "RivalOne rival, BothOne both, CrewOne community, SecondOne community, StatesOne land", "Rival, In your communities, Imported, United States")]
    public void EachRowHasItsSignAndNeverTheOneOfTheGroupThatIsPickedAndTheKeyNamesTheOnesThatAreThere(string address, string rows, string key)
    {
        var board = Open(Week(), address).Find(".wk-boards [data-key=s21]");

        Assert.Equal(rows, string.Join(", ", Shown(board, ".row:not([data-mark=you])").Select(row =>
            $"{Words(row.QuerySelector(".piu-player > .name")!)} {row.GetAttribute("data-mark") ?? (row.HasAttribute("data-land") ? "land" : "")}".Trim())));
        Assert.Equal(key, string.Join(", ", Shown(board, ".piu-marks > span").Select(sign => sign.LastChild!.TextContent)));
        foreach (var row in Shown(board, ".row:not([data-mark=you])"))
        {
            var signs = Shown(row, ".who > .piu-sign").Select(sign => sign.ClassList.Contains("piu-land") ? "land" : sign.QuerySelector("svg")!.GetAttribute("aria-label")).ToArray();
            Assert.Equal(row.GetAttribute("data-mark") switch { "rival" => ["Rival"], "community" => ["In your communities"], "both" => ["Rival", "In your communities"], _ => row.HasAttribute("data-land") ? ["land"] : [] }, signs);
        }
    }

    [Fact]
    [Trait("Verifies", "WEEKPAGE-012")]
    [Trait("Verifies", "WEEKPAGE-013")]
    public void AboutAPrivatePlayerNobodyKnowsThePageSaysWhatItSaidBeforeThereWereGroups()
    {
        var page = Open(Week(), "who=country");

        var row = page.FindAll(".wk-boards [data-key=s21] .row").Single(each => each.QuerySelector(".piu-player > .name")!.TextContent == "HiddenOne");
        Assert.Equal("everyone", row.GetAttribute("data-whose"));
        Assert.Equal(new[] { "class", "data-whose", "hidden" }, row.Attributes.Select(attribute => attribute.Name).Order());
        Assert.Empty(row.QuerySelectorAll("a, .piu-sign, [data-whose], [data-looks]"));
        Assert.DoesNotContain(Hidden.Id.ToString(), page.Markup);
        Assert.DoesNotContain("#1234", page.Markup);
        Assert.Empty(Shown(Open(Week()).Find(".wk-side [data-key=d20]"), ".piu-sign"));
    }

    [Fact]
    [Trait("Verifies", "WEEKPAGE-013")]
    public void InTheDeckAChartHasTheSignOfTheClosestPersonYouKnowOnIt()
    {
        var everybodys = Open(Week());
        foreach (var deck in new[] { ".wk-bar .piu-deck", ".wk-side .piu-deck", "#wk-all .piu-deck" })
        {
            Assert.Equal(new[] { "rival", "", "", "" }, everybodys.FindAll($"{deck} .key").Select(SignOn));
            Assert.Equal(new[] { "community", "", "", "" }, Open(Week(), "who=rivals").FindAll($"{deck} .key").Select(SignOn));
            Assert.Equal(new[] { "rival", "", "", "" }, Open(Week(), "community=Example Crew").FindAll($"{deck} .key").Select(SignOn));
        }

        Assert.Empty(everybodys.FindAll(".piu-deck [data-kind=flag]"));
        Assert.DoesNotContain("United States", Words(everybodys.Find(".wk-side [data-key=s18]")));
    }

    [Fact]
    [Trait("Verifies", "WEEKPAGE-012")]
    [Trait("Verifies", "WEEKPAGE-014")]
    public void TheDeckCountsTheGroupAndAChartNobodyFromItIsOnStepsBackAndSaysSo()
    {
        var page = Open(Week(), "who=rivals");

        foreach (var deck in new[] { ".wk-bar .piu-deck", ".wk-side .piu-deck", "#wk-all .piu-deck" })
        {
            Assert.Equal(new[] { "some", "off", "off", "off" }, page.FindAll($"{deck} .key").Select(key => key.GetAttribute("data-is")));
            Assert.Equal(new[] { 3, 0, 0, 0 }, page.FindAll($"{deck} .key").Select(key => int.Parse(Shown(key, ".n").Single().ChildNodes.OfType<IText>().Single().Data, CultureInfo.InvariantCulture)));
            Assert.Contains("#3", Words(Shown(page.Find($"{deck} [data-key=s21]"), ".you").Single()));
            Assert.EndsWith("Rivals: nobody yet", Words(Shown(page.Find($"{deck} [data-key=d20]"), ".piu-hide").Single()));
        }

        Assert.Equal(new[] { "off" }, page.FindAll(".wk-boards .lies:not([data-key=s21])").Select(board => board.GetAttribute("data-is")).Distinct());
        Assert.Equal(new[] { "--n:3", "--n:0", "--n:0", "--n:0" }, page.FindAll(".piu-activity > i").Select(bar => bar.GetAttribute("style")));
        Assert.Equal("--most:6", page.Find(".piu-activity").GetAttribute("style"));
        Assert.Equal("--most:8", Open(Week()).Find(".piu-activity").GetAttribute("style"));
    }

    [Fact]
    [Trait("Verifies", "WEEKPAGE-014")]
    public void ItsBoardSaysThatNobodyFromTheGroupIsOnItHowManyEverybodyHasAndTheWayBackOrRecordWithoutAnybody()
    {
        var page = Open(Week(), "who=rivals", chart: "d20");

        Assert.Equal("d20", page.Find(".wk-boards [data-pos=now]").GetAttribute("data-key"));
        var place = Shown(page.Find(".wk-boards [data-key=d20]"), ".piu-openplace").Single();
        Assert.Equal("Rivals: nobody yet", Words(place.QuerySelector("b")!));
        Assert.Equal("Everyone: 2 players", Words(place.QuerySelector("p")!));
        Assert.Equal(("Show everyone", "/WeeklyCharts?chart=d20"), (Words(place.QuerySelector("[data-everyone]")!), place.QuerySelector("[data-everyone]")!.GetAttribute("href")));
        Assert.Equal("0 of 2 players", Words(Shown(page.Find(".wk-boards [data-key=d20]"), ".piu-eyebrow").Single()));
        Assert.Empty(Shown(page.Find(".wk-boards [data-key=d20]"), ".row, .piu-marks"));

        Assert.Equal("Everyone: 1 player", Words(Shown(page.Find(".wk-boards [data-key=s18]"), ".piu-openplace p").Single()));
        Assert.Equal("0 of 1 player", Words(Shown(page.Find(".wk-boards [data-key=s18]"), ".piu-eyebrow").Single()));

        var nobodys = Shown(page.Find(".wk-boards [data-key=s15]"), ".piu-openplace").Single();
        Assert.Equal("Rivals: nobody yet", Words(nobodys.QuerySelector("b")!));
        Assert.Equal("Record", Words(Assert.Single(nobodys.QuerySelectorAll("button, a"))));
        Assert.Null(nobodys.QuerySelector("p"));
        Assert.Equal("First place is open", Words(Shown(Open(Week()).Find(".wk-boards [data-key=s15]"), ".piu-openplace b").Single()));
    }

    [Theory]
    [Trait("Verifies", "WEEKPAGE-005")]
    [Trait("Verifies", "WEEKPAGE-012")]
    [InlineData("who=RIVALS", null, "Rivals", "s21")]
    [InlineData("community=example crew", null, "Example Crew", "s21")]
    [InlineData("who=country", null, "United States", "s21")]
    [InlineData("who=known", "s18", "People you know", "s18")]
    [InlineData("who=rivals", "s15", "Rivals", "s15")]
    [InlineData("community=Third Crew", null, "Everyone", "d20")]
    [InlineData("community=World", null, "Everyone", "d20")]
    [InlineData("who=anybody", null, "Everyone", "d20")]
    public void TheAddressPicksAGroupAndOneTheReaderIsNotInOpensEveryone(string address, string? chart, string picked, string open)
    {
        var page = Open(Week(), address, chart);

        Assert.Equal(picked, Words(page.Find(".wk-who [aria-current]")));
        Assert.Equal(open, page.Find(".wk-boards [data-pos=now]").GetAttribute("data-key"));
    }

    [Theory]
    [Trait("Verifies", "WEEKPAGE-012")]
    [InlineData("", "4 charts")]
    [InlineData("community=Example Crew", "Example Crew, 1 chart")]
    [InlineData("who=known", "People you know, 2 charts")]
    public void TheListOfAllChartsSaysHowManyTheGroupIsOnWithoutTheDailyStep(string address, string title)
    {
        var week = Week();
        var daily = new WeekBoard(WeekOf.Chart(ChartType.Single, 17), [WeekOf.Row(1, Clubmate, 940_000), WeekOf.Row(2, Stranger, 930_000)]);

        var page = Open(InTheGroups(week with { Daily = WeekOf.Daily(daily) }), address);

        Assert.Equal(title, Words(page.Find("#wk-all .piu-h2")));
        Assert.Equal("some", page.Find("#wk-all [data-key=daily]").GetAttribute("data-is"));
    }

    [Fact]
    [Trait("Verifies", "WEEKPAGE-012")]
    public void TheDailyStepSaysTheGroupsNumberBetweenItsNameAndItsTime()
    {
        var daily = new WeekBoard(WeekOf.Chart(ChartType.Single, 17), [WeekOf.Row(1, Clubmate, 940_000), WeekOf.Row(2, Stranger, 930_000)]);

        var page = Open(InTheGroups(Week() with { Daily = WeekOf.Daily(daily) }), "community=Example Crew", chart: "daily");

        Assert.Equal("Daily Step · 1 of 2 players · Weekly Charts: Hours Minutes Left left", Words(Shown(page.Find(".wk-boards [data-key=daily]"), ".piu-eyebrow").Single()));
    }

    [Fact]
    [Trait("Verifies", "WEEKPAGE-009")]
    [Trait("Verifies", "WEEKPAGE-012")]
    public void AFinishedWeekHasTheChipsTooAndTheirAddressesStayInIt()
    {
        var page = Open(Week() with { FinishedOn = new DateTimeOffset(2026, 11, 23, 5, 0, 6, TimeSpan.Zero), EndsAt = null }, "who=rivals", chart: "d20");

        Assert.Equal("/WeeklyCharts?week=2026-11-23&who=known", page.FindAll(".wk-who .piu-chip").Last().GetAttribute("href"));
        Assert.Equal("/WeeklyCharts?week=2026-11-23&chart=d20", Shown(page.Find(".wk-boards [data-key=d20]"), "[data-everyone]").Single().GetAttribute("href"));
        Assert.Empty(page.FindAll("[data-record]"));
        Assert.Equal(new[] { "Overall #1 overall", "Overall #3 overall", "Overall #7 overall" }, Shown(page.Find(".wk-boards [data-key=s21]"), ".cell[data-quiet]").Select(Words));
    }

    [Theory]
    [Trait("Verifies", "WEEKPAGE-022")]
    [InlineData("", "s21", "s21", 984_000, "984,000 is on the board, #7")]
    [InlineData("who=rivals", "s21", "s21", 984_000, "984,000 is on the board, #3")]
    [InlineData("who=rivals", "S21", "s21", 984_000, "984,000 is on the board, #3")]
    [InlineData("", "s21", "s21", 983_999, "")]
    [InlineData("", "s21", "d20", 984_000, "")]
    [InlineData("", "d20", "d20", 984_000, "")]
    [InlineData("", "daily", "s21", 984_000, "")]
    [InlineData("", "daily", "daily", 940_000, "940,000 is on the board, #1")]
    public void WhatWasRecordedIsSaidOnlyWhenItIsOnThatChartsBoardWithThePlaceThatShows(string address, string open, string recordedOn, int score, string says)
    {
        var week = Week() with { Daily = WeekOf.Daily(new WeekBoard(WeekOf.Chart(ChartType.Single, 17), [WeekOf.Row(1, Me, 940_000), WeekOf.Row(2, Stranger, 930_000)])) };
        week = InTheGroups(week);
        var chart = recordedOn == "daily" ? week.Daily!.Board.Chart : week.Boards.Single(board => board.Chart.DifficultyString.Equals(recordedOn, StringComparison.OrdinalIgnoreCase)).Chart;

        var page = Open(week, address, open, $"{chart.Id}.{score}");

        Assert.Equal(says, page.Find(".wk-page").GetAttribute("data-recorded"));
        Assert.False(Open(week, address, open).Find(".wk-page").HasAttribute("data-recorded"));
    }

    private static WeekView Week()
    {
        var s21 = new WeekBoard(WeekOf.Chart(ChartType.Single, 21), new[] { Rival, Stranger, Both, Clubmate, Second, Countryman, Me, Hidden }.Select((player, at) => WeekOf.Row(at + 1, player, 990_000 - at * 1_000, at: WeekOf.Friday.AddHours(-at))).ToArray(),
            new WeekStanding(7, new NextPlace(6, 1_001)));
        var d20 = new WeekBoard(WeekOf.Chart(ChartType.Double, 20), [WeekOf.Row(1, Stranger, 990_000), WeekOf.Row(2, Hidden, 980_000)]);
        var s18 = new WeekBoard(WeekOf.Chart(ChartType.Single, 18), [WeekOf.Row(1, Countryman, 990_000)]);
        return InTheGroups(WeekOf.Boards(d20, s21, s18, new WeekBoard(WeekOf.Chart(ChartType.Single, 15), [])) with { Boards = [s21, d20, s18, new WeekBoard(WeekOf.Chart(ChartType.Single, 15), [])] });
    }

    private static WeekView InTheGroups(WeekView week) => WeekOf.InGroups(week, Me, (WeekCrowd.Rivals, null, [Rival, Both]), (WeekCrowd.Community, "Example Crew", [Both, Clubmate]),
        (WeekCrowd.Community, "Second Crew", [Second]), (WeekCrowd.Country, null, [Second, Countryman]));

    private IRenderedComponent<WeekPage> Open(WeekView week, string address = "", string? chart = null, string? recorded = null) => Open(week, Me, address, chart, recorded);

    private IRenderedComponent<WeekPage> Open(WeekView week, User? reader, string address = "", string? chart = null, string? recorded = null)
    {
        string? Of(string name) => address.StartsWith($"{name}=", StringComparison.Ordinal) ? address[(name.Length + 1)..] : null;
        return RenderComponent<WeekPage>(page => page.Add(p => p.Week, week).Add(p => p.Mix, MixEnum.Phoenix2).Add(p => p.Theme, MixEnum.Phoenix2).Add(p => p.Now, WeekOf.Friday)
            .Add(p => p.Reader, reader).Add(p => p.Asked, chart).Add(p => p.Recorded, recorded).Add(p => p.Crowd, Of("who")).Add(p => p.Community, Of("community"))
            .Add(p => p.Flags, new[] { TheStates, "Peru", "Brazil" }.ToDictionary(country => (Name)country, country => new Uri($"https://piu.test/{country}.png"))));
    }

    private static string SignOn(IElement key) => Shown(key, ".piu-sign").Select(sign => sign.ClassList.Contains("piu-land") ? "land" : sign.QuerySelector("svg")!.GetAttribute("aria-label") == "Rival" ? "rival" : "community").SingleOrDefault() ?? "";

    private static bool IsShown(IElement part) => part.Closest("[hidden]") == null;

    private static IEnumerable<IElement> Shown(IElement within, string what) => within.QuerySelectorAll(what).Where(IsShown);

    private static string Words(IElement element) => string.Join(' ', element.TextContent.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
}
