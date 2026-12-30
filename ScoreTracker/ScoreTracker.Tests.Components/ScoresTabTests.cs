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
    [InlineData(MixEnum.Rise, "World")]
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

    private static User Person(Guid id, string name) => new(id, name, true, null, new Uri("https://piu.test/a.png"), null);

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
