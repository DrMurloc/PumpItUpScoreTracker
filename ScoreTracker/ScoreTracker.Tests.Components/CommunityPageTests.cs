using ScoreTracker.Domain.SecondaryPorts;
using System.Text.Json;
using Bunit;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using ScoreTracker.Communities.Contracts;
using ScoreTracker.Communities.Contracts.Commands;
using ScoreTracker.Communities.Contracts.Queries;
using ScoreTracker.Domain.Exceptions;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Models.Titles.Phoenix2;
using ScoreTracker.Domain.Records;
using ScoreTracker.Identity.Contracts.Queries;
using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.ScoreLedger.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web.Components.CommunityMap;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class CommunityPageTests : CommunityPageTestBase
{
    private const string UnitedStates = Places.UnitedStates;

    private static string About(IRenderedFragment page) => string.Join(" | ", page.FindAll(".cm-about > *").Select(Words));

    private static string[] Buttons(IRenderedFragment page) => page.FindAll(".piu-pagehead .piu-btn").Select(Words).ToArray();

    private static async Task PressAsync(IRenderedFragment page, string button) => await page.FindAll("button").Single(each => Words(each) == button).ClickAsync(new MouseEventArgs());

    private static async Task ShowGuestsAsync(IRenderedFragment page, bool isOn = true) => await page.Find("[data-cm-guests] input").ChangeAsync(new Microsoft.AspNetCore.Components.ChangeEventArgs { Value = isOn });

    [Fact]
    [Trait("Verifies", "HMLIST-010")]
    public void WhileTheGlowIsReadThePageWaitsAndThenItIsDrawnWhole()
    {
        Community(Crew, members: [Player("PlayerOne", 15_000), Player("PlayerTwo", 14_000)]);
        var glows = new TaskCompletionSource<IReadOnlyList<HardmodeChartEntry>>();
        HardmodeReader.Setup(charts => charts.GetQualifyingCharts(It.IsAny<MixEnum>(), It.IsAny<CancellationToken>())).Returns(glows.Task);

        var page = Open(Crew);
        page.Render();

        Assert.Empty(page.FindAll("[data-cm-one]"));
        glows.SetResult([]);
        page.WaitForAssertion(() => Assert.NotNull(page.Find("[data-cm-one]").GetAttribute("data-cm-numbers")));
    }

    [Theory]
    [InlineData(FeatureState.Dark)]
    [InlineData(FeatureState.SemiDark)]
    public void WhileTheMapIsHiddenFromThemAPlayerKeepsTodaysPageAndNoneOfItsNewNumbersAreAskedFor(FeatureState state)
    {
        Toggles.Set(FeatureToggle.CommunityMap, state);
        var me = Player("PlayerOne", 16_000);
        SignIn(me);
        Community(Crew, members: me);
        Mediator.Setup(m => m.Send(It.IsAny<GetMyCommunitiesQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(Array.Empty<CommunityOverviewRecord>());

        var page = Open();

        Assert.Empty(page.FindAll(".cm-page"));
        Mediator.Verify(m => m.Send(It.IsAny<GetCommunityQuery>(), It.IsAny<CancellationToken>()), Times.Once);
        Mediator.Verify(m => m.Send(It.IsAny<GetActivityEverywhereQuery>(), It.IsAny<CancellationToken>()), Times.Never);
        Mediator.Verify(m => m.Send(It.IsAny<GetLatestSessionsQuery>(), It.IsAny<CancellationToken>()), Times.Never);
        Mediator.Verify(m => m.Send(It.IsAny<GetRankingAWeekAgoQuery>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Theory]
    [InlineData("CommunityName=World")]
    [InlineData("communityname=%20world")]
    [Trait("Verifies", "CBOARD-001")]
    public void WorldsAddressStillLeadsToThePiuScoresLeaderboards(string query)
    {
        OpenAt($"/Community/Leaderboard?{query}");

        Assert.Equal("/Leaderboards/Rankings", Services.GetRequiredService<Bunit.TestDoubles.FakeNavigationManager>().History.First().Uri);
        Mediator.VerifyNoOtherCalls();
    }

    [Theory]
    [InlineData("CommunityName=Example%20Crew")]
    [InlineData("communityName=example+crew")]
    [InlineData("CommunityName=Example%2520Crew")]
    [Trait("Verifies", "CBOARD-001")]
    public void AnyOldAddressOpensItWithItsMembersCountedAndTheBannedLeftOut(string query)
    {
        Community(Crew, banned: [Player("PlayerThree", 19_000)], members: [Player("PlayerOne", 16_000), Player("PlayerTwo", 15_000, isPublic: false)]);

        var page = OpenAt($"/Community/Leaderboard?{query}");

        Assert.Equal(Crew, page.Find("h1").TextContent);
        Assert.Equal("2 members | Communities: Public", About(page));
        Assert.Equal(["PlayerOne"], Ranked(page));
    }

    [Fact]
    [Trait("Verifies", "CBOARD-001")]
    public void ANameWithAPlusOpensToo()
    {
        Community("Arrow+Beat", members: Player("PlayerOne", 16_000));

        Assert.Equal("Arrow+Beat", Open("Arrow+Beat").Find("h1").TextContent);
    }

    [Theory]
    [InlineData("CommunityName=Nobody%20Here")]
    [InlineData("CommunityName=")]
    [InlineData("")]
    [InlineData("CommunityName=Private%20Crew")]
    [Trait("Verifies", "CBOARD-001")]
    [Trait("Verifies", "CMTY-006")]
    public void ANameNobodyHasAndAPrivateCommunityToAnOutsiderReadTheSame(string query)
    {
        SignIn(Player("PlayerSix"));
        Community("Private Crew", CommunityPrivacyType.Private, members: Player("PlayerOne", 16_000));

        var page = OpenAt($"/Community/Leaderboard?{query}");

        Assert.Equal("Community was not found.", page.Find(".piu-gate h1").TextContent);
        Assert.DoesNotContain("PlayerOne", page.Markup);
        Mediator.Verify(m => m.Send(It.IsAny<GetCommunityLeaderboardQuery>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Theory]
    [InlineData("Oregon", "Communities>/Communities?place=United+States+of+America, United States>/Community/Leaderboard?CommunityName=United+States+of+America", "1 member | 1 guest | Guest")]
    [InlineData("Washington", "Communities>/Communities?place=United+States+of+America, United States>/Community/Leaderboard?CommunityName=United+States+of+America", "1 member | Communities: Your state")]
    [InlineData(UnitedStates, "Communities>/Communities?place=United+States+of+America", "2 members | Communities: Your country")]
    [InlineData("Peru", "Communities>/Communities?place=Latin+America, Latin America>/Community/Leaderboard?CommunityName=Latin+America+(Region)", "1 member | ")]
    [InlineData("Latin America (Region)", "Communities>/Communities?place=Latin+America", "1 member | 1 country")]
    [Trait("Verifies", "CBOARD-001")]
    public void APlaceSaysWhatItLiesInHowManyLiveThereAndWhatTheReaderIsThere(string place, string trail, string about)
    {
        var (me, other, peruvian) = (Player("PlayerFour", country: UnitedStates, state: "WA"), Player("PlayerOne", country: UnitedStates, state: "OR"), Player("PlayerTwo", country: "Peru"));
        SignIn(me);
        Community(UnitedStates, members: [me, other]);
        Community("Oregon", members: [me, other]);
        Community("Washington", members: me);
        Community("Peru", members: peruvian);
        Community("Latin America (Region)", members: peruvian);

        var page = Open(place);

        Assert.Equal(trail, string.Join(", ", page.FindAll(".piu-pagehead .way a").Select(step => $"{Words(step)}>{step.GetAttribute("href")}")));
        Assert.Equal(place.Replace(" (Region)", ""), page.Find("h1").TextContent);
        Assert.Equal(about, About(page));
    }

    [Theory]
    [InlineData(CommunityRole.Creator, true, "Creator")]
    [InlineData(CommunityRole.Admin, true, "Communities: Admin")]
    [InlineData(CommunityRole.Member, false, "Member")]
    [Trait("Verifies", "CBOARD-002")]
    public void OnlyTheCreatorAndTheAdminsGetManage(CommunityRole role, bool manages, string tag)
    {
        var me = Player("PlayerFour");
        SignIn(me);
        Community(Crew, owner: role == CommunityRole.Creator ? me : null);
        Join(Crew, me, role);

        var page = Open();

        Assert.Equal(manages ? ["/Community/Members?CommunityName=Example+Crew"] : [], page.FindAll(".piu-pagehead .piu-btn").Select(button => button.GetAttribute("href")));
        Assert.EndsWith(tag, About(page));
        Assert.Equal(["Ranking>true", "Communities: Latest>", "Members>"], page.FindAll(".piu-tabs > a").Select(tab => $"{Words(tab)}>{(tab.HasAttribute("aria-current") ? "true" : "")}"));
        Assert.Equal("/Community/Members?CommunityName=Example+Crew", page.FindAll(".piu-tabs > a")[2].GetAttribute("href"));
    }

    [Fact]
    [Trait("Verifies", "CBOARD-005")]
    public void TheBoardStandsBeforeTheChartsAreCountedAndTheColumnFillsInAfter()
    {
        var counted = new TaskCompletionSource<IReadOnlyDictionary<Guid, int>>();
        Mediator.Setup(m => m.Send(It.IsAny<GetCommunityPlayCountsQuery>(), It.IsAny<CancellationToken>())).Returns(counted.Task);
        var player = Player("PlayerEight", 12_867.4);
        Community(Crew, members: player);

        var page = Open();

        Assert.Equal("PUMBILITY 12,867", Cells(RowOf(page, "PlayerEight"))[^1]);
        Assert.Equal("Communities: Charts", Cells(RowOf(page, "PlayerEight"))[2].Trim());
        Assert.NotEmpty(RowOf(page, "PlayerEight").QuerySelectorAll(".piu-skel"));

        counted.SetResult(new Dictionary<Guid, int> { [player] = 42 });

        page.WaitForAssertion(() => Assert.Equal("Communities: Charts 42", Cells(RowOf(page, "PlayerEight"))[2]));
        Assert.Empty(page.FindAll(".piu-board .piu-skel"));
    }

    [Fact]
    [Trait("Verifies", "CBOARD-005")]
    public async Task ACountFromBeforeTheyJoinedDoesNotTakeThePlaceOfTheOneAfter()
    {
        var me = Player("PlayerFour", 15_000);
        SignIn(me);
        Community(Crew, members: Player("PlayerEight", 12_867.4));
        Mediator.Setup(m => m.Send(It.IsAny<JoinCommunityCommand>(), It.IsAny<CancellationToken>())).Callback((JoinCommunityCommand joins, CancellationToken _) => Join(joins.CommunityName, me)).Returns(Task.CompletedTask);
        var (before, after) = (new TaskCompletionSource<IReadOnlyDictionary<Guid, int>>(), new TaskCompletionSource<IReadOnlyDictionary<Guid, int>>());
        Mediator.SetupSequence(m => m.Send(It.IsAny<GetCommunityPlayCountsQuery>(), It.IsAny<CancellationToken>())).Returns(before.Task).Returns(after.Task);

        var page = Open();
        await PressAsync(page, "Join");
        after.SetResult(new Dictionary<Guid, int> { [me] = 42 });
        page.WaitForAssertion(() => Assert.Equal("Communities: Charts 42", Cells(RowOf(page, "PlayerFour"))[2]));
        before.SetResult(new Dictionary<Guid, int>());

        Assert.Equal("Communities: Charts 42", Cells(RowOf(page, "PlayerFour"))[2]);
    }

    [Fact]
    [Trait("Verifies", "CBOARD-005")]
    public void ACountThatFailsLeavesTheBoardStandingWithoutIt()
    {
        Mediator.Setup(m => m.Send(It.IsAny<GetCommunityPlayCountsQuery>(), It.IsAny<CancellationToken>())).ThrowsAsync(new TimeoutException());
        Community(Crew, members: Player("PlayerEight", 12_867.4));

        var row = Cells(RowOf(Open(), "PlayerEight"));

        Assert.Equal(("Communities: Charts —", "PUMBILITY 12,867"), (row[2], row[^1]));
    }

    [Theory]
    [InlineData(MixEnum.Phoenix2, "Communities: Combined,Singles,Doubles,CoOp", "Last 7 days,Communities: Title,Communities: Charts,Comp Lv,PUMBILITY")]
    [InlineData(MixEnum.Phoenix, "Communities: Combined,Singles,Doubles,CoOp", "Last 7 days,Communities: Charts,Comp Lv,PUMBILITY")]
    [InlineData(MixEnum.Rise, "Communities: Combined,Singles,Doubles", "Last 7 days,Communities: Title,Communities: Charts,Comp Lv,PUMBILITY")]
    [InlineData(MixEnum.XX, "", "Communities: Charts,Comp Lv,Net Score")]
    [Trait("Verifies", "CBOARD-003")]
    [Trait("Verifies", "CBOARD-005")]
    public void EachMixHasItsBoardsAndItsColumnsAndEveryQuestionNamesTheMix(MixEnum mix, string boards, string heads)
    {
        Mix = mix;
        Community(Crew, members: Player("PlayerOne", 16_000));

        var page = Open();

        Assert.Equal(boards, string.Join(",", page.FindAll(".cm-boardbar label").Select(Words)));
        Assert.Equal(heads, string.Join(",", Heads(page)));
        Mediator.Verify(m => m.Send(new GetCommunityLeaderboardQuery(Crew, mix), It.IsAny<CancellationToken>()), Times.Once);
        Mediator.Verify(m => m.Send(new GetCommunityPlayCountsQuery(Crew, mix), It.IsAny<CancellationToken>()), Times.Once);
        Mediator.Verify(m => m.Send(new GetActivityEverywhereQuery(mix), It.IsAny<CancellationToken>()), Times.Once);
        Mediator.Verify(m => m.Send(new GetLatestSessionsQuery(mix, Crew), It.IsAny<CancellationToken>()), Times.Once);
        Mediator.Verify(m => m.Send(new GetRankingAWeekAgoQuery(mix, Crew, false), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "CBOARD-003")]
    [Trait("Verifies", "CBOARD-005")]
    public async Task EachBoardRanksOnItsRatingWithTheGemAndTheBoardsOwnTitle()
    {
        Community(Crew, members: [Player("PlayerFive", 16_250.6, singles: 14_200, doubles: 13_900, coOp: 950), Player("PlayerSix", 15_900, singles: 15_050, doubles: 9_000, coOp: 2_100)]);

        var page = Open();

        Assert.Equal(["PlayerFive", "PlayerSix"], Ranked(page));
        Assert.Equal(["Last 7 days", "Communities: Title PLATINUM LV.2", "Communities: Charts 1,042", "Comp Lv 20.60", "PUMBILITY 16,251"], Cells(RowOf(page, "PlayerFive")));
        Assert.Equal("PLATINUM LV.2", RowOf(page, "PlayerFive").QuerySelector(".cm-gem img")!.GetAttribute("alt"));

        await PickAsync(page, BoardKind.Singles);
        Assert.Equal(["PlayerSix", "PlayerFive"], Ranked(page));
        Assert.Contains("[S] ADVANCED", Cells(RowOf(page, "PlayerSix"))[1]);
        Assert.EndsWith("21.25", Cells(RowOf(page, "PlayerSix"))[3]);
        Assert.EndsWith("15,050", Cells(RowOf(page, "PlayerSix"))[4]);

        await PickAsync(page, BoardKind.Doubles);
        Assert.Equal(["PlayerFive", "PlayerSix"], Ranked(page));
        Assert.EndsWith("19.75", Cells(RowOf(page, "PlayerFive"))[3]);

        await PickAsync(page, BoardKind.CoOp);
        Assert.Equal(["Communities: Title", "Communities: Charts", "Communities: Completion", "CO-OP Rating"], Heads(page));
        Assert.Equal(["PlayerSix", "PlayerFive"], Ranked(page));
        Assert.Contains("[CO-OP] LV.2", Cells(RowOf(page, "PlayerSix"))[0]);
        Assert.Contains("—", Cells(RowOf(page, "PlayerFive"))[0]);
        Assert.Matches("50\\s?%", Cells(RowOf(page, "PlayerSix"))[2]);
        Mediator.Verify(m => m.Send(new GetCommunityCoOpCompletionQuery(Crew, MixEnum.Phoenix2), It.IsAny<CancellationToken>()), Times.Once);
    }

    private static async Task PickAsync(IRenderedFragment page, BoardKind kind)
    {
        var ranking = page.FindComponent<Web.Components.CommunityMap.Ranking>();
        await page.InvokeAsync(() => ranking.Instance.KindChanged.InvokeAsync(kind));
    }

    [Fact]
    [Trait("Verifies", "CBOARD-003")]
    [Trait("Verifies", "CBOARD-007")]
    [Trait("Verifies", "CBOARD-016")]
    public void ANetScoreBoardIsTodaysAndSaysNothingOfAWeekOrOfWhoPlayed()
    {
        Mix = MixEnum.XX;
        Community(Crew, members: [Player("PlayerNine", legacy: new LegacyScoreTotals(Guid.Empty, 2_000, 3, 40, 30, 4, 3, 2, 1)), Player("PlayerTen", legacy: new LegacyScoreTotals(Guid.Empty, 0, 0, 30, 30, 4, 0, 0, 0)),
            Player("PlayerEleven", legacy: new LegacyScoreTotals(Guid.Empty, 2_000, 3, 50, 41, 9, 3, 2, 1))]);

        var page = Open();

        Assert.Equal(["PlayerEleven", "PlayerNine", "PlayerTen"], Ranked(page));
        Assert.Equal(["Communities: Charts 1,042", "Comp Lv 4 / 0 / 0 / 0", "Net Score no scores"], Cells(RowOf(page, "PlayerTen")));
        Assert.Equal("Net Score 2,000", Cells(RowOf(page, "PlayerNine"))[2]);
        Assert.Equal("Communities: 3 on the board | 101 passes between them", string.Join(" | ", page.FindAll(".cm-has > li").Select(Words)));
        Assert.Empty(page.FindAll(".cm-hearth, .piu-statpicks, .piu-facefield, .piu-delta, .cm-gem, .cm-lamps"));
    }

    [Fact]
    [Trait("Verifies", "CBOARD-016")]
    public async Task ARowSaysHowFarItCameInAWeekHowOftenAndByHowMuch()
    {
        var (first, second, climber) = (Player("PlayerOne", 16_500, coOp: 5), Player("PlayerTwo", 15_900, coOp: 9), Player("PlayerEighteen", 16_100, coOp: 7, rose: 400));
        Community(Crew, members: [first, second, climber]);
        Session(climber, Now.AddHours(-1));
        Session(climber, Now.AddHours(-2));
        Session(climber, Now.AddDays(-3));
        Session(climber, Now.AddDays(-9));

        var page = Open();

        var row = RowOf(page, "PlayerEighteen");
        Assert.Equal("2", Words(row.QuerySelector(".place")));
        Assert.Equal("Up 1 place", row.QuerySelector(".change > .piu-delta")!.GetAttribute("aria-label"));
        Assert.Equal("Down 1 place", RowOf(page, "PlayerTwo").QuerySelector(".change > .piu-delta")!.GetAttribute("aria-label"));
        Assert.Equal("No change", RowOf(page, "PlayerOne").QuerySelector(".change > .piu-delta")!.GetAttribute("aria-label"));
        Assert.Equal("Last 7 days Played on 2 days of the last 7+400", Cells(row)[0]);
        Assert.Equal([null, null, null, "1", null, null, "2"], row.QuerySelectorAll(".cell .cm-lamps > i").Select(lamp => lamp.GetAttribute("data-v")));
        Assert.Equal("2 places changed in 7 days", Words(page.Find(".cm-moved")));

        await PickAsync(page, BoardKind.CoOp);
        Assert.Empty(page.FindAll(".piu-delta, .cm-up, .cm-lamps"));
    }

    [Fact]
    [Trait("Verifies", "CBOARD-016")]
    public async Task OnPhoenixOnlyCombinedKnowsTheWeekBefore()
    {
        Mix = MixEnum.Phoenix;
        Community(Crew, members: [Player("PlayerOne", 16_500, singles: 9), Player("PlayerTwo", 15_900, singles: 7, rose: 100)]);

        var page = Open();
        Assert.Equal(2, page.FindAll(".row .piu-delta").Count);
        Assert.Contains("+100", Words(RowOf(page, "PlayerTwo")));

        await PickAsync(page, BoardKind.Singles);
        Assert.Empty(page.FindAll(".piu-delta"));
        Assert.DoesNotContain("+100", Words(RowOf(page, "PlayerTwo")));
        Assert.Empty(page.FindAll(".piu-titlebadge"));
    }

    [Fact]
    [Trait("Verifies", "CMTY-006")]
    [Trait("Verifies", "CBOARD-015")]
    public void AVisitorAndABannedMemberReadThePublicPlayersAndNothingThatTellsOfAPrivateOne()
    {
        var (first, hidden, banned) = (Player("PlayerOne", 15_000), Player("PlayerHidden", 19_000, isPublic: false), Player("PlayerBanned", 14_000));
        Community(Crew, banned: [banned], members: [first, hidden]);
        Session(first, Now.AddHours(-3));
        Session(hidden, Now.AddHours(-1));

        foreach (var reader in new Guid?[] { null, banned })
        {
            if (reader is { } id) SignIn(id);
            var page = Open();

            Assert.Equal(["PlayerOne"], Ranked(page));
            Assert.Equal("1", Words(RowOf(page, "PlayerOne").QuerySelector(".place")));
            Assert.StartsWith("2 members", About(page));
            foreach (var secret in new[] { "PlayerHidden", hidden.ToString() }) Assert.DoesNotContain(secret, page.Markup, StringComparison.OrdinalIgnoreCase);
            Assert.Equal(1, Numbers(page).GetProperty("sessions").GetArrayLength());
        }
    }

    [Fact]
    [Trait("Verifies", "CBOARD-010")]
    public async Task GuestsAreRankedOnlyWhenAskedForAndEachSaysSo()
    {
        Community("Maryland", members: [Player("PlayerOne", 15_000, country: UnitedStates, state: "MD"), Player("PlayerTwelve", 17_000, country: UnitedStates, state: "VA")]);

        var page = Open("Maryland");
        Assert.Equal(["PlayerOne"], Ranked(page));
        Assert.Equal([1, 0], PlacesOf(page)[0]);

        await ShowGuestsAsync(page);
        Assert.Equal(["PlayerTwelve", "PlayerOne"], Ranked(page));
        Assert.Equal("Guest", RowOf(page, "PlayerTwelve").QuerySelector(".who > .piu-tag")!.TextContent);
        Assert.Null(RowOf(page, "PlayerOne").QuerySelector(".who > .piu-tag"));
        Assert.Equal([2, 0], PlacesOf(page)[0]);
        Mediator.Verify(m => m.Send(new GetRankingAWeekAgoQuery(MixEnum.Phoenix2, "Maryland", true), It.IsAny<CancellationToken>()), Times.Once);
        Assert.Equal(["PlayerOne"], page.FindAll(".piu-facefield .name > [translate]").Select(name => name.TextContent));

        await ShowGuestsAsync(page, false);
        Assert.Equal(["PlayerOne"], Ranked(page));
    }

    private static int[][] PlacesOf(IRenderedFragment page) => JsonSerializer.Deserialize<int[][]>(page.Find("[data-cm-places]").GetAttribute("data-cm-places")!)!;

    [Fact]
    [Trait("Verifies", "CBOARD-010")]
    public void APlaceWithoutGuestsAndACommunityHaveNoSwitch()
    {
        var chilean = Player("PlayerOne", 15_000, country: "Chile");
        Community("Chile", members: chilean);
        Community(Crew, members: chilean);

        Assert.Empty(Open("Chile").FindAll("[data-cm-guests]"));
        Assert.Empty(Open().FindAll("[data-cm-guests]"));
    }

    [Fact]
    [Trait("Verifies", "CBOARD-010")]
    [Trait("Verifies", "PLACE-005")]
    public async Task JoiningAsAGuestTurnsTheSwitchOnAndPutsThemOnTheBoard()
    {
        var (me, local) = (Player("PlayerThirteen", 15_000, country: "Spain"), Player("PlayerOne", 14_000, country: "Portugal"));
        SignIn(me);
        Community("Portugal", members: local);
        Mediator.Setup(m => m.Send(It.IsAny<JoinCommunityCommand>(), It.IsAny<CancellationToken>())).Callback((JoinCommunityCommand joins, CancellationToken _) => Join(joins.CommunityName, me)).Returns(Task.CompletedTask);

        var page = Open("Portugal");
        Assert.Empty(page.FindAll("[data-cm-guests]"));
        await PressAsync(page, "Join as guest");

        Mediator.Verify(m => m.Send(new JoinCommunityCommand("Portugal", null, null), It.IsAny<CancellationToken>()), Times.Once);
        Assert.Equal(["PlayerThirteen", "PlayerOne"], Ranked(page));
        Assert.True(page.Find("[data-cm-guests] input").HasAttribute("data-on"));
        Assert.Equal("you", RowOf(page, "PlayerThirteen").GetAttribute("data-mark"));
        Assert.Equal("1 member | 1 guest | Guest | ", About(page));
        Assert.Empty(Buttons(page));
        Assert.Contains("You’re a guest in Portugal. Your light stays at home.", Said());
    }

    [Fact]
    public async Task AJoinThatFailsSaysSoAndStillOffersIt()
    {
        SignIn(Player("PlayerFour"));
        Community(Crew, members: Player("PlayerOne", 14_000));
        Mediator.Setup(m => m.Send(It.IsAny<JoinCommunityCommand>(), It.IsAny<CancellationToken>())).ThrowsAsync(new DeniedFromCommunityException("no"));

        var page = Open();
        await PressAsync(page, "Join");

        Assert.Equal(["Join"], Buttons(page));
        Assert.Contains("There was an error while joining the community", Said());
    }

    [Theory]
    [InlineData(Crew, CommunityPrivacyType.Public, true, "Join")]
    [InlineData(Crew, CommunityPrivacyType.Public, false, "Sign in to join")]
    [InlineData(Crew, CommunityPrivacyType.PublicWithCode, true, "")]
    [InlineData("Peru", CommunityPrivacyType.Public, true, "Join as guest")]
    [InlineData("Peru", CommunityPrivacyType.Public, false, "")]
    [InlineData("Chile", CommunityPrivacyType.Public, true, "")]
    [Trait("Verifies", "CMTY-007")]
    [Trait("Verifies", "PLACE-005")]
    public void TheWayInIsOfferedWhereThereIsOne(string community, CommunityPrivacyType privacy, bool isSignedIn, string button)
    {
        if (isSignedIn) SignIn(Player("PlayerFour", country: "Chile"));
        Community(community, privacy, members: Player("PlayerOne", 14_000));

        var page = Open(community);

        Assert.Equal(button.Length == 0 ? [] : [button], Buttons(page));
        Assert.Equal(privacy == CommunityPrivacyType.PublicWithCode, About(page).Contains("A member’s invite link gets you in."));
        if (!isSignedIn && button.Length > 0) Assert.Equal("/Login?returnUrl=%2FCommunity%2FLeaderboard%3FCommunityName%3DExample%2BCrew", page.Find(".piu-pagehead .piu-btn").GetAttribute("href"));
    }

    [Fact]
    [Trait("Verifies", "CBOARD-011")]
    [Trait("Verifies", "CBOARD-013")]
    public async Task FiftyRowsAPageWithTheReadersOwnRowWaitingAndAnotherBoardStartsAtTheTop()
    {
        var players = Enumerable.Range(1, 120).Select(i => Player($"Player{i:000}", 17_000 - i, singles: 100 + i)).ToArray();
        SignIn(players[59]);
        Community(Crew, members: players);

        var page = Open();
        Assert.Equal((50, "Player001", "Player050"), (Ranked(page).Length, Ranked(page)[0], Ranked(page)[^1]));
        Assert.Equal("Player060", page.Find(".row.pinned .piu-player > .name").TextContent);
        Assert.Equal(3, page.FindAll(".piu-pager > .no").Count);
        Assert.Equal("/Community/Leaderboard?CommunityName=Example+Crew&Board=Combined&Page=2", page.Find(".row.pinned a.go").GetAttribute("href"));

        await page.InvokeAsync(() => page.FindComponent<CommunityPage>().Instance.Turn(2));
        Assert.Equal(("Player051", "Player100"), (Ranked(page)[0], Ranked(page)[^1]));
        Assert.Equal("you", RowOf(page, "Player060").GetAttribute("data-mark"));
        Assert.Single(page.FindAll(".row[data-mark]"));
        Assert.Empty(page.FindAll(".row.pinned"));

        await PickAsync(page, BoardKind.Singles);
        Assert.Equal("Player120", Ranked(page)[0]);

        await page.InvokeAsync(() => page.FindComponent<CommunityPage>().Instance.Show(101));
        Assert.Equal(("Player101", 20), (Ranked(page)[0], Ranked(page).Length));
    }

    [Fact]
    [Trait("Verifies", "CBOARD-011")]
    public void AnAddressOfAPageOpensThatPageOfThatBoard()
    {
        Community(Crew, members: Enumerable.Range(1, 60).Select(i => Player($"Player{i:000}", 17_000 - i, singles: 100 + i)).ToArray());

        Assert.Equal("Player010", Ranked(Open(more: "&Board=Singles&Page=2"))[0]);
        Assert.Equal("Player001", Ranked(Open(more: "&Board=NetScore&Page=-3"))[0]);
        Assert.Equal("Player051", Ranked(Open(more: "&Page=99"))[0]);
    }

    [Fact]
    public async Task AnAddressWithGuestsWaitsForThemBehindItsSkeleton()
    {
        var guests = new TaskCompletionSource<IReadOnlyDictionary<PumbilityPool, IReadOnlyList<RankedAWeekAgoRecord>>>();
        Mediator.Setup(m => m.Send(new GetRankingAWeekAgoQuery(MixEnum.Phoenix2, "Peru", true), It.IsAny<CancellationToken>())).Returns(guests.Task);
        Community("Peru", members: [Player("PlayerOne", 14_000, country: "Peru"), Player("PlayerTwelve", 15_000, country: "Chile")]);

        var page = Open("Peru", "&Guests=true");
        Assert.Single(page.FindAll("[data-waits-for-the-community]"));
        JSInterop.VerifyNotInvoke("start");

        await page.InvokeAsync(() => guests.SetResult(new Dictionary<PumbilityPool, IReadOnlyList<RankedAWeekAgoRecord>>()));
        page.WaitForAssertion(() => Assert.Equal(["PlayerTwelve", "PlayerOne"], Ranked(page)));
    }

    [Fact]
    [Trait("Verifies", "CBOARD-009")]
    public void WhoeverHasNoScoresOnTheMixIsNamedUnderTheBoardOfACommunityAndNotOfAPlace()
    {
        var (first, second, third) = (Player("PlayerOne", 14_000, country: "Peru"), Player("playerEleven", country: "Peru"), Player("PlayerTen", country: "Peru"));
        Community(Crew, members: [first, second, third]);
        Community("Peru", members: [first, second, third]);

        var page = Open();
        Assert.Equal(["PlayerOne"], Ranked(page));
        Assert.Equal("playerEleven, PlayerTen", page.Find(".cm-quiet > p").TextContent);
        Assert.Empty(Open("Peru").FindAll(".cm-quiet"));
    }

    [Fact]
    [Trait("Verifies", "CBOARD-012")]
    [Trait("Verifies", "CBOARD-017")]
    public async Task ARowOpensOntoTheLastSessionTheTopChartsTheirPageAndAPublicPlayersRecap()
    {
        var charts = Enumerable.Range(1, 14).Select(i => ChartOf($"Song {i}", 15)).ToArray();
        Charts.AddRange(charts);
        var (nineteen, hidden) = (Player("PlayerNineteen", 16_000), Player("PlayerHidden", 15_000, isPublic: false));
        SignIn(hidden);
        Community(Crew, members: [nineteen, hidden]);
        Session(nineteen, Now.AddHours(-5), passes: 1, upscores: 2);
        Mediator.Setup(m => m.Send(It.IsAny<PlayerProgress.Contracts.Queries.GetTop50ForPlayerQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(charts.Select(chart => new RecordedPhoenixScore(chart.Id, 990_000, PhoenixPlate.SuperbGame, false, Now)).ToArray());

        var page = Open();
        Assert.DoesNotContain("Top charts", page.Markup);
        await OpenRowAsync(page, nineteen);

        var opened = page.Find($"[data-cm-open=\"{nineteen}\"]");
        Assert.Equal("Last session Communities: 5h ago: 1 new pass · 2 upscores", Words(opened.QuerySelector(".last")));
        Assert.Equal(12, opened.QuerySelectorAll(".piu-tile").Length);
        Assert.Equal([$"/Player/{nineteen}", $"/Player/{nineteen}/Recap/2026"], opened.QuerySelectorAll(".piu-actions > a").Select(link => link.GetAttribute("href")));
        await PressAsync(page, "Communities: All 14");
        Assert.Equal(14, page.FindAll(".piu-tile").Count);
        Mediator.Verify(m => m.Send(new PlayerProgress.Contracts.Queries.GetTop50ForPlayerQuery(nineteen, null, 50, MixEnum.Phoenix2), It.IsAny<CancellationToken>()), Times.Once);

        Assert.Equal([$"/Player/{hidden}"], page.FindAll($"[data-cm-open=\"{hidden}\"] .piu-actions > a").Select(link => link.GetAttribute("href")));
        await PickAsync(page, BoardKind.CoOp);
        Assert.Empty(page.FindAll(".piu-board .open, [data-cm-open]"));
    }

    [Fact]
    [Trait("Verifies", "CBOARD-012")]
    public async Task TopChartsThatDoNotComeSaySoAndCanBeAskedForAgain()
    {
        var chart = ChartOf("Song", 15);
        Charts.Add(chart);
        var player = Player("PlayerThirteen", 16_000, singles: 9_000);
        Community(Crew, members: player);
        Mediator.SetupSequence(m => m.Send(new PlayerProgress.Contracts.Queries.GetTop50ForPlayerQuery(player, ChartType.Single, 50, MixEnum.Phoenix2), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("secret")).ReturnsAsync([new RecordedPhoenixScore(chart.Id, 990_000, null, false, Now)]);

        var page = Open();
        await PickAsync(page, BoardKind.Singles);
        await OpenRowAsync(page, player);

        Assert.Equal("Something went wrong.", page.Find(".cm-open .piu-notice b").TextContent);
        Assert.DoesNotContain("secret", page.Markup);
        await PressAsync(page, "Try again");
        Assert.Single(page.FindAll(".piu-tile"));
        Assert.Empty(page.FindAll(".piu-notice"));
    }

    [Fact]
    public async Task SomebodyWhoIsNotOnThePageIsNeverAskedAbout()
    {
        Community(Crew, members: [Player("PlayerOne", 16_000), Player("PlayerHidden", 15_000, isPublic: false)]);
        var page = Open();

        await OpenRowAsync(page, Guid.NewGuid());

        Mediator.Verify(m => m.Send(It.IsAny<PlayerProgress.Contracts.Queries.GetTop50ForPlayerQuery>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    private static Task OpenRowAsync(IRenderedFragment page, Guid player) => page.InvokeAsync(() => page.FindComponent<CommunityPage>().Instance.Open(player));

    private static Chart ChartOf(string name, int level) => new(Guid.NewGuid(), MixEnum.Phoenix2, new Song(name, SongType.Arcade, new Uri("https://example.invalid/song.png"), TimeSpan.FromMinutes(2), "Artist", null), ChartType.Single,
        level, MixEnum.Phoenix2, null, null);

    [Fact]
    [Trait("Verifies", "CPAGE-001")]
    public void AChartInASessionIsHandedToTheScriptWithItsOwnAddress()
    {
        var chart = ChartOf("Conflict", 21) with { Home = new ChartHome(MixEnum.Phoenix, 20) };
        Charts.Add(chart);
        var player = Player("PlayerOne");
        Community(Crew, members: [player]);
        Session(player, Now.AddHours(-1), wins: new SignificantWin(WinKind.TopPumbility, chart.Id, "Conflict", "S21", Rank: 3));

        Assert.Equal("/Charts/phoenix/conflict/s20", Numbers(Open()).GetProperty("charts")[0][0].GetString());
    }

    [Fact]
    [Trait("Verifies", "CBOARD-012")]
    [Trait("Verifies", "CPAGE-001")]
    public async Task OnAnOlderMixTheTopChartsAreTheMixsOwnAndLeadToTheirPages()
    {
        Mix = MixEnum.XX;
        var chart = ChartOf("Conflict", 19) with { Mix = MixEnum.XX, Home = new ChartHome(MixEnum.Phoenix, 20) };
        Charts.Add(chart);
        var player = Player("PlayerNine", legacy: new LegacyScoreTotals(Guid.Empty, 2_000, 3, 40, 30, 4, 3, 2, 1));
        Community(Crew, members: [player]);
        Mediator.Setup(m => m.Send(new GetXXBestChartAttemptsQuery(player, MixEnum.XX), It.IsAny<CancellationToken>()))
            .ReturnsAsync([new BestXXChartAttempt(chart with { Level = 17, Home = null }, new XXChartAttempt(XXLetterGrade.S, false, 900_000, Now))]);

        var page = Open();
        await OpenRowAsync(page, player);

        var name = page.Find($"[data-cm-open=\"{player}\"] .piu-chartrow a.name");
        Assert.Equal("/Charts/phoenix/conflict/s20", name.GetAttribute("href"));
        Assert.StartsWith("Conflict, Single 19", name.TextContent);
    }

    [Fact]
    [Trait("Verifies", "CBOARD-015")]
    [Trait("Verifies", "ACTIVITY-003")]
    public void OverTheRankingStandWhatTheWeekAddedUpToAndTheFacesTheLastToPlayFirst()
    {
        var players = Enumerable.Range(1, 24).Select(i => Player($"Player{i:00}", 17_000 - i)).ToArray();
        SignIn(players[6]);
        Community(Crew, members: players);
        Played(Crew, played: 2, titles: 1, pumbility: 412.7, today: 1);
        Session(players[4], Now.AddDays(-2), titles: 1, pumbility: 12.71, wins: new SignificantWin(WinKind.BigTitle, TitleName: "[S] ADVANCED LV.7"));
        Session(players[2], Now.AddHours(-1));

        var page = Open();

        Assert.Equal(["2 played, 1 today", "+1 title", "+412 PUMBILITY"], page.FindAll(".piu-statpicks li > button").Select(Words));
        Assert.Equal("Last 7 days", Words(page.Find(".piu-statpicks .over")));
        Assert.Equal(["Player03, Communities: 1h ago", "Player05, 2d ago"], page.FindAll(".piu-facefield li").Select(Words));
        Assert.Equal((24, "21"), (page.Find(".piu-facefield").GetAttribute("data-played")!.Length, page.Find(".piu-facefield").GetAttribute("data-played")![..2]));
        Assert.Equal([3, 0], PlacesOf(page)[0]);
        var (sessions, wins) = (Numbers(page).GetProperty("sessions"), Numbers(page).GetProperty("wins"));
        Assert.Equal([0, 1], sessions.EnumerateArray().Select(session => session[0].GetInt32()));
        Assert.Equal(("12", "[S] ADVANCED LV.7"), (sessions[1][3][2].GetString(), wins[sessions[1][4][0].GetInt32()][1].GetString()));
        Assert.Single(page.FindAll(".cm-hearth > [data-cm-session]"));
        Assert.Single(page.FindAll("[data-cm-pool] [data-cm-pattern=face]"));
        page.HasWhatItsScriptLooksFor("[data-cm-one] [data-cm-stats] [data-cm-covers]", ".piu-facefield[data-cm-field]", ".cm-body[data-on=ranking] > [data-cm-part=ranking] [data-cm-board=Combined]", "[data-cm-part=latest] [data-cm-feed]",
            "[data-cm-part=members]", "[data-cm-one] > [data-cm-aloud]");
        Assert.Contains("./js/community-page.js", JSInterop.Invocations["import"].Select(script => script.Arguments[0]));
    }

    [Theory]
    [InlineData(8, true)]
    [InlineData(9, false)]
    [Trait("Verifies", "CBOARD-015")]
    public void EightOrFewerHaveALineOfDaysEach(int many, bool hasLines)
    {
        var players = Enumerable.Range(1, many).Select(i => Player($"Player{i}", i == 2 ? 0 : 17_000 - i)).ToArray();
        Community(Crew, members: players);
        Played(Crew);
        Session(players[0], Now.AddHours(-5));

        var page = Open();

        Assert.Equal(hasLines ? 28 * many : 0, page.FindAll(".piu-facefield .days > i").Count);
        if (!hasLines) return;
        Assert.Equal("#1 · Communities: 5h ago", page.FindAll(".piu-facefield .note")[0].TextContent);
        Assert.Contains("Communities: No scores in this mix yet", page.FindAll(".piu-facefield .note").Select(note => note.TextContent));
    }

    [Fact]
    [Trait("Verifies", "CBOARD-010")]
    [Trait("Verifies", "CBOARD-015")]
    public async Task APlayerHasOnePlaceOnTheWholePageWithGuestsAndWithout()
    {
        var (first, second) = (Player("PlayerOne", 17_000, country: "Peru"), Player("PlayerTwo", 15_000, country: "Peru"));
        Community("Peru", members: [first, second, Player("PlayerThree", 16_500, country: "Chile"), Player("PlayerFour", 16_000, country: "Chile")]);
        Session(second, Now.AddHours(-5));
        var page = Open("Peru");

        foreach (var (isOn, places) in new[] { (false, new[] { 2, 1 }), (true, [4, 1]), (false, [2, 1]) })
        {
            await ShowGuestsAsync(page, isOn);

            Assert.Equal([$"#{places[0]} · Communities: 5h ago", $"#{places[1]}"], page.FindAll(".piu-facefield .note").Select(Words));
            Assert.Equal(places, PlacesOf(page).Select(place => place[0]));
            Assert.Equal(places[0].ToString(), Words(RowOf(page, "PlayerTwo").QuerySelector(".place")));
        }
    }

    [Fact]
    [Trait("Verifies", "CBOARD-015")]
    public void AQuietCommunitySaysWhatItHas()
    {
        Community(Crew, members: Enumerable.Range(1, 30).Select(i => Player($"Player{i:00}", i > 9 ? 0 : 17_733.6 - i)).ToArray());

        var page = Open();

        Assert.Equal(["Communities: 9 on the board", "1,800 passes between them", "17,733 PUMBILITY at the top"], page.FindAll(".cm-has > li").Select(Words));
        Assert.Empty(page.FindAll(".piu-statpicks"));
        Assert.Equal(20, page.FindAll(".piu-facefield li").Count);
    }

    [Fact]
    public void AnEmptyPlaceSaysSoAndNothingElse()
    {
        Community("Nepal");

        var page = Open("Nepal");

        Assert.StartsWith("0 members", About(page));
        Assert.Equal("Nobody has a score here yet.", Words(page.Find(".piu-board .none")));
        Assert.Empty(page.FindAll(".piu-facefield, .piu-statpicks, .cm-has > li, .cm-quiet, .cm-ties, .cm-moved"));
    }

    [Theory]
    [InlineData("a visitor", "Only members see who plays here.")]
    [InlineData("a guest", null)]
    [Trait("Verifies", "CBOARD-004")]
    public void WhereOnlyPrivatePlayersLiveTheRankingSaysWhoSeesThem(string reader, string? says)
    {
        var (hidden, guest) = (Player("PlayerHidden", 17_000, isPublic: false, country: "Greece"), Player("PlayerOne", 15_000, country: "Peru"));
        Community("Greece", members: reader == "a guest" ? [hidden, guest] : [hidden]);
        if (reader == "a guest") SignIn(guest);

        var page = Open("Greece");

        Assert.StartsWith("1 member", About(page));
        Assert.Equal(says, page.FindAll(".piu-board .none").Select(Words).SingleOrDefault());
        Assert.Equal(says == null ? ["PlayerHidden"] : [], Ranked(page));
    }

    [Fact]
    public void ABigPlaceHandsOverNoMorePlayersThanAPhoneHasRoomFor()
    {
        var players = Enumerable.Range(1, 600).Select(i => Player($"Player{i:000}", 17_000 - i, country: "Brazil")).ToArray();
        Community("Brazil", members: players);
        foreach (var player in players[..100]) Session(player, Now.AddHours(-2));
        Assert.Equal(new string('2', 100) + new string('0', 400), PlayedIn(Open("Brazil")));

        foreach (var player in players[100..400]) Session(player, Now.AddDays(-2));
        Assert.Equal(new string('2', 100) + new string('1', 150) + new string('0', 200), PlayedIn(Open("Brazil")));
    }

    private static string PlayedIn(IRenderedFragment page) => page.Find(".piu-facefield").GetAttribute("data-played")!;

    [Fact]
    public void WhoeverJoinedLatelyIsCountedButNotOnABigRegionWhichFillsInOneGo()
    {
        var (old, recent, hidden) = (Player("PlayerOne", 16_000, country: "Peru"), Player("PlayerTwo", 15_000, country: "Peru"), Player("PlayerHidden", 14_000, isPublic: false, country: "Peru"));
        foreach (var name in new[] { Crew, "Peru", "Latin America (Region)" })
        {
            Community(name, members: old);
            Join(name, recent, at: Now.AddDays(-3));
            Join(name, hidden, at: Now.AddDays(-3));
        }

        Assert.Equal("Communities: 1 joined in 30 days (one)", Words(Open().Find(".cm-moved")));
        Assert.Equal("Communities: 1 joined in 30 days (one)", Words(Open("Peru").Find(".cm-moved")));
        Assert.Empty(Open("Latin America (Region)").FindAll(".cm-moved"));
    }

    [Fact]
    [Trait("Verifies", "CBOARD-018")]
    public void UnderTheRankingStandWhereACommunityPlaysFromAndTheCommunitiesOfAPlace()
    {
        var people = Enumerable.Range(1, 6).Select(i => Player($"Player{i}", 16_000 - i, country: i < 5 ? "Spain" : "France")).ToArray();
        Homes["Spain"] = 4;
        Homes["France"] = 1;
        Homes["Europe"] = 5;
        Community(Crew, members: people);
        Community("Spain", members: people[..4]);
        Community("France", members: people[4..]);
        Community("Italy");
        Community("Europe (Region)", members: people);

        Assert.Equal(["Where they play from: Spain 4 of them>/Community/Leaderboard?CommunityName=Spain, France 1 of them>/Community/Leaderboard?CommunityName=France"], Ties(Open()));
        Assert.Equal(["Communities with people from Spain: Example Crew 4 from Spain>/Community/Leaderboard?CommunityName=Example+Crew"], Ties(Open("Spain")));
        Assert.Empty(Ties(Open("France")));
        Assert.Equal("Where they play from: Spain Leaderboards: 4 players>/Community/Leaderboard?CommunityName=Spain, France Leaderboards: 2 players>/Community/Leaderboard?CommunityName=France", Ties(Open("Europe (Region)"))[0]);
    }

    private static string[] Ties(IRenderedFragment page) => page.FindAll(".cm-ties")
        .Select(ties => $"{ties.QuerySelector("h3")!.TextContent}: {string.Join(", ", ties.QuerySelectorAll("a").Select(link => $"{link.QuerySelector("b")!.TextContent} {link.QuerySelector("small")!.TextContent}>{link.GetAttribute("href")}"))}").ToArray();

    [Theory]
    [InlineData(Crew)]
    [InlineData("Peru")]
    [InlineData("Latin America (Region)")]
    public void ACommunityAndAPlaceThatAreThereTwiceOpenAllTheSame(string community)
    {
        IsEverythingThereTwice = true;
        Homes["Peru"] = 1;
        var player = Player("PlayerOne", 16_000, country: "Peru");
        foreach (var name in new[] { Crew, "Peru", "Latin America (Region)" }) Community(name, members: player);
        SignIn(player);

        var page = Open(community);

        Assert.Equal(["PlayerOne"], Ranked(page));
        Assert.StartsWith("1 member", About(page));
    }

    [Fact]
    [Trait("Verifies", "CBOARD-010")]
    public async Task ACountryWithNothingButGuestsShowsThemWhenAsked()
    {
        Community("Nepal", members: Player("PlayerOne", 16_000, country: "Peru"));

        var page = Open("Nepal");
        Assert.StartsWith("0 members | 1 guest", About(page));
        Assert.Empty(Ranked(page));

        await ShowGuestsAsync(page);
        Assert.Equal(["PlayerOne"], Ranked(page));
    }

    [Fact]
    public void ANameFullOfMarkupStaysAName()
    {
        const string name = "<img src=x onerror=alert(1)>";
        var player = Player(name, 16_000);
        Community(name, members: player);
        Session(player, Now.AddHours(-1));
        Played(name);

        var page = Open(name);

        Assert.Equal(name, page.Find("h1").TextContent);
        Assert.Equal([name], Ranked(page));
        Assert.Empty(page.FindAll("img[onerror]"));
    }
}
