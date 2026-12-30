using Bunit;
using Microsoft.AspNetCore.Components.Web;
using Moq;
using ScoreTracker.Communities.Contracts;
using ScoreTracker.Communities.Contracts.Commands;
using ScoreTracker.Communities.Contracts.Queries;
using ScoreTracker.Components;
using ScoreTracker.Domain.Exceptions;
using ScoreTracker.Domain.Models;
using ScoreTracker.Leaderboards.Contracts;
using ScoreTracker.Leaderboards.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class CommunityMapPageTests : CommunityMapTestBase
{
    private const string UnitedStates = Places.UnitedStates;

    private static string[] OnTheMap(IRenderedFragment page, string level = "") =>
        page.FindAll($".places[data-level=\"{level}\"] [data-of]").Select(place => place.GetAttribute("data-of")!).ToArray();

    private static string[] Yours(IRenderedFragment page) =>
        page.FindAll(".cm-mine .words").Select(words => string.Join(" ", words.TextContent.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))).ToArray();

    [Fact]
    [Trait("Verifies", "CMAP-001")]
    public void AVisitorSeesEverythingAndIsOfferedToSignInAndNoPartOfAMember()
    {
        Add("World", 400, Of(played: 2));
        Add("Peru", 12);
        Add("Latin America", 12);
        Add("Example Crew");

        var page = Open();

        Assert.Equal("Every light is a player. Sign in to find yours.", page.Find(".piu-askbar p").TextContent);
        Assert.Equal("/Login?returnUrl=%2FCommunities", page.Find(".piu-askbar a").GetAttribute("href"));
        foreach (var part in new[] { "[data-cm-lede]", ".piu-statpicks", ".piu-lightmap", ".piu-daybars", "[data-cm-tick]", ".cm-row" }) Assert.Single(page.FindAll(part));
        page.HasWhatItsScriptLooksFor("[data-cm] [data-cm-map].piu-lightmap", "[data-cm-stats] [data-cm-covers]", "[data-cm-stats] [data-cm-rank=world]", "[data-cm-now] [data-cm-tick]", "[data-cm-days]", "[data-cm-aloud]");
        Assert.Contains("./js/community-map.js", JSInterop.Invocations["import"].Select(script => script.Arguments[0]));
        Assert.Empty(page.FindAll("[data-cm-make], .cm-mine"));
        Assert.All(page.FindAll("[data-cm-card]"), card => Assert.Empty(Buttons(card)));
        Assert.DoesNotContain("Join", page.Find(".cm-row").TextContent);
        Mediator.Verify(m => m.Send(It.IsAny<GetPlayerStandingsQuery>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Theory]
    [InlineData(MixEnum.Phoenix2, "Played,Titles,Pumbility,Passes,Folders,Levels")]
    [InlineData(MixEnum.Phoenix, "Played,Titles,Pumbility,Passes,Folders,Levels")]
    [InlineData(MixEnum.Prime2, "Played,Passes,Folders")]
    [Trait("Verifies", "CMAP-005")]
    public void EveryNumberIsTheMixesAndOneWithoutPumbilityHasNoTitlesPumbilityOrLevels(MixEnum mix, string stats)
    {
        Mix = mix;
        SignIn();
        Add("World", activity: Of(played: 3));

        var page = Open();

        Assert.Equal(stats, string.Join(",", page.FindAll(".piu-statpicks [data-of]").Select(stat => stat.GetAttribute("data-of"))));
        Assert.Equal(mix == MixEnum.Prime2 ? 6 : 9, page.FindAll("[data-cm-order] option").Count);
        Mediator.Verify(m => m.Send(new GetActivityEverywhereQuery(mix), It.IsAny<CancellationToken>()), Times.Once);
        Mediator.Verify(m => m.Send(new GetLatestSessionsQuery(mix, null), It.IsAny<CancellationToken>()), Times.Once);
        Mediator.Verify(m => m.Send(new GetPlayerStandingsQuery(mix, MyId), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public void AMixWithoutAnySessionHasADarkMapThatSaysWhyAndOffersNoNumbers()
    {
        Mix = MixEnum.XX;
        SignIn(isPublic: false);
        Add("World", 400);
        Add("Example Crew");

        var page = Open();

        Assert.Equal("No sessions recorded yet.", page.Find(".piu-lede").TextContent);
        Assert.Empty(page.FindAll(".piu-daybars, .piu-statpicks [data-of], .cm-row .lit > *"));
        Assert.DoesNotContain("in the last 7 days", page.Find(".cm-all").TextContent);
        Assert.Single(page.FindAll(".piu-lightmap"));
    }

    [Fact]
    [Trait("Verifies", "CMAP-002")]
    public void TheMapOpensOnTheBigPlacesAndLeavesOutWhereNobodyLives()
    {
        Add("World", 400);
        foreach (var place in new[] { UnitedStates, "Canada", "Latin America", "Europe", "Middle East and Africa", "Asia", "Oceania", "United Nations" }) Add(place, place.Length);
        Add("Nepal", 4);
        Add("Mongolia", 0);
        Add("Oregon", 2);
        NotSet = new CountedPlayersRecord(9, Of());

        var page = Open();

        Assert.Equal([UnitedStates, "Middle East and Africa", "United Nations", "Latin America", "Oceania", "Canada", "Europe", "Asia"], OnTheMap(page));
        Assert.Equal(["Nepal"], OnTheMap(page, "Asia"));
        Assert.Equal(["Oregon", "not-set"], OnTheMap(page, UnitedStates));
        Assert.Equal(50, page.FindAll($".places[data-level=\"{UnitedStates}\"] > [data-letters]").Count);
        Assert.Contains("United States, 24 members", page.Find($"[data-of=\"{UnitedStates}\"]").TextContent);
    }

    [Theory]
    [InlineData("/Communities?place=Europe", "Europe")]
    [InlineData("/Communities?place=united+states+of+america", UnitedStates)]
    [InlineData("/Communities?place=Spain", null)]
    [InlineData("/Communities?place=Atlantis%22%3E%3Cscript%3E", null)]
    [InlineData("/Communities", null)]
    [Trait("Verifies", "CMAP-003")]
    public void TheAddressOpensThePlaceAndAMadeUpOneTheWorld(string address, string? place)
    {
        Add("World", 400);
        Add("Europe", 9);
        Add("Spain", 9);
        Add(UnitedStates, 9);
        Add("Oregon", 9);

        var page = Open(address);

        Assert.Equal(place, page.Find("[data-cm]").GetAttribute("data-cm-inside"));
        Assert.Equal(place ?? "", page.FindAll(".piu-lightmap > .places").Single(level => !level.HasAttribute("hidden")).GetAttribute("data-level"));
        Assert.DoesNotContain("Atlantis", page.Markup);
    }

    [Fact]
    [Trait("Verifies", "CMAP-004")]
    public void AcrossFromTheStatsIsTheWayToTheRankingOfWhereTheReaderIs()
    {
        SignIn(country: UnitedStates);
        Add("World", 400);
        Add("Europe (Region)", 9);
        Add("Spain", 9);
        Add(UnitedStates, 9, role: CommunityRole.Member, yours: new BoardPlaceRecord(10, 157));
        Add("Oregon", 9);
        MyPlaceInWorld = new PlayerPlace(LeaderboardKind.Pumbility, 64, 900, 17_737.55);

        var page = Open("/Communities?place=Europe");

        Assert.Equal([("/Leaderboards/Rankings", "World ranking#64", true), ("/Community/Leaderboard?CommunityName=Europe+(Region)", "Europe Ranking", false),
                ("/Community/Leaderboard?CommunityName=United+States+of+America", "United States Ranking#10", true)],
            page.FindAll("[data-cm-rank]").Select(way => (way.GetAttribute("href")!, way.TextContent, way.HasAttribute("hidden"))));
    }

    [Fact]
    [Trait("Verifies", "CMAP-007")]
    public void AtTheFootWorldIsFirstThenYoursThenWhoeverPlayedLastEachWithWhereItsMembersLive()
    {
        SignIn();
        Add("World", 400);
        Add("Quiet Crew", last: Now.AddDays(-9));
        Add("Busy Crew", last: Now.AddMinutes(-5), homes: new Dictionary<string, int> { ["Peru"] = 3, ["Latin America"] = 3, [UnitedStates] = 6, ["Oregon"] = 2 });
        Add("My Crew", role: CommunityRole.Member, last: Now.AddDays(-20));

        var page = Open();

        Assert.Equal(["World", "My Crew", "Busy Crew", "Quiet Crew"], page.FindAll(".piu-lightmap .row .name").Select(name => name.TextContent));
        var homes = page.FindAll(".piu-lightmap .row [data-homes]")[1].GetAttribute("data-homes");
        Assert.Contains("\"Peru\":3", homes);
        Assert.Contains("\"not-set\":4", homes);
    }

    [Theory]
    [InlineData("Spain", "", false, "Join as guest")]
    [InlineData("Europe", "", false, "Join as guest")]
    [InlineData("Oregon", "", false, "Join as guest")]
    [InlineData("Spain", "guest", false, "Leave")]
    [InlineData("Spain", "creator as a guest", false, "")]
    [InlineData("Peru", "home", false, "")]
    [InlineData("Latin America", "home", false, "")]
    [InlineData("Public Crew", "", false, "Join")]
    [InlineData("Invite Crew", "", false, "")]
    [InlineData("Public Crew", "member", false, "Leave")]
    [InlineData("Invite Crew", "admin", false, "Leave")]
    [InlineData("Public Crew", "creator", false, "")]
    [InlineData("World", "", false, "")]
    [InlineData("World", "", true, "Join by going public")]
    [Trait("Verifies", "CMAP-008")]
    [Trait("Verifies", "CMAP-009")]
    public void ACardOffersWhatTheReaderMayDoThere(string name, string standing, bool isPrivate, string offered)
    {
        SignIn(!isPrivate, "Peru");
        CommunityRole? role = standing switch { "" => null, "admin" => CommunityRole.Admin, "creator" or "creator as a guest" => CommunityRole.Creator, _ => CommunityRole.Member };
        Add(name, privacy: name == "Invite Crew" ? CommunityPrivacyType.PublicWithCode : CommunityPrivacyType.Public, role: role, isAGuest: standing.EndsWith("guest"));

        var card = Card(Open(), name);

        Assert.Equal(offered.Length == 0 ? [] : [offered], Buttons(card));
    }

    [Fact]
    [Trait("Verifies", "CMAP-008")]
    public void ACardSaysWhatItIsWhoLivesThereAndTheReadersPlaceOnItsRanking()
    {
        SignIn();
        Add("Spain (Region)", 1);
        Take("Spain (Region)");
        Add("Spain", 1224, guests: 11, role: CommunityRole.Member, isAGuest: true);
        Add("Europe", 1224, guests: 1);
        Add("Example Crew", 1, privacy: CommunityPrivacyType.PublicWithCode, role: CommunityRole.Admin, yours: new BoardPlaceRecord(5, 64));
        Add(UnitedStates, 3);
        Add("Oregon", 1);
        NotSet = new CountedPlayersRecord(2, Of());

        var page = Open();

        string Facts(string name) => string.Join(" ", Card(page, name).QuerySelector(".top > p")!.TextContent.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        Assert.Equal("1,224 members, 11 guests · Guest", Facts("Spain"));
        Assert.Equal("Europe/Madrid", Card(page, "Spain").GetAttribute("data-cm-zone"));
        Assert.Equal("1,224 members, 1 guest · 1 country", Facts("Europe"));
        Assert.Equal("1 member · Invite Required · Communities: Admin", Facts("Example Crew"));
        Assert.Equal("1 member · United States", Facts("Oregon"));
        Assert.Equal("2 players in the United States", Facts("Not set"));
        var ranking = Card(page, "Example Crew").QuerySelector("a.piu-btn")!;
        Assert.Equal(("Ranking · #5", "Ranking, you’re #5 of 64"), (ranking.TextContent, ranking.GetAttribute("aria-label")));
        Assert.Equal("Ranking of Spain", Card(page, "Spain").QuerySelector("a.piu-btn")!.GetAttribute("aria-label"));
        Assert.Empty(Card(page, "Not set").QuerySelectorAll("a, .piu-actions"));
        Assert.Contains("haven’t picked a state", Card(page, "Not set").TextContent);
    }

    [Fact]
    [Trait("Verifies", "CMAP-008")]
    public async Task JoiningAsAGuestSaysSoAndThePageTurnsToThePlaceWithItsNewNumbers()
    {
        SignIn(country: "Peru");
        Add("World", 400);
        Add("Europe", 9);
        var spain = Add("Spain", 9);
        Mediator.Setup(m => m.Send(It.IsAny<JoinCommunityCommand>(), It.IsAny<CancellationToken>())).Callback(() =>
        {
            Take("Spain");
            Add("Spain", 9, role: CommunityRole.Member, isAGuest: true);
        }).Returns(Task.CompletedTask);
        var page = Open();
        Assert.Equal(["Peru 1 member"], Yours(page));

        await Card(page, "Spain").QuerySelector(".piu-actions .piu-btn")!.ClickAsync(new MouseEventArgs());

        Mediator.Verify(m => m.Send(new JoinCommunityCommand(spain.Name, null), It.IsAny<CancellationToken>()), Times.Once);
        Assert.Equal(["Peru 1 member", "Spain Guest"], Yours(page));
        Assert.Equal((1, "Spain"), (Numbers(page).GetProperty("turn").GetProperty("number").GetInt32(), Numbers(page).GetProperty("turn").GetProperty("to").GetString()));
        Assert.Contains("You’re a guest in Spain. Your light stays at home.", Said());
    }

    [Fact]
    [Trait("Verifies", "CMAP-013")]
    public async Task AJoinTheServerRefusesSaysSoAndLeavesEverythingAsItWas()
    {
        SignIn();
        Add("World", 400);
        Add("Example Crew");
        Mediator.Setup(m => m.Send(It.IsAny<JoinCommunityCommand>(), It.IsAny<CancellationToken>())).ThrowsAsync(new DeniedFromCommunityException("Banned"));
        var page = Open();

        await Card(page, "Example Crew").QuerySelector(".piu-actions .piu-btn")!.ClickAsync(new MouseEventArgs());

        Assert.Equal(["There was an error while joining the community"], Said());
        Assert.Equal(["Join"], Buttons(Card(page, "Example Crew")));
        Assert.Empty(Yours(page));
        Assert.Equal(0, Numbers(page).GetProperty("turn").GetProperty("number").GetInt32());
    }

    [Fact]
    [Trait("Verifies", "CMAP-013")]
    public async Task LeavingAsksFirstAndSaysWhenItFails()
    {
        SignIn();
        Add("World", 400);
        Add("Example Crew", privacy: CommunityPrivacyType.PublicWithCode, role: CommunityRole.Member);
        Mediator.Setup(m => m.Send(It.IsAny<LeaveCommunityCommand>(), It.IsAny<CancellationToken>())).ThrowsAsync(new InvalidOperationException("no"));
        var page = Open();
        var asks = Card(page, "Example Crew").QuerySelector(".piu-confirm")!;

        await asks.QuerySelector("[data-yes]")!.ClickAsync(new MouseEventArgs());

        Assert.Contains("Leave Example Crew?You’ll need an invite link to come back.There was an error while leaving the community", asks.TextContent);
        Assert.StartsWith("failed", Card(page, "Example Crew").QuerySelector(".piu-confirm")!.GetAttribute("data-answer"));
        Assert.Single(Yours(page));
        Assert.Empty(Said());
    }

    [Fact]
    [Trait("Verifies", "CMAP-008")]
    public async Task LeavingAPrivateCommunityTakesItsCardAway()
    {
        SignIn();
        Add("World", 400);
        Add("Example Crew", privacy: CommunityPrivacyType.Private, role: CommunityRole.Member);
        Mediator.Setup(m => m.Send(It.IsAny<LeaveCommunityCommand>(), It.IsAny<CancellationToken>())).Callback(() => Take("Example Crew")).Returns(Task.CompletedTask);
        var page = Open();

        await Card(page, "Example Crew").QuerySelector("[data-yes]")!.ClickAsync(new MouseEventArgs());

        Assert.DoesNotContain(page.FindAll("[data-cm-card]"), card => card.GetAttribute("aria-label") == "Example Crew");
        Assert.Equal(System.Text.Json.JsonValueKind.Null, Numbers(page).GetProperty("turn").GetProperty("to").ValueKind);
        Assert.Equal(["You’ve left Example Crew."], Said());
    }

    [Theory]
    [InlineData(17_737.55, "Your PUMBILITY is 17,738.")]
    [InlineData(0, null)]
    [Trait("Verifies", "CMAP-009")]
    public void WorldsCardHasTheReadersPumbilityWhenThereIsAny(double pumbility, string? says)
    {
        SignIn();
        Add("World", 1066);
        MyPlaceInWorld = new PlayerPlace(LeaderboardKind.Pumbility, pumbility > 0 ? 64 : null, 900, pumbility);

        var card = Card(Open(), "World");

        Assert.Equal(says, card.QuerySelector(".yours")?.TextContent);
        Assert.Contains("1,066 members · Communities: Everyone who has gone public", card.TextContent);
        Assert.Equal(("/Leaderboards/Rankings", pumbility > 0 ? "Ranking · #64" : "Ranking"), (card.QuerySelector("a.piu-btn")!.GetAttribute("href"), card.QuerySelector("a.piu-btn")!.TextContent));
    }

    [Fact]
    [Trait("Verifies", "CMAP-010")]
    public void YoursAreOnePressFromTheirRankingWithTheReadersPlaceOrGuest()
    {
        SignIn(country: UnitedStates, state: "WA");
        Add("World", 400, role: CommunityRole.Member);
        Add("Somebody Else’s");
        Add("Example Crew", 108, role: CommunityRole.Member, yours: new BoardPlaceRecord(5, 76), last: Now.AddHours(-3));
        Add("Late Crew", 1, role: CommunityRole.Creator, last: Now.AddMinutes(-3));
        Add("Oregon", 4, role: CommunityRole.Member, isAGuest: true);
        Add("Washington", 7, role: CommunityRole.Member, yours: new BoardPlaceRecord(1, 4));
        Add(UnitedStates, 224, role: CommunityRole.Member, yours: new BoardPlaceRecord(10, 157));

        var page = Open();

        Assert.Equal(["Late Crew 1 member", "Example Crew #5of 76", "United States #10of 157", "Washington #1of 4", "Oregon Guest"], Yours(page));
        Assert.Equal("/Community/Leaderboard?CommunityName=Example+Crew", page.FindAll("a.cm-mine")[1].GetAttribute("href"));
        page.HasWhatItsScriptLooksFor("a.cm-mine > canvas[data-cm-disc]", "a.cm-mine .note [data-cm-lit-of]");
        Assert.Equal("Washington", page.Find(".piu-lightmap").GetAttribute("data-you"));
        Assert.Equal([true, true, true, true, false], page.FindAll(".cm-mine canvas").Select(disc => disc.HasAttribute("data-you")));
    }

    [Theory]
    [InlineData("Example Crew", true)]
    [InlineData("", false)]
    [InlineData("   ", false)]
    public async Task CreatingACommunityPutsItAmongYoursAndTurnsToIt(string name, bool isMade)
    {
        SignIn();
        Add("World", 400);
        Mediator.Setup(m => m.Send(It.IsAny<CreateCommunityCommand>(), It.IsAny<CancellationToken>()))
            .Callback(() => Add(name.Trim(), 1, privacy: CommunityPrivacyType.PublicWithCode, role: CommunityRole.Creator)).Returns(Task.CompletedTask);
        var page = Open();
        await page.Find("#create-community input[type=text]").ChangeAsync(new() { Value = name });

        await page.FindAll("#create-community .foot .piu-btn")[1].ClickAsync(new MouseEventArgs());

        Mediator.Verify(m => m.Send(It.IsAny<CreateCommunityCommand>(), It.IsAny<CancellationToken>()), isMade ? Times.Once : Times.Never);
        if (isMade)
        {
            Mediator.Verify(m => m.Send(new CreateCommunityCommand(name, CommunityPrivacyType.PublicWithCode), It.IsAny<CancellationToken>()));
            Assert.Equal(["Example Crew 1 member"], Yours(page));
            Assert.Equal(Group(page, page.FindAll(".piu-lightmap .row [data-of]")[1].GetAttribute("data-of")!).GetProperty("name").GetString(), name);
            Assert.Equal(["Example Crew is yours. Its first light is you."], Said());
        }
        else Assert.Contains("Must give the community a name.", page.Find("#create-community").TextContent);
    }

    [Fact]
    public void TwoCommunitiesOfOneNameAreBothDrawn()
    {
        Add("World", 400);
        Add("Example Crew", 7);
        Add("example crew", 3);
        Latest = [Session("PlayerOne", Now.AddHours(-1), ["Example Crew", "example crew"])];

        var page = Open();

        Assert.Equal(["World", "Example Crew", "example crew"], page.FindAll(".piu-lightmap .row .name").Select(name => name.TextContent));
        Assert.Equal(["Example Crew", "example crew"], page.FindAll(".cm-row .cm-name").Select(name => name.TextContent));
        Assert.Equal(["World", "Example Crew", "example crew"], page.FindAll("[data-cm-card]").Select(card => card.GetAttribute("aria-label")));
    }

    [Fact]
    public void APlaceThatWasMadeTwiceIsDrawnOnce()
    {
        Add("World", 400);
        Add(UnitedStates, 9);
        Add("Oregon (Region)", 4);
        Add("Oregon", 1);
        Latest = [Session("PlayerOne", Now.AddHours(-1), [UnitedStates, "Oregon (Region)", "Oregon"], country: UnitedStates, state: "OR")];

        var page = Open();

        Assert.Equal(["Oregon"], OnTheMap(page, UnitedStates));
        Assert.Contains("4 members", Card(page, "Oregon").TextContent);
    }

    [Fact]
    public async Task CreatingANameSomebodyMadeAtTheSameMomentTurnsToTheReadersOwn()
    {
        SignIn();
        Add("World", 400);
        CommunityActivityRecord? own = null;
        Mediator.Setup(m => m.Send(It.IsAny<CreateCommunityCommand>(), It.IsAny<CancellationToken>())).Callback(() =>
        {
            Add("Example Crew", 1);
            own = Add("Example Crew", 1, role: CommunityRole.Creator);
        }).Returns(Task.CompletedTask);
        var page = Open();
        await page.Find("#create-community input[type=text]").ChangeAsync(new() { Value = "Example Crew" });

        await page.FindAll("#create-community .foot .piu-btn")[1].ClickAsync(new MouseEventArgs());

        Assert.Equal(own!.CommunityId.ToString("N"), Numbers(page).GetProperty("turn").GetProperty("to").GetString());
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    [Trait("Verifies", "CMAP-013")]
    public async Task ANameThatIsTakenAndACreationThatFailsSaySo(bool isTaken)
    {
        SignIn();
        Add("World", 400);
        Mediator.Setup(m => m.Send(It.IsAny<DoesCommunityExistQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(isTaken);
        Mediator.Setup(m => m.Send(It.IsAny<CreateCommunityCommand>(), It.IsAny<CancellationToken>())).ThrowsAsync(new DeniedFromCommunityException("Going"));
        var page = Open();
        await page.Find("#create-community input[type=text]").ChangeAsync(new() { Value = "Ohio" });
        Assert.Equal(isTaken ? ["A community with this name already exists."] : [], page.FindAll("#create-community [role=alert]").Select(alert => alert.TextContent));

        await page.FindAll("#create-community .foot .piu-btn")[1].ClickAsync(new MouseEventArgs());

        Assert.Equal(isTaken, page.Find("#create-community").TextContent.Contains("A community with this name already exists."));
        Assert.Equal(isTaken, page.FindAll("#create-community .foot .piu-btn")[1].HasAttribute("disabled"));
        Assert.Equal(isTaken ? [] : ["Something went wrong."], Said());
        Assert.Empty(Yours(page));
    }

    private string[] Said() => JSInterop.Invocations["PIU.toast"].Select(toast => (string)toast.Arguments[1]!.GetType().GetProperty("Words")!.GetValue(toast.Arguments[1])!).ToArray();
}
