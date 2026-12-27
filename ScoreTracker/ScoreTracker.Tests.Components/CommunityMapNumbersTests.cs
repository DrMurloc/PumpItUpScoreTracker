using System.Text.Json;
using Bunit;
using Moq;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web.Components.CommunityMap;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class CommunityMapNumbersTests : CommunityMapTestBase
{
    private const string Stranger = "<img src=x onerror=alert(1)>\"'</script>";

    private static readonly double[] ATitle = [1, 1, 12.345, 3, 0, 0];

    private static JsonElement[] Sessions(IRenderedFragment page) => Numbers(page).GetProperty("sessions").EnumerateArray().ToArray();

    private static JsonElement[] People(IRenderedFragment page) => Numbers(page).GetProperty("people").EnumerateArray().ToArray();

    [Fact]
    [Trait("Verifies", "CMAP-005")]
    public void EachPlaceAndCommunityHasItsSumAndItsLightsForTheWeekAndEachDay()
    {
        Add("World", 400, Of(played: 3, titles: 1234, pumbility: 7.49));

        var world = Group(Open(), "world");

        Assert.Equal("[[3,0,3],[1234,0,3],[7.49,0,3,0,\"7.4\"],0,0,0]", world.GetProperty("now").GetRawText());
        Assert.Equal(28, world.GetProperty("days").GetArrayLength());
        Assert.Equal("0", world.GetProperty("days")[5].GetRawText());
    }

    [Fact]
    public void AStrangersNameIsWordsWhereverItStands()
    {
        SignIn();
        Add("World", 400);
        Add(Stranger, role: CommunityRole.Member);
        Latest = [Session(Stranger, Now, ["World"])];

        var page = Open("/Communities");

        Assert.Empty(page.FindAll("img[src=x]"));
        Assert.Equal(Stranger, People(page)[0][0].GetString());
        Assert.DoesNotContain("<img src=x", page.Find("[data-cm-numbers]").GetAttribute("data-cm-numbers"));
        Assert.Equal(3, page.FindAll(".cm-mine .name, .cm-name, .cm-card h2 > a").Count(name => name.TextContent == Stranger));
    }

    [Fact]
    public void APrivatePlayersSessionHasNoWayToThemButTheReadersOwnHas()
    {
        SignIn(isPublic: false, country: "Peru");
        Add("World", 400);
        Add("Example Crew", role: CommunityRole.Member);
        var fellow = Guid.NewGuid();
        Latest = [Session("PlayerOne", Now.AddHours(-1), ["Example Crew"], ATitle, false, id: fellow), Session("NIGHTJAR", Now.AddHours(-2), ["Example Crew"], ATitle, false, id: MyId)];

        var page = Open();

        Assert.Equal([JsonValueKind.Null, JsonValueKind.String], People(page).Select(person => person[2].ValueKind));
        Assert.DoesNotContain(fellow.ToString(), page.Markup);
        Assert.Equal(1, Numbers(page).GetProperty("you").GetInt32());
    }

    [Fact]
    [Trait("Verifies", "CMAP-011")]
    public void ASessionBringsTheLineOfEachStatItsWinsTell()
    {
        SignIn();
        Add("World", 400);
        var chart = new Chart(Guid.NewGuid(), MixEnum.Phoenix2, new Song("Conflict", SongType.Arcade, new Uri("https://example.invalid/conflict.png"), TimeSpan.FromMinutes(2), "Artist", null), ChartType.Single, 20, MixEnum.Phoenix2, null, 20);
        Mediator.Setup(m => m.Send(It.IsAny<GetChartsQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync([chart]);
        Latest =
        [
            Session("PlayerOne", Now.AddHours(-1), ["World"], [1, 1, 40, 3, 1, 1], wins:
            [
                new SignificantWin(WinKind.BigTitle, TitleName: "[S] ADVANCED LV.7"), new SignificantWin(WinKind.TopPumbility, chart.Id, "Conflict", "S20", Rank: 3),
                new SignificantWin(WinKind.FolderComplete, Difficulty: "S17"), new SignificantWin(WinKind.PumbilityLevelUp, Rank: 17, PoolValue: 16_200)
            ])
        ];

        var page = Open();

        var lines = Sessions(page)[0][4];
        string LineFor(string stat) => page.Find($"[data-cm-pattern=line-{lines.GetProperty(stat).GetInt32()}]").TextContent.Trim();
        Assert.EndsWith("#3 PUMBILITY · Conflict", LineFor("Played"));
        Assert.Equal("[S] ADVANCED LV.7", LineFor("Titles"));
        Assert.Equal("Communities: Cleared S17", LineFor("Folders"));
        Assert.Contains("Communities: Reached PLATINUM LV.2", LineFor("Levels"));
    }

    [Fact]
    [Trait("Verifies", "CMAP-001")]
    public void WithoutAWinTheReaderMayReadThereAreCountsAndNoLine()
    {
        Add("World", 400);
        Latest = [Session("PlayerOne", Now.AddHours(-1), ["World"], ATitle)];

        var page = Open();

        Assert.Equal("[1,1,\"12\",3,0,0]", Sessions(page)[0][3].GetRawText());
        Assert.Equal("{}", Sessions(page)[0][4].GetRawText());
        Assert.Empty(page.FindAll("[data-cm-pattern^=line]"));
    }

    [Fact]
    public void OnlyTheSessionsTheTickerAndTheCardsCanShowAreHandedOver()
    {
        Add("World", 400);
        Add("Example Crew", 60);
        Latest = Enumerable.Range(0, 60).Select(i => Session($"Player{i:00}", Now.AddMinutes(-i), i < 30 ? ["World"] : ["World", "Example Crew"]))
            .Concat(Enumerable.Range(0, 9).Select(i => Session("Player00", Now.AddMinutes(-100 - i), ["World"])))
            .Concat(Enumerable.Range(0, 9).Select(i => Session($"Old{i}", Now.AddDays(-9).AddMinutes(-i), ["World"]))).ToArray();

        var page = Open();

        Assert.Equal(24 + 6 + 6, Sessions(page).Length);
        Assert.Equal(24, Sessions(page).Count(session => session.GetArrayLength() == 5 && session[4].ValueKind == JsonValueKind.Object));
        Assert.Equal(10, People(page)[0][6].GetInt32());
    }

    [Fact]
    [Trait("Verifies", "CMAP-008")]
    public void ACardKnowsHowManyMoreFacesThereAre()
    {
        Add("World", 400);
        Add("Example Crew", 60, Of(played: 40));
        Latest = Enumerable.Range(0, 17).Select(i => Session($"Player{i:00}", Now.AddMinutes(-i), ["Example Crew"])).ToArray();

        var crew = Numbers(Open()).GetProperty("groups").EnumerateArray().Single(group => group.GetProperty("name").GetString() == "Example Crew");

        Assert.Equal(17, crew.GetProperty("now")[0][3].GetInt32());
    }

    [Fact]
    public void AFirstImportIsOneAndNamesNoPasses()
    {
        Add("World", 400);
        Latest = [Session("PlayerOne", Now, ["World"], [1, 0, 0, 0, 0, 0], isFirst: true)];

        Assert.Equal(JsonValueKind.Null, Sessions(Open())[0][2].ValueKind);
    }

    [Fact]
    public void EveryPlaceHasItsLettersAndEveryClockAZone()
    {
        Assert.All(Places.All, place => Assert.InRange(PlaceSigns.LettersOf(place).Length, 2, 2));
        var countries = Places.All.Where(place => place.IsCountry).ToArray();
        Assert.Equal(countries.Length, countries.Select(PlaceSigns.LettersOf).Distinct().Count());
        Assert.Equal(["United Nations"], countries.Where(place => PlaceSigns.ClockOf(place) == null).Select(place => place.Name));
        Assert.All(countries.Select(PlaceSigns.ClockOf).OfType<CityClock>(), clock => Assert.NotNull(TimeZoneInfo.FindSystemTimeZoneById(clock.Zone)));
    }
}
