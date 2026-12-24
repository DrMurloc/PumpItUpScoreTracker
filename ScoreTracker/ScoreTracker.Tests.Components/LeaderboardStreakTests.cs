using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Bunit;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Leaderboards.Contracts;
using ScoreTracker.Leaderboards.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web.Components;
using ScoreTracker.Web.Components.Leaderboards;
using ScoreTracker.Web.Services.HomeDashboard;
using Xunit;
using ChartType = ScoreTracker.SharedKernel.Enums.ChartType;

namespace ScoreTracker.Tests.Components;

public sealed class LeaderboardStreakTests : ComponentTestBase
{
    private static readonly Chart HiBi = new(Guid.NewGuid(), MixEnum.Phoenix2, new Song("Hi Bi", SongType.Arcade,
            new Uri("https://example.com/art.png"), TimeSpan.FromMinutes(2), "Artist", Bpm.From(160, 160)), ChartType.Double, 22,
        MixEnum.Phoenix2, null, 900);

    private readonly Guid _player = Guid.NewGuid();
    private Chart? _opened;

    private IRenderedComponent<LeaderboardStreak> Open(int plays)
    {
        Services.AddScoped<ChartCatalogCache>();
        this.RenderInteractive();
        Mediator.Setup(m => m.Send(It.IsAny<GetChartsQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(new[] { HiBi });
        Mediator.Setup(m => m.Send(new GetStreakPlaysQuery(MixEnum.Phoenix2, _player), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Enumerable.Range(0, plays).Select(i => new StreakPlay(HiBi.Id, 995_836 + i)).ToArray());
        return RenderComponent<LeaderboardStreak>(p => p.Add(c => c.Mix, MixEnum.Phoenix2).Add(c => c.UserId, _player)
            .Add(c => c.OnOpenChart, chart => _opened = chart));
    }

    [Fact]
    [Trait("Verifies", "NUMBERS-011")]
    public async Task ARowOpensToTheFirstTwelvePlaysAndTheRestOnAsking()
    {
        var cut = Open(15);

        var cards = cut.FindComponents<TierListChartCard>();
        Assert.Equal(12, cards.Count);
        Assert.Equal(new[] { "995,836", "995,837" }, cards.Take(2).Select(c => c.Find(".pmb-corner-gain").TextContent));
        Assert.Equal(PhoenixLetterGrade.SSSPlus, cut.FindComponents<LetterGradeIcon>()[0].Instance.Grade);

        var more = cut.Find(".lb-more button");
        Assert.Equal("Leaderboards: Show all 15 plays", more.TextContent.Trim());
        await more.ClickAsync(new MouseEventArgs());

        Assert.Equal(15, cut.FindComponents<TierListChartCard>().Count);
        Assert.Empty(cut.FindAll(".lb-more"));
    }

    [Fact]
    [Trait("Verifies", "NUMBERS-011")]
    public async Task AShortStreakAsksForNothingMoreAndAChosenChartOpens()
    {
        var cut = Open(12);

        Assert.Empty(cut.FindAll(".lb-more"));
        await cut.FindAll(".tier-chart-card")[0].ClickAsync(new MouseEventArgs());
        Assert.Equal(HiBi, _opened);
    }
}
