using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Bunit;
using Moq;
using ScoreTracker.Leaderboards.Contracts;
using ScoreTracker.Leaderboards.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Web.Components.Leaderboards;
using ScoreTracker.Web.Pages.Leaderboards;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class LeaderboardNumbersPageTests : LeaderboardNumbersTestBase
{
    private const string Path = "/Leaderboards/Numbers";

    private IRenderedComponent<Numbers> Open(MixEnum mix = MixEnum.Phoenix2, params NumberCard[] cards)
    {
        GivenMix(mix);
        Mediator.Setup(m => m.Send(new GetNumberCardsQuery(mix), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new NumberCards(new LeaderboardsSummary(ReadAt, 104), cards.Length > 0
                ? cards
                : NumbersOn(mix).Select(n => new NumberCard(n, Array.Empty<LeaderboardRow>(), 0, null)).ToArray()));
        Nav.NavigateTo(Path);
        return RenderComponent<Numbers>();
    }

    [Theory]
    [InlineData(MixEnum.Phoenix, "Longest SSS+ Streak", "Charts Passed", new[] { "Bads", "Rough Games", "Leaderboards: Stage Breaks", "Most Tries" })]
    [InlineData(MixEnum.Phoenix2, "Longest SSS+ Streak", "Charts Passed", new[] { "Bads", "Rough Games", "Leaderboards: Stage Breaks", "Most Tries" })]
    [InlineData(MixEnum.Rise, "Longest SSS Streak", "Full Combos", new[] { "Bads", "Misses", "Most Tries" })]
    [InlineData(MixEnum.RiseArcade, "Longest SSS+ Streak", "Charts Passed", new[] { "Bads", "Misses", "Most Tries" })]
    [Trait("Verifies", "NUMBERS-010")]
    public void EachNumberOfTheMixHasACardInItsGroupThatOpensItsBoard(MixEnum mix, string streak, string passes, string[] rough)
    {
        var cut = Open(mix);

        Assert.Equal(new[] { "How Much", "How Well", "The Rough Side" }, Texts(cut.FindAll("section h6")));
        Assert.Equal(new[]
        {
            new[] { "Arrows Pressed", "Time Played", "Leaderboards: Plays", "Days Played" },
            new[] { "Perfects", streak, "Perfect Games", passes }, rough
        }, cut.FindAll("section").Select(s => Texts(s.QuerySelectorAll(".lb-card-head"))));
        Assert.Equal(new[] { "Arrows", "Time", "Plays", "Days", "Perfects", "Streak", "PerfectGames" }.Select(n => $"{Path}/{n}"),
            cut.FindAll("a.lb-card").Take(7).Select(c => c.GetAttribute("href")));
    }

    [Fact]
    [Trait("Verifies", "NUMBERS-010")]
    [Trait("Verifies", "NUMBERS-012")]
    [Trait("Verifies", "BOARDS-001")]
    public void ThePageSaysWhatTheSignsMeanUnderTheSectionsHeader()
    {
        var cut = Open();

        Assert.Equal("Counted from every play that reaches PIU Scores. + means at least that many, ≈ means about. How it's counted →",
            Text(cut.Find(".lb-say")));
        Assert.Equal(new[] { "+", "≈" }, Texts(cut.FindAll(".lb-say b")));
        Assert.Equal("/Leaderboards/HowItsCounted", cut.Find(".lb-say a").GetAttribute("href"));
        Assert.Single(cut.FindAll(".lb-h a"));
        Assert.Equal("By the Numbers", cut.Find(".olb-section-nav a[aria-current=page]").TextContent.Trim());
        Assert.Equal("By the Numbers", cut.FindComponent<LeaderboardsTabTitle>().Instance.Page);
        Assert.Contains("104 players", cut.Find(".olb-subtitle").TextContent);
    }

    [Fact]
    [Trait("Verifies", "NUMBERS-010")]
    [Trait("Verifies", "NUMBERS-012")]
    public void ACardShowsThreePlayersTheDottedLineAndYou()
    {
        SignIn();

        var cut = Open(cards: new NumberCard(LeaderboardKind.ArrowsPressed,
            new[] { Row(1, "PlayerOne", 2_689_379), Row(2, "PlayerTwo", 2_526_943), Row(3, "PlayerThree", 2_239_158) }, 21,
            Row(25, "", 1_131_468, isYou: true)));

        Assert.Equal(new[]
        {
            "#1 PlayerOne 2,689,379+", "#2 PlayerTwo 2,526,943+", "#3 PlayerThree 2,239,158+", "21 more", "#25 PlayerFifteen 1,131,468+"
        }, Texts(cut.Find(".challenge-lb").Children));
        Assert.Equal("#25 PlayerFifteen 1,131,468+", Text(Assert.Single(cut.FindAll(".mine"))));
        Assert.Equal($"/Player/{Viewer.Id}", cut.FindAll(".lb-h a").Single(a => Text(a) == "All of yours on one page →").GetAttribute("href"));
        Assert.Empty(cut.FindAll("a a"));
    }

    [Fact]
    [Trait("Verifies", "NUMBERS-010")]
    public void SomebodyInTheTopThreeIsMarkedThereAndNobodyInBetweenDrawsNoLine()
    {
        SignIn();

        var cut = Open(cards: new[]
        {
            new NumberCard(LeaderboardKind.Plays, new[] { Row(1, "PlayerOne", 9), Row(2, "", 8, isYou: true), Row(3, "PlayerThree", 7) }, 0, null),
            new NumberCard(LeaderboardKind.DaysPlayed, new[] { Row(1, "PlayerOne", 9), Row(2, "PlayerTwo", 8), Row(3, "PlayerThree", 7) }, 0,
                Row(3, "", 7, isYou: true))
        });

        var cards = cut.FindAll(".challenge-lb");
        Assert.Equal(new[] { "#1 PlayerOne 9+", "#2 PlayerFifteen 8+", "#3 PlayerThree 7+" }, Texts(cards[0].Children));
        Assert.Equal(new[] { "#1 PlayerOne 9+", "#2 PlayerTwo 8+", "#3 PlayerThree 7+", "#3 PlayerFifteen 7+" }, Texts(cards[1].Children));
        Assert.Equal(2, cut.FindAll(".mine").Count);
    }

    [Fact]
    [Trait("Verifies", "NUMBERS-010")]
    [Trait("Verifies", "NUMBERS-011")]
    public void MostTriesNamesTheChartOfEachPlayer()
    {
        var tried = new PlayerFigures { Numbers = new NumberFigures { MostTries = 41, MostTriesChartId = Paradoxx.Id } };
        var gone = new PlayerFigures { Numbers = new NumberFigures { MostTries = 9, MostTriesChartId = Guid.NewGuid() } };

        var cut = Open(cards: new NumberCard(LeaderboardKind.MostTries,
            new[] { Row(1, "PlayerSix", 41, tried), Row(2, "PlayerSeven", 9, gone) }, 0, null));

        Assert.Equal(new[] { "#1 PlayerSix Paradoxx 41+", "#2 PlayerSeven 9+" }, Texts(cut.Find(".challenge-lb").Children));
        Assert.Equal("S26", cut.Find(".lb-on img").GetAttribute("alt"));
        Assert.Empty(cut.FindAll("a a"));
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
    }
}
