using System.Text.Json;
using Bunit;
using ScoreTracker.Communities.Contracts;
using ScoreTracker.Domain.Records;
using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.SharedKernel.Enums;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class CommunityLatestTests : CommunityPageTestBase
{
    private static string[] Tabs(IRenderedFragment page) => page.FindAll(".piu-tabs > a").Select(tab => $"{Words(tab)}>{tab.GetAttribute("href")}{(tab.HasAttribute("aria-current") ? " (on)" : "")}").ToArray();

    [Fact]
    [Trait("Verifies", "CBOARD-019")]
    public void TheBrowserGetsEverySessionOfFourWeeksWithItsDaysAndWhatTheWholeCommunityDidOnEach()
    {
        var (first, second, hidden) = (Player("PlayerOne", 16_000, country: "Brazil"), Player("PlayerTwo", 15_000), Player("PlayerHidden", 14_000, isPublic: false));
        Community(Crew, members: [first, second, hidden]);
        Played(Crew, played: 3, titles: 2, pumbility: 1_296.4, today: 1);
        Session(first, Now.AddDays(-20), passes: 7);
        Session(second, Now.AddHours(-2), passes: 4);
        Session(first, Now.AddHours(-1), titles: 1, wins: new SignificantWin(WinKind.BigTitle, TitleName: "[S] ADVANCED LV.7"));
        Session(hidden, Now.AddMinutes(-5));

        var page = Open();
        var numbers = Numbers(page);

        Assert.Equal([0, 1, 0], numbers.GetProperty("sessions").EnumerateArray().Select(session => session[0].GetInt32()));
        Assert.Equal(["PlayerOne", "PlayerTwo"], numbers.GetProperty("people").EnumerateArray().Select(player => player[0].GetString()));
        Assert.Equal((0, -1), (numbers.GetProperty("people")[0][4].GetInt32(), numbers.GetProperty("people")[1][4].GetInt32()));
        Assert.Equal(["Brazil", "https://example.invalid/Brazil.png"], numbers.GetProperty("countries")[0].EnumerateArray().Select(each => each.GetString()));
        Assert.Equal(28, numbers.GetProperty("days").GetArrayLength());
        Assert.Equal("""[3,2,[1296,"1,296"],0,0,0]""", numbers.GetProperty("days")[0].GetRawText());
        Assert.Equal("[0,0,0,0,0,0]", numbers.GetProperty("days")[27].GetRawText());
        Assert.Equal(["+2", "Communities:  titles"], numbers.GetProperty("week").GetProperty("Titles").EnumerateArray().Select(each => each.GetString()));
        Assert.Equal(["Communities: 3 played", "Communities: +2 titles", "+1,296 PUMBILITY", null, null, null], numbers.GetProperty("lately").EnumerateArray().Select(each => each.GetString()));
        Assert.DoesNotContain(hidden.ToString(), page.Markup);
    }

    [Fact]
    [Trait("Verifies", "CBOARD-019")]
    public void EachTabHasItsAddressAndLatestOpensByItsOwn()
    {
        Community(Crew, members: Player("PlayerOne", 16_000));

        Assert.Equal(["Ranking>/Community/Leaderboard?CommunityName=Example+Crew (on)", "Communities: Latest>/Community/Leaderboard?CommunityName=Example+Crew&Tab=Latest", "Members>/Community/Members?CommunityName=Example+Crew"], Tabs(Open()));
        var page = Open(more: "&Tab=Latest");
        Assert.EndsWith("&Tab=Latest (on)", Tabs(page)[1]);
        Assert.Equal("latest", page.Find(".cm-body").GetAttribute("data-on"));
        Assert.Empty(page.FindAll("[data-cm-roster]"));
    }

    [Theory]
    [InlineData(8, true)]
    [InlineData(9, false)]
    [Trait("Verifies", "CBOARD-019")]
    public void TheDaysAreThereToPickUnlessEverybodyHasALineOfTheirOwn(int many, bool isFew)
    {
        var players = Enumerable.Range(1, many).Select(i => Player($"Player{i}", 16_000 - i)).ToArray();
        Community(Crew, members: players);
        Session(players[0], Now.AddHours(-1));

        var page = Open();

        Assert.Equal(isFew, page.Find(".cm-latedays").HasAttribute("hidden"));
        Assert.Equal("2026-12-22", page.Find(".cm-latedays > .piu-daybars").GetAttribute("data-today"));
    }

    [Fact]
    [Trait("Verifies", "CBOARD-019")]
    public void WhereNobodyPlayedTheTabSaysWhatTheNextSessionDoes()
    {
        Community(Crew, members: Player("PlayerOne", 16_000));

        var latest = Open().Find("[data-cm-part=latest]");

        Assert.Equal("The next session here is the first on this page, and it turns the lights on.", Words(latest.QuerySelector("p")));
        Assert.Empty(latest.QuerySelectorAll("[data-cm-feed], .piu-daybars"));
    }

    [Fact]
    [Trait("Verifies", "CBOARD-019")]
    public void WhereOnlyAPrivatePlayerPlayedTheTabSaysNoMoreAndNoLessThanTheNumberBesideIt()
    {
        var (seen, hidden) = (Player("PlayerOne", 16_000), Player("PlayerHidden", 15_000, isPublic: false));
        Community(Crew, members: [seen, hidden]);
        Played(Crew, played: 1, passes: 6, today: 1);
        Session(hidden, Now.AddHours(-2), passes: 6);

        var page = Open();
        var latest = page.Find("[data-cm-part=latest]");

        Assert.Equal("Communities: 1 played (one)", Words(latest.QuerySelector("p")));
        Assert.StartsWith("1 ", Words(page.Find(".piu-statpicks [data-of=Played]")));
        Assert.DoesNotContain("PlayerHidden", page.Markup);
        Assert.DoesNotContain(hidden.ToString(), page.Markup);
    }

    [Fact]
    [Trait("Verifies", "CBOARD-003")]
    public void AMixThatKeepsNoSessionsHasNoLatestToShow()
    {
        Mix = MixEnum.XX;
        Community(Crew, members: Player("PlayerNine", legacy: new LegacyScoreTotals(Guid.Empty, 2_000, 3, 40, 30, 4, 3, 2, 1)));

        var page = Open(more: "&Tab=Latest");

        Assert.Equal(["Ranking", "Members"], page.FindAll(".piu-tabs > a").Select(Words));
        Assert.Equal("ranking", page.Find(".cm-body").GetAttribute("data-on"));
        Assert.Empty(page.FindAll("[data-cm-part=latest]"));
    }

    [Fact]
    [Trait("Verifies", "CBOARD-015")]
    public void AStatOfAnOlderDayIsThereForThatDayAndNotForTheWeek()
    {
        var player = Player("PlayerOne", 16_000);
        Community(Crew, members: player);
        Session(player, Now.AddDays(-12));
        PlayedOn(Crew, 12, played: 1, titles: 1);

        var page = Open();

        Assert.Equal(["Played", "Titles"], page.FindAll(".piu-statpicks li > button").Select(stat => stat.GetAttribute("data-of")));
        Assert.True(page.Find(".piu-statpicks [data-of=Titles]").HasAttribute("data-none"));
        Assert.Equal(JsonValueKind.Null, Numbers(page).GetProperty("week").GetProperty("Titles")[0].ValueKind);
    }
}
