using Bunit;
using MediatR;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Moq;
using ScoreTracker.Communities.Contracts.Queries;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.OfficialMirror.Contracts;
using ScoreTracker.OfficialMirror.Contracts.Queries;
using ScoreTracker.PlayerProgress.Contracts.Queries;
using ScoreTracker.Rivals.Contracts;
using ScoreTracker.Rivals.Contracts.Queries;
using ScoreTracker.ScoreLedger.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web.Components;
using Xunit;
using LeaderboardScope = ScoreTracker.Web.Components.ChartLeaderboardScopes.LeaderboardScope;

namespace ScoreTracker.Tests.Components;

public sealed class ScoresTabTests : OneChartTestBase
{
    private static readonly Guid Friend = Guid.NewGuid();
    private static readonly Guid Rival = Guid.NewGuid();
    private static readonly Guid Stranger = Guid.NewGuid();
    private static readonly Guid Quiet = Guid.NewGuid();

    [Fact]
    [Trait("Verifies", "CHARTLB-020")]
    public async Task EveryBoardOfThePlayersIsInOneListWithTheirPlaceOnIt()
    {
        SignIn();
        Everybody();

        var dialog = Open();
        Assert.Equal(["World, #4 of 4", "Account: Your peers, …", "Rivals, …", "Club, …", "Competitive level ±0.5, …", "PUMBILITY peers, …", "Official board, …", "Official board, with PIU Scores, …"], Listed(dialog));
        Mediator.Verify(m => m.Send(It.IsAny<GetOfficialChartBoardQuery>(), It.IsAny<CancellationToken>()), Times.Never);
        await dialog.Find(".cd-line .whose").PointerDownAsync(new PointerEventArgs());

        dialog.WaitForAssertion(() => Assert.Equal(["World, #4 of 4", "Account: Your peers, #2 of 2", "Rivals, #2 of 2", "Club, #2 of 2", "Competitive level ±0.5, #2 of 2", "PUMBILITY peers, #1 of 1", "Official board, Top 2", "Official board, with PIU Scores, 3 players"], Listed(dialog)));
        Assert.Equal(["Communities", "Like you", "piugame.com"], dialog.FindAll(".cd-line optgroup").Select(group => group.GetAttribute("label")));
        Assert.Equal("You’re #4 of 4", Plain(dialog, ".cd-line .many"));
    }

    [Theory]
    [Trait("Verifies", "CHARTLB-020")]
    [InlineData(MixEnum.Phoenix2, "World|Official board|Official board, with PIU Scores")]
    [InlineData(MixEnum.Rise, "World|Official board")]
    [InlineData(MixEnum.RiseArcade, "World|Official board")]
    public void AGuestHasTheBoardsThatAreThereForThem(MixEnum mix, string boards)
    {
        Everybody();

        var dialog = Open(mix: mix);

        Assert.Equal(boards.Split('|'), dialog.FindAll(".cd-line option").Select(row => row.GetAttribute("value")));
        Assert.Equal("4 passed", Plain(dialog, ".cd-line .many"));
    }

    [Fact]
    [Trait("Verifies", "CHARTLB-020")]
    public void AMixScoredInLettersHasNoBoardAndSaysWhy()
    {
        var dialog = Open(mix: MixEnum.XX);

        Assert.Empty(dialog.FindAll(".cd-line, .piu-board"));
        Assert.Contains("XX is scored in letters, so there’s no board.", Plain(dialog, ".cd-panel"));
    }

    [Theory]
    [Trait("Verifies", "DETAILS-010")]
    [InlineData(LeaderboardScope.Rivals, "Rivals")]
    [InlineData(LeaderboardScope.Community, "Club")]
    [InlineData(LeaderboardScope.CompetitivePeers, "Competitive level ±0.5")]
    [InlineData(LeaderboardScope.PumbilityPeers, "PUMBILITY peers")]
    [InlineData(LeaderboardScope.Official, "Official board, with PIU Scores")]
    [InlineData(LeaderboardScope.Region, "World")]
    [InlineData(LeaderboardScope.LowestPassing, "World")]
    public void ItOpensOnTheBoardThePageNamesOrOnTheWorldsWhereThatIsNotThere(LeaderboardScope asked, string shown)
    {
        SignIn();
        Everybody();

        var dialog = Open(more: p => p.Add(d => d.BoardScope, asked).Add(d => d.BoardCommunity, Name.From("Club")).Add(d => d.BoardSupplemented, true));

        Assert.Equal(shown, dialog.Find(".cd-line option[data-on]").GetAttribute("value"));
        Assert.EndsWith($", {shown}", dialog.Find(".piu-board").GetAttribute("aria-label"));
    }

    [Fact]
    [Trait("Verifies", "DETAILS-010")]
    [Trait("Verifies", "CHARTLB-020")]
    public void OpenedOverAnotherPlayersChartsItNamesThemAndTheirPlace()
    {
        SignIn();
        Everybody();
        Users.Setup(u => u.GetUser(Friend, It.IsAny<CancellationToken>())).ReturnsAsync(Person(Friend, "Friend"));
        Mediator.Setup(m => m.Send(It.Is<GetCompetitivePlayersQuery>(q => q.Subject == Friend), It.IsAny<CancellationToken>())).ReturnsAsync([Friend, Stranger]);

        var dialog = Open(more: p => p.Add(d => d.BoardScope, LeaderboardScope.CompetitivePeers).Add(d => d.BoardSubject, Friend));

        Assert.Equal(("Players like Friend", "Friend is #2 of 2"), (dialog.Find(".cd-line option[data-on]").GetAttribute("value"), Plain(dialog, ".cd-line .many")));
    }

    [Theory]
    [Trait("Verifies", "CHARTLB-020")]
    [InlineData(LeaderboardScope.Rivals, "Rivals")]
    [InlineData(LeaderboardScope.World, "World")]
    [InlineData(LeaderboardScope.Community, "Club")]
    public void WhicheverBoardAnotherPlayersPageAsksForTheirPeersAreInTheListToo(LeaderboardScope asked, string shown)
    {
        SignIn();
        Everybody();
        Users.Setup(u => u.GetUser(Friend, It.IsAny<CancellationToken>())).ReturnsAsync(Person(Friend, "Friend"));

        var dialog = Open(more: p => p.Add(d => d.BoardScope, asked).Add(d => d.BoardCommunity, Name.From("Club")).Add(d => d.BoardSubject, Friend));

        Assert.Equal(shown, dialog.Find(".cd-line option[data-on]").GetAttribute("value"));
        Assert.Contains("Players like Friend", dialog.FindAll(".cd-line option").Select(row => row.GetAttribute("value")));
    }

    [Fact]
    public void WhoIsMarkedAndWhatStandsUnderAreTheBoards()
    {
        SignIn();
        Everybody();

        var dialog = Open(more: p => p.Add(d => d.BoardScope, LeaderboardScope.Rivals));

        Assert.Equal(["Rival", "Owner"], dialog.FindAll(".piu-board > .row .who a, .piu-board > .row .who .name").Select(Plain).Distinct());
        Assert.Equal("One more rival has not played this.", Plain(dialog, ".cd-note"));
    }

    [Fact]
    [Trait("Verifies", "CHARTLB-002")]
    public void APrivatePlayerIsOnNoBoard()
    {
        Mediator.Setup(m => m.Send(It.IsAny<GetPhoenixScoresForChartQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([On(Friend, "Friend", 990_000), On(Stranger, "Anonymous", 995_000) with { IsPublic = false }]);

        var dialog = Open();

        Assert.Equal("1 passed", Plain(dialog, ".cd-line .many"));
        Assert.DoesNotContain("995,000", dialog.Markup);
    }

    [Fact]
    [Trait("Verifies", "CHARTLB-020")]
    public async Task ALongBoardTurnsFiftyAtATimeGoesToYourPlaceAndFindsAPlayer()
    {
        SignIn();
        Mediator.Setup(m => m.Send(It.IsAny<GetPhoenixScoresForChartQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Enumerable.Range(1, 122).Select(at => at == 120 ? On(Owner.Id, "Owner", 999_000 - at) : On(Guid.NewGuid(), at == 77 ? "Luzbel" : $"Player{at:000}", 999_000 - at)));
        var dialog = Open();
        Assert.Equal((50, "1"), (dialog.FindAll(".piu-board > .row:not(.pinned)").Count, Plain(dialog, ".piu-board > .row .place")));
        Assert.Empty(dialog.FindAll(".piu-pager a"));

        await dialog.Find(".pinned button.go").ClickAsync(new MouseEventArgs());
        Assert.Equal(("101", 22), (Plain(dialog, ".piu-board > .row .place"), dialog.FindAll(".piu-board > .row").Count));

        await dialog.Find(".cd-line .piu-iconbtn").ClickAsync(new MouseEventArgs());
        await dialog.Find(".cd-panel input[type=search]").ChangeAsync(new ChangeEventArgs { Value = "luz" });
        Assert.Equal(["77"], dialog.FindAll(".piu-board > .row .place").Select(Plain));

        await dialog.Find("button.go[data-way-to]").ClickAsync(new MouseEventArgs());
        Assert.Equal("51", Plain(dialog, ".piu-board > .row .place"));
        Assert.Single(dialog.FindAll(".cd-line .whose"));
    }

    [Fact]
    public async Task ABoardThatFailsSaysSoAndIsReadAgainByAPress()
    {
        Mediator.SetupSequence(m => m.Send(It.IsAny<GetPhoenixScoresForChartQuery>(), It.IsAny<CancellationToken>())).ThrowsAsync(new InvalidOperationException()).ReturnsAsync([On(Stranger, "Stranger", 995_000)]);
        var dialog = Open();
        Assert.Empty(dialog.FindAll(".piu-board"));

        await dialog.Find(".cd-panel .piu-notice button").ClickAsync(new MouseEventArgs());

        Assert.Single(dialog.FindAll(".piu-board > .row"));
    }

    [Fact]
    [Trait("Verifies", "CHARTLB-020")]
    public void WithoutPeersThePumbilityBoardSaysWhyItIsEmpty()
    {
        SignIn();
        Mediator.Setup(m => m.Send(It.IsAny<GetPumbilityPeersQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync([]);

        var dialog = Open(more: p => p.Add(d => d.BoardScope, LeaderboardScope.PumbilityPeers));

        Assert.StartsWith("You have no PUMBILITY peers for this type yet", Plain(dialog, ".piu-board .none"));
        Assert.Equal("PUMBILITY peers, No peers yet.", dialog.Find(".cd-line option[data-on]").TextContent);
    }

    [Theory]
    [Trait("Verifies", "CHARTLB-002")]
    [Trait("Verifies", "PLACE-005")]
    [InlineData("Peru", FeatureState.Live, "Friend|Owner")]
    [InlineData("Peru", FeatureState.Dark, "Friend|Owner")]
    [InlineData("Brazil", FeatureState.Live, "Friend|QuietShoes|Owner")]
    public async Task OfAPlaceYouAreAGuestOfYourPeersHoldOnlyWhoIsPublic(string home, FeatureState map, string players)
    {
        SignIn();
        Everybody();
        YourPeersAre("Brazil", home);
        Toggles.Set(FeatureToggle.CommunityMap, map);

        var dialog = Open();
        await dialog.Find(".cd-line select").ChangeAsync(new ChangeEventArgs { Value = "Account: Your peers" });

        Assert.Equal(players.Split('|'), Names(dialog));
        Assert.Equal(home == "Brazil", dialog.Markup.Contains("QuietShoes"));
    }

    [Fact]
    [Trait("Verifies", "CHARTLB-020")]
    public async Task ASourceOfYourOwnStandingLeavesThePlayerThePageIsAbout()
    {
        TheirBestIs(Best(984_156));
        Everybody();
        Users.Setup(u => u.GetUser(Friend, It.IsAny<CancellationToken>())).ReturnsAsync(Person(Friend, "Friend"));
        Mediator.Setup(m => m.Send(It.IsAny<GetScoresAmongPeersQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(new ScoresAmongPeers(new Dictionary<PhoenixScore, PeerStanding>
        {
            [984_156] = new(30, 26, 10, 0, 0, [new PeerStandingSource(PeerSourceKind.CompetitiveLevel, null, null, false, false, 30, 26, 10, 0)], null)
        }, null, null));
        var dialog = Open(more: p => p.Add(d => d.BoardScope, LeaderboardScope.CompetitivePeers).Add(d => d.BoardSubject, Friend));

        await dialog.Find(".cd-yours button.piu-score").ClickAsync(new MouseEventArgs());
        await dialog.Find(".cd-yours .groups > .row").ClickAsync(new MouseEventArgs());

        var boards = dialog.FindAll(".cd-line option").Select(row => row.GetAttribute("value")).ToArray();
        Assert.Equal("Competitive level ±0.5", dialog.Find(".cd-line option[data-on]").GetAttribute("value"));
        Assert.Contains("Players like Friend", boards);
        Assert.Single(boards, "Competitive level ±0.5");
    }

    [Fact]
    [Trait("Verifies", "CHARTLB-020")]
    public async Task TheListPressedBeforeTheBoardsAreThereHasEveryPlaceOnceTheyAre()
    {
        SignIn();
        Everybody();
        var world = new TaskCompletionSource<IEnumerable<UserPhoenixScore>>();
        Mediator.Setup(m => m.Send(It.IsAny<GetPhoenixScoresForChartQuery>(), It.IsAny<CancellationToken>())).Returns(world.Task);
        var dialog = Open();

        await dialog.Find(".cd-line .whose").PointerDownAsync(new PointerEventArgs());
        await dialog.InvokeAsync(() => world.SetResult([On(Owner.Id, "Owner", 984_156)]));

        dialog.WaitForAssertion(() => Assert.DoesNotContain(Listed(dialog), row => row.EndsWith('…')));
        Assert.Equal(8, Listed(dialog).Count);
    }

    [Theory]
    [Trait("Verifies", "GAMELIB-007")]
    [Trait("Verifies", "CHARTLB-020")]
    [InlineData(MixEnum.Phoenix2, 300, 900_000, false, "999,701 gets you on it")]
    [InlineData(MixEnum.Phoenix, 100, 900_000, false, "999,901 gets you on it")]
    [InlineData(MixEnum.Phoenix2, 299, 900_000, false, null)]
    [InlineData(MixEnum.Phoenix2, 300, 999_700, false, null)]
    [InlineData(MixEnum.Phoenix2, 300, 900_000, true, null)]
    public void AFullOfficialBoardSaysWhatGetsYouOnIt(MixEnum mix, int rows, int best, bool withPiuScores, string? says)
    {
        TheirBestIs(Best(best));
        Mediator.Setup(m => m.Send(It.IsAny<GetOfficialChartBoardQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(TheirBoard(rows));

        var dialog = Open(mix: mix, more: p => p.Add(d => d.BoardScope, LeaderboardScope.Official).Add(d => d.BoardSupplemented, withPiuScores));

        Assert.Equal(says == null ? 0 : 1, dialog.FindAll(".piu-board > .pinned").Count);
        if (says == null) return;
        Assert.Contains(says, Plain(dialog, ".piu-board > .pinned"));
        Assert.Contains($"{best:N0}", Plain(dialog, ".piu-board > .pinned"));
        Assert.Equal("–", Plain(dialog, ".piu-board > .pinned .place"));
    }

    [Fact]
    [Trait("Verifies", "GAMELIB-007")]
    public void ARunThatBrokeIsNotToldWhatGetsItOnTheOfficialBoard()
    {
        TheirBestIs(Best(900_000, isBroken: true));
        Mediator.Setup(m => m.Send(It.IsAny<GetOfficialChartBoardQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(TheirBoard(300));

        Assert.Empty(Open(more: p => p.Add(d => d.BoardScope, LeaderboardScope.Official)).FindAll(".piu-board > .pinned"));
    }

    [Fact]
    [Trait("Verifies", "CHARTLB-020")]
    public async Task OnAMixWithoutOfficialBoardsTheOneThereIsSaysWhyItIsEmpty()
    {
        Everybody();
        var dialog = Open(mix: MixEnum.Rise);
        Assert.Equal("World", dialog.Find(".cd-line option[data-on]").GetAttribute("value"));

        await dialog.Find(".cd-line select").ChangeAsync(new ChangeEventArgs { Value = "Official board" });

        Assert.Equal("Official board, No board", dialog.Find(".cd-line option[data-on]").TextContent);
        Assert.Equal("The official site doesn't publish a board for this chart.", Plain(dialog, ".piu-board .none"));
        Mediator.Verify(m => m.Send(It.IsAny<GetOfficialChartBoardQuery>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, true)]
    public void ALongNameGivesThePlaceALineOfItsOwn(bool withPiuScores, bool isLong)
    {
        Everybody();

        var dialog = Open(more: p => p.Add(d => d.BoardScope, LeaderboardScope.Official).Add(d => d.BoardSupplemented, withPiuScores));

        Assert.Equal(isLong, dialog.Find(".cd-line").HasAttribute("data-wide"));
    }

    [Fact]
    [Trait("Verifies", "CHARTLB-020")]
    public async Task APrivatePlayerOnABoardIsFoundByTheNameTheBoardShows()
    {
        SignIn();
        Everybody();
        YourPeersAre("Brazil", "Brazil");
        Mediator.Setup(m => m.Send(It.Is<GetPhoenixRecordsForCommunityQuery>(q => q.CommuityName == "Brazil"), It.IsAny<CancellationToken>()))
            .ReturnsAsync([.. Enumerable.Range(1, 60).Select(at => On(Guid.NewGuid(), $"Player{at:00}", 999_000 - at)), On(Quiet, "Anonymous", 991_234) with { IsPublic = false }]);
        var dialog = Open(more: p => p.Add(d => d.BoardScope, LeaderboardScope.Region));

        await dialog.Find(".cd-line .piu-iconbtn").ClickAsync(new MouseEventArgs());
        await dialog.Find(".cd-panel input[type=search]").ChangeAsync(new ChangeEventArgs { Value = "quiet" });

        Assert.Equal(["QuietShoes"], Names(dialog));
    }

    private static User Person(Guid id, string name, bool isPublic = true) => new(id, name, isPublic, null, new Uri("https://piu.test/a.png"), null);

    private static string[] Names(IRenderedFragment dialog) => dialog.FindAll(".piu-board > .row .who .name").Select(Plain).ToArray();

    [Theory]
    [Trait("Verifies", "SUPPL-004")]
    [InlineData(0, null)]
    [InlineData(1, "1 player from PIU Scores.")]
    [InlineData(2, "2 players from PIU Scores.")]
    public void TheOfficialBoardSaysHowManyPlayersWereFoldedIn(int folded, string? says)
    {
        var board = TheirBoard(4);
        Mediator.Setup(m => m.Send(It.IsAny<GetOfficialChartBoardQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(board with { Entries = board.Entries.Select((entry, at) => entry with { IsSupplemented = at < folded }).ToArray() });

        var under = Plain(Open(more: p => p.Add(d => d.BoardScope, LeaderboardScope.Official).Add(d => d.BoardSupplemented, true)), ".cd-note").Split(", with ");

        Assert.StartsWith("Official board data, as of 10 Jul", under[0]);
        Assert.Equal(says, under.ElementAtOrDefault(1));
    }

    private static OfficialChartBoardRecord TheirBoard(int rows) =>
        new(When, Enumerable.Range(1, rows).Select(at => new OfficialChartBoardEntryRecord(at, new OfficialPlayerRecord(at, $"PLAYER{at}#{at:0000}", null, null), 1_000_000 - at)).ToArray());

    private void YourPeersAre(string place, string home)
    {
        var id = Guid.NewGuid();
        Toggles.Set(FeatureToggle.CommunityMap, FeatureState.Live);
        UiSettings.Setup(s => s.GetSetting(PeerSourceSelection.SettingKey, It.IsAny<CancellationToken>(), It.IsAny<Guid?>())).ReturnsAsync((PeerSourceSelection.Nothing with { CommunityIds = new HashSet<Guid> { id } }).Serialize());
        Users.Setup(u => u.GetUser(Owner.Id, It.IsAny<CancellationToken>())).ReturnsAsync(Owner with { Country = home });
        Users.Setup(u => u.GetUsers(It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>())).ReturnsAsync([Person(Friend, "Friend"), Person(Quiet, "QuietShoes", false), Owner]);
        Mediator.Setup(m => m.Send(It.IsAny<GetMyCommunitiesQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync([new CommunityOverviewRecord(place, CommunityPrivacyType.Public, 3, true, id)]);
        Mediator.Setup(m => m.Send(It.Is<GetPhoenixRecordsForCommunityQuery>(q => q.CommuityName == place), It.IsAny<CancellationToken>()))
            .ReturnsAsync([On(Quiet, "Anonymous", 991_234) with { IsPublic = false }, On(Friend, "Friend", 995_000), On(Owner.Id, "Owner", 984_156)]);
    }

    private static RivalSubject ARival(Guid id, string name) => new(Guid.NewGuid(), id, null, name, null, true, default, When);

    private static IReadOnlyList<string> Listed(IRenderedFragment dialog) => dialog.FindAll(".cd-line option").Select(row => row.TextContent).ToArray();

    private void Everybody()
    {
        Mediator.Setup(m => m.Send(It.IsAny<GetPhoenixScoresForChartQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([On(Stranger, "Stranger", 995_000), On(Friend, "Friend", 990_000), On(Owner.Id, "Owner", 984_156), On(Rival, "Rival", 985_000)]);
        Users.Setup(u => u.GetUsers(It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>())).ReturnsAsync([Person(Friend, "Friend"), Person(Rival, "Rival"), Person(Stranger, "Stranger"), Owner]);
        Mediator.Setup(m => m.Send(It.IsAny<GetMyCommunitiesQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync([new CommunityOverviewRecord("Club", CommunityPrivacyType.Public, 2, false, Guid.NewGuid())]);
        Mediator.Setup(m => m.Send(It.IsAny<GetCommunityMembersQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync([Friend]);
        Mediator.Setup(m => m.Send(It.IsAny<GetPhoenixRecordsForCommunityQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync([On(Friend, "Friend", 990_000), On(Owner.Id, "Owner", 984_156)]);
        Mediator.Setup(m => m.Send(It.IsAny<GetCompetitivePlayersQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync([Friend, Owner.Id]);
        Mediator.Setup(m => m.Send(It.IsAny<GetPumbilityPeersQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync([]);
        Mediator.Setup(m => m.Send(It.IsAny<GetMyRivalsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([ARival(Rival, "Rival"), ARival(Guid.NewGuid(), "Absent")]);
        Mediator.Setup(m => m.Send(It.IsAny<GetRivalScoresForChartsQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(new RivalChartScores(null, new Dictionary<Guid, IReadOnlyList<RivalChartScore>>
        {
            [NineteenFifty.Id] = [new RivalChartScore(Guid.NewGuid(), Rival, null, "Rival", null, 985_000, null, false, RivalScoreSource.Site)]
        }));
        Mediator.Setup(m => m.Send(It.IsAny<GetOfficialChartBoardQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((GetOfficialChartBoardQuery q, CancellationToken _) => new OfficialChartBoardRecord(When, Enumerable.Range(1, q.Supplemented ? 3 : 2).Select(at => new OfficialChartBoardEntryRecord(at, new OfficialPlayerRecord(at, $"PLAYER{at}#000{at}", null, null), 1_000_000 - at, at == 3)).ToArray()));
    }
}
