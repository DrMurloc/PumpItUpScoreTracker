using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Bunit;
using Moq;
using ScoreTracker.Domain.Records;
using ScoreTracker.Leaderboards.Contracts;
using ScoreTracker.Leaderboards.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web.Components.Leaderboards;
using ScoreTracker.Web.Pages.Leaderboards;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class LeaderboardOverviewPageTests : LeaderboardNumbersTestBase
{
    private const string Path = "/Leaderboards";

    private static readonly EveryoneTogether Together =
        new(159_695_335, TimeSpan.FromHours(6_606) + TimeSpan.FromMinutes(59), 217_779, 10_752);

    private readonly List<BoardInBrief> _boards = new();
    private readonly List<Climb> _climbing = new();

    private void GivenBoard(LeaderboardKind board, int players, LeaderboardRow leader, LeaderboardRow? you = null)
    {
        _boards.Add(new BoardInBrief(board, players, leader, you));
    }

    private void GivenClimb(LeaderboardKind board, int place, int gained, string name, bool isYou = false, bool isRival = false,
        bool isClubmate = false)
    {
        _climbing.Add(new Climb(board, Row(place, name, 900, isYou: isYou) with
        {
            Seen = new PlayerVisibility(true, isYou, true, isRival, isClubmate ? new[] { Name.From("Example Crew") } : Array.Empty<Name>()),
            PlaceOnMonday = place + gained
        }, gained));
    }

    private IRenderedComponent<Overview> Open(MixEnum mix = MixEnum.Phoenix2, int players = 104)
    {
        GivenMix(mix);
        Mediator.Setup(m => m.Send(new GetLeaderboardsOverviewQuery(mix), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new LeaderboardsOverview(new LeaderboardsSummary(ReadAt, players), _boards, _climbing, Together));
        Nav.NavigateTo(Path);
        return RenderComponent<Overview>();
    }

    public static TheoryData<bool, LeaderboardKind, string, string, string> Lines()
    {
        var data = new TheoryData<bool, LeaderboardKind, string, string, string>();
        foreach (var signedIn in new[] { true, false })
        {
            data.Add(signedIn, LeaderboardKind.Pumbility, "PUMBILITY", "Best 50 charts", "/Leaderboards/Rankings");
            data.Add(signedIn, LeaderboardKind.Completion, "Leaderboards: Completion", "Every chart passed", "/Leaderboards/Rankings?b=comp");
            data.Add(signedIn, LeaderboardKind.Hardmode, "Hardmode", "Charts few players keep", "/Leaderboards/Rankings?b=hard");
            data.Add(signedIn, LeaderboardKind.CoOp, "CO-OP", "Completion, every co-op", "/Leaderboards/Rankings?b=coop");
            data.Add(signedIn, LeaderboardKind.ChartFirsts, "Chart #1s", "Best score here on a chart", "/Leaderboards/Rankings?b=firsts");
            data.Add(signedIn, LeaderboardKind.WeeklyCharts, "Weekly Charts", "Best 4 each week", "/Leaderboards/Challenges");
            data.Add(signedIn, LeaderboardKind.DailyStep, "Daily Step", "Every day's chart", "/Leaderboards/Challenges?b=daily");
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(Lines))]
    [Trait("Verifies", "BOARDS-020")]
    public void ALineNamesItsBoardSaysWhatItIsAndOpensIt(bool signedIn, LeaderboardKind board, string name, string line, string address)
    {
        if (signedIn) SignIn();
        GivenBoard(board, 30, Row(1, "PlayerOne", 900));

        var link = Open().Find("a.lb-lead");

        Assert.Equal((address, name, line), (link.GetAttribute("href"), Text(link.QuerySelector("b")!), Text(link.QuerySelector(".lb-lead-name small")!)));
    }

    [Fact]
    [Trait("Verifies", "BOARDS-019")]
    [Trait("Verifies", "BOARDS-020")]
    public void SignedInYouSeeWhoLeadsAndWhereYouStand()
    {
        SignIn();
        GivenBoard(LeaderboardKind.Pumbility, 104, Row(1, "PlayerOne", 19_669.4), Row(40, "", 17_828.4, isYou: true));
        GivenBoard(LeaderboardKind.CoOp, 32, Row(1, "PlayerTwo", 90.34));
        GivenBoard(LeaderboardKind.WeeklyCharts, 91, Row(1, "PlayerThree", 32_137), Row(27, "", 20_375, isYou: true) with { PlaceOnMonday = 26 });
        GivenBoard(LeaderboardKind.DailyStep, 91, Row(1, "PlayerThree", 37_440), Row(41, "", 16_935, isYou: true) with { PlaceOnMonday = 45 });

        var cut = Open();

        Assert.Equal("Leaderboards: Where You Stand", Text(cut.Find("h6")));
        Assert.Equal(new[] { "Leaderboards: Board", "Leaderboards: leader", "You", "" }, Texts(cut.Find(".lb-lead-head").Children));
        Assert.Equal(new[] { "#1 PlayerOne 19,669", "#1 PlayerTwo 90.3%", "#1 PlayerThree 32,137", "#1 PlayerThree 37,440" },
            cut.FindAll(".lb-lead-top").Select(l => string.Join(' ', Texts(l.Children))));
        Assert.Equal(new[] { "#40 17,828", "Not on it yet", "#27 ▼1 20,375", "#41 ▲4 16,935" },
            cut.FindAll(".lb-lead .lb-lead-you").Select(l => string.Join(' ', Texts(l.Children))));
        Assert.Contains("--rarity-emerald", cut.Find(".lb-lead .lb-lead-you b").GetAttribute("style"));
        Assert.Equal(4, cut.FindAll(".lb-lead-top img.user-label-avatar").Count);
        Assert.Empty(cut.FindAll("a a"));
        Assert.Empty(cut.FindAll(".lb-lead-alone"));
    }

    [Fact]
    [Trait("Verifies", "BOARDS-020")]
    public void AVisitorSeesWhoLeadsAndNoPlaceOfTheirs()
    {
        GivenBoard(LeaderboardKind.Pumbility, 104, Row(1, "PlayerOne", 19_669.4));

        var cut = Open();

        Assert.Equal("Who Leads", Text(cut.Find("h6")));
        Assert.Equal(new[] { "Leaderboards: Board", "Leaderboards: leader", "" }, Texts(cut.Find(".lb-lead-head").Children));
        Assert.Equal("#1 PlayerOne 19,669", string.Join(' ', Texts(cut.Find(".lb-lead-top").Children)));
        Assert.Empty(cut.FindAll(".lb-lead-you"));
        Assert.Equal(2, cut.FindAll(".lb-lead-alone").Count);
        Assert.DoesNotContain("Not on it yet", cut.Markup);
    }

    [Fact]
    [Trait("Verifies", "BOARDS-021")]
    [Trait("Verifies", "VISIBLE-005")]
    public void EachClimberIsNamedWithThePlacesGainedTheirPlaceAndTheBoard()
    {
        SignIn();
        GivenClimb(LeaderboardKind.Completion, 15, 6, "PlayerOne");
        GivenClimb(LeaderboardKind.Pumbility, 51, 5, "PlayerTwo", isClubmate: true);
        GivenClimb(LeaderboardKind.Hardmode, 4, 5, "PlayerThree", isRival: true);
        GivenClimb(LeaderboardKind.CoOp, 37, 4, "PlayerFour", isRival: true, isClubmate: true);
        GivenClimb(LeaderboardKind.DailyStep, 6, 1, "", isYou: true);

        var climbs = Open().FindAll(".lb-climb");

        Assert.Equal(new[]
        {
            "▲6 PlayerOne #15 Leaderboards: Completion", "▲5 PlayerTwo #51 PUMBILITY", "▲5 PlayerThree #4 Hardmode", "▲4 PlayerFour #37 CO-OP",
            "▲1 PlayerFifteen #6 Daily Step"
        }, climbs.Select(c => string.Join(' ', Texts(c.Children))));
        Assert.Equal(new[] { "", "is-community", "is-rival", "is-both", "weekly-lb-me" },
            climbs.Select(c => string.Join(' ', c.ClassList.Except(new[] { "lb-climb" }))));
        Assert.Equal(_climbing.Select(c => $"/Player/{c.Row.Player.Id}"), climbs.Select(c => c.QuerySelector("a")!.GetAttribute("href")));
    }

    [Fact]
    [Trait("Verifies", "BOARDS-021")]
    public void WhenNobodyHasMovedUpItSaysSo()
    {
        var cut = Open();

        Assert.Equal("Nobody has moved up this week.", Text(cut.Find(".lb-foot")));
        Assert.Empty(cut.FindAll(".lb-climb"));

        GivenClimb(LeaderboardKind.Completion, 15, 6, "PlayerOne");
        Assert.Empty(Open().FindAll(".lb-foot"));
    }

    [Fact]
    [Trait("Verifies", "BOARDS-022")]
    [Trait("Verifies", "NUMBERS-012")]
    public void EveryoneTogetherShowsFourSumsEachWithItsSign()
    {
        var cut = Open();

        var section = cut.Find(".lb-everyone");
        Assert.Equal(new[] { "Arrows Pressed 159,695,335+", "Time Played 6,606h+", "Leaderboards: Plays 217,779+", "Perfect Games 10,752" },
            section.QuerySelectorAll(".cmp-tile").Select(t => string.Join(' ', Texts(t.Children))));
        Assert.Equal(("Everyone Together", "By the Numbers →", "/Leaderboards/Numbers"), (Text(section.QuerySelector("h6")!),
            Text(section.QuerySelector("a")!), section.QuerySelector("a")!.GetAttribute("href")));
    }

    [Theory]
    [InlineData(MixEnum.Phoenix, 857, "857 players")]
    [InlineData(MixEnum.Phoenix2, 104, "104 players")]
    [InlineData(MixEnum.Rise, 13, "13 players so far")]
    [InlineData(MixEnum.RiseArcade, 10, "10 players so far")]
    [Trait("Verifies", "BOARDS-001")]
    [Trait("Verifies", "BOARDS-020")]
    public void ItIsTheSectionsFirstPageAndAsksForNothingBeyondItsOneQuery(MixEnum mix, int players, string counted)
    {
        SignIn();
        GivenBoard(LeaderboardKind.Pumbility, players, Row(1, "PlayerOne", 19_669));

        var cut = Open(mix, players);

        var pages = cut.FindAll(".olb-section-nav a");
        Assert.Equal(new[] { "Overview", "Leaderboards: Rankings", "Weekly & Daily", "By the Numbers", "How It's Counted" }, Texts(pages));
        Assert.Equal((Path, "page"), (pages[0].GetAttribute("href"), pages[0].GetAttribute("aria-current")));
        Assert.Equal("Overview", cut.FindComponent<LeaderboardsTabTitle>().Instance.Page);
        Assert.EndsWith($" · {counted}", cut.Find(".olb-subtitle").TextContent);
        Assert.Single(Mediator.Invocations);
    }

    [Theory]
    [InlineData(MixEnum.XX)]
    [InlineData(MixEnum.Prime2)]
    [Trait("Verifies", "BOARDS-001")]
    public void AnOlderMixGoesToRankings(MixEnum mix)
    {
        var cut = Open(mix);

        Assert.EndsWith("/Leaderboards/Rankings", Nav.Uri);
        Assert.Empty(cut.Markup.Trim());
        Assert.Empty(Mediator.Invocations);
    }
}
