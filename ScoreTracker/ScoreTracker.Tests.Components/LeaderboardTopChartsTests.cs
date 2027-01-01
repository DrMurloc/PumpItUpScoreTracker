using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Bunit;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Identity.Contracts.Queries;
using ScoreTracker.Leaderboards.Contracts;
using ScoreTracker.PlayerProgress.Contracts.Queries;
using ScoreTracker.ScoreLedger.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web.Components;
using ScoreTracker.Web.Components.Leaderboards;
using ScoreTracker.Web.Services.HomeDashboard;
using Xunit;
using ChartType = ScoreTracker.SharedKernel.Enums.ChartType;

namespace ScoreTracker.Tests.Components;

public sealed class LeaderboardTopChartsTests : ComponentTestBase
{
    private readonly Guid _player = Guid.NewGuid();
    private readonly List<Chart> _charts = new();
    private Chart? _opened;
    private GetTop50ForPlayerQuery? _asked;

    public LeaderboardTopChartsTests()
    {
        Services.AddScoped<ChartCatalogCache>();
        this.RenderInteractive();
        Mediator.Setup(m => m.Send(It.IsAny<GetChartsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => _charts.ToArray());
        GivenThePlayerIsSeen(PlayerVisibility.PublicOnly);
    }

    private void GivenThePlayerIsSeen(PlayerVisibility visibility)
    {
        Mediator.Setup(m => m.Send(It.Is<GetPlayersVisibilityQuery>(q => q.UserIds.Single() == _player), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, PlayerVisibility> { [_player] = visibility });
    }

    private Chart Chart(string song, int level, ChartType type = ChartType.Single, MixEnum mix = MixEnum.Phoenix2)
    {
        var chart = new Chart(Guid.NewGuid(), mix, new Song(song, SongType.Arcade, new Uri("https://example.com/art.png"),
            TimeSpan.FromMinutes(2), "Artist", Bpm.From(160, 160)), type, level, mix, null, 900);
        _charts.Add(chart);
        return chart;
    }

    private void GivenAPoolOf(int charts, MixEnum mix = MixEnum.Phoenix2)
    {
        var pool = Enumerable.Range(0, charts)
            .Select(i => new RecordedPhoenixScore(Chart($"Song {i}", 26 - i / 10, mix: mix).Id, 990_000, PhoenixPlate.MarvelousGame, false, default))
            .ToArray();
        Mediator.Setup(m => m.Send(It.IsAny<GetTop50ForPlayerQuery>(), It.IsAny<CancellationToken>()))
            .Callback<MediatR.IRequest<IEnumerable<RecordedPhoenixScore>>, CancellationToken>((q, _) => _asked = (GetTop50ForPlayerQuery)q)
            .ReturnsAsync(pool);
    }

    private IRenderedComponent<LeaderboardTopCharts> Open(LeaderboardKind board = LeaderboardKind.Pumbility,
        MixEnum mix = MixEnum.Phoenix2)
    {
        return RenderComponent<LeaderboardTopCharts>(p => p.Add(c => c.Mix, mix).Add(c => c.Board, board)
            .Add(c => c.UserId, _player).Add(c => c.OnOpenChart, chart => _opened = chart));
    }

    [Fact]
    [Trait("Verifies", "BOARDS-010")]
    public void ARowOpensToTheTwelveMostValuableOfThePoolEachWithItsGradeAndValue()
    {
        GivenAPoolOf(50);

        var cut = Open();

        var cards = cut.FindComponents<TierListChartCard>();
        Assert.Equal(12, cards.Count);
        Assert.Equal(Enumerable.Range(0, 12).Select(i => $"Song {i}"), cards.Select(c => c.Instance.Chart.Song.Name.ToString()));
        var expected = ScoringConfiguration.PumbilityScoring(MixEnum.Phoenix2, false)
            .GetScore(_charts[0], 990_000, PhoenixPlate.MarvelousGame, false).ToString("N2");
        Assert.Equal(expected, cards[0].Find(".pmb-corner-gain").TextContent);
        Assert.NotNull(cards[0].Find(".tier-chart-card-corner-start img"));
        Assert.Equal("Their top 12 of 50, by what each adds.", cut.Find(".lb-foot").TextContent);
    }

    [Fact]
    [Trait("Verifies", "BOARDS-010")]
    public void AShortPoolSaysHowManyItHoldsAndYourOwnSaysYour()
    {
        GivenAPoolOf(3);
        CurrentUser.SetupGet(c => c.IsLoggedIn).Returns(true);
        CurrentUser.SetupGet(c => c.User).Returns(new User(_player, "Me", false, null, new Uri("https://example.com/p.png"), null));

        Assert.Equal("Your top 3 of 3, by what each adds.", Open().Find(".lb-foot").TextContent);
    }

    [Theory]
    [InlineData(LeaderboardKind.Pumbility, MixEnum.Rise, null)]
    [InlineData(LeaderboardKind.SinglesPumbility, MixEnum.Rise, ChartType.Single)]
    [InlineData(LeaderboardKind.DoublesPumbility, MixEnum.Rise, ChartType.HalfDouble)]
    [InlineData(LeaderboardKind.DoublesPumbility, MixEnum.Phoenix, ChartType.Double)]
    [Trait("Verifies", "BOARDS-010")]
    public void TheChartsAreThoseOfTheBoardsOwnPool(LeaderboardKind board, MixEnum mix, ChartType? expected)
    {
        GivenAPoolOf(1, mix);

        Open(board, mix);

        Assert.Equal(new GetTop50ForPlayerQuery(_player, expected, 50, mix), _asked);
    }

    [Fact]
    [Trait("Verifies", "BOARDS-010")]
    public void NetScoreOpensToTheTwelveHighestScoresWithTheUnscoredLast()
    {
        var bests = new[]
            {
                (Song: "Unscored S", Grade: XXLetterGrade.S, Score: (XXScore?)null), ("Unscored SSS", XXLetterGrade.SSS, null),
                ("Second", XXLetterGrade.SS, 900_000), ("First", XXLetterGrade.SSS, 990_000)
            }
            .Concat(Enumerable.Range(0, 9).Select(i => ($"Song {i}", XXLetterGrade.A, (XXScore?)(800_000 - i))))
            .Select(b => new BestXXChartAttempt(Chart(b.Item1, 16, mix: MixEnum.XX) with { Level = 15 }, new XXChartAttempt(b.Item2, false, b.Item3, default)))
            .ToArray();
        Mediator.Setup(m => m.Send(new GetXXBestChartAttemptsQuery(_player, MixEnum.XX), It.IsAny<CancellationToken>()))
            .ReturnsAsync(bests);

        var cut = Open(LeaderboardKind.NetScore, MixEnum.XX);

        var cards = cut.FindComponents<TierListChartCard>();
        Assert.Equal(new[] { "First", "Second" }.Concat(Enumerable.Range(0, 9).Select(i => $"Song {i}")).Append("Unscored SSS"),
            cards.Select(c => c.Instance.Chart.Song.Name.ToString()));
        Assert.All(cards, card => Assert.Contains(card.Instance.Chart, _charts));
        Assert.Equal("990,000", cards[0].Find(".pmb-corner-gain").TextContent);
        Assert.Empty(cards[11].FindAll(".pmb-corner-gain"));
        Assert.All(cards, c => Assert.NotNull(c.Find(".tier-chart-card-corner-start img")));
        Assert.Empty(cut.FindAll(".lb-foot"));
    }

    [Fact]
    [Trait("Verifies", "BOARDS-010")]
    public async Task ChoosingAChartOpensIt()
    {
        GivenAPoolOf(2);

        await Open().FindAll(".tier-chart-card")[1].ClickAsync(new MouseEventArgs());

        Assert.Equal(_charts[1], _opened);
    }

    [Theory]
    [InlineData(LeaderboardKind.Pumbility, MixEnum.Phoenix2)]
    [InlineData(LeaderboardKind.NetScore, MixEnum.XX)]
    [Trait("Verifies", "BOARDS-010")]
    [Trait("Verifies", "BOARDS-002")]
    public void AskingForAPlayerTheViewerMayNotSeeGivesNothing(LeaderboardKind board, MixEnum mix)
    {
        GivenAPoolOf(5);
        GivenThePlayerIsSeen(PlayerVisibility.Hidden);

        var cut = Open(board, mix);

        Assert.Empty(cut.FindComponents<TierListChartCard>());
        Assert.Empty(cut.FindAll(".lb-foot"));
        Mediator.Verify(m => m.Send(It.IsAny<GetTop50ForPlayerQuery>(), It.IsAny<CancellationToken>()), Times.Never);
        Mediator.Verify(m => m.Send(It.IsAny<GetXXBestChartAttemptsQuery>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
