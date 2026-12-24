using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AngleSharp.Dom;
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

public sealed class LeaderboardWeeksAndDaysTests : ComponentTestBase
{
    private static readonly DateOnly Monday = new(2026, 12, 21);

    private readonly Guid _player = Guid.NewGuid();
    private readonly Chart[] _charts = Enumerable.Range(0, 4).Select(i => new Chart(Guid.NewGuid(), MixEnum.Phoenix2,
        new Song($"Song {i}", SongType.Arcade, new Uri("https://example.com/art.png"), TimeSpan.FromMinutes(2), "Artist",
            Bpm.From(160, 160)), ChartType.Double, 20 + i, MixEnum.Phoenix2, null, 900)).ToArray();

    private Chart? _opened;

    public LeaderboardWeeksAndDaysTests()
    {
        Services.AddScoped<ChartCatalogCache>();
        this.RenderInteractive();
        Mediator.Setup(m => m.Send(It.IsAny<GetChartsQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(_charts);
    }

    private CountedEntry Entry(int chart, double value, bool isBroken = false) =>
        new(_charts[chart].Id, 985_000, PhoenixPlate.FairGame, isBroken, value);

    private IRenderedComponent<LeaderboardWeeks> OpenWeeks(int weeks)
    {
        Mediator.Setup(m => m.Send(new GetCountedWeeksQuery(MixEnum.Phoenix2, _player), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Enumerable.Range(0, weeks).Select(i => new CountedWeek(Monday.AddDays(-7 * i), i == 0, 7 - i % 3,
                new[] { Entry(3, 387.18), Entry(1, 372.32) })).ToArray());
        return RenderComponent<LeaderboardWeeks>(p => p.Add(c => c.Mix, MixEnum.Phoenix2).Add(c => c.UserId, _player)
            .Add(c => c.OnOpenChart, chart => _opened = chart));
    }

    private IRenderedComponent<LeaderboardDays> OpenDays(int days)
    {
        Mediator.Setup(m => m.Send(new GetCountedDaysQuery(MixEnum.Phoenix2, _player), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Enumerable.Range(0, days).Select(i => new CountedDay(Monday.AddDays(-i), i == 0,
                i == 1 ? Entry(1, 0, isBroken: true) : Entry(0, 349.21 - i))).ToArray());
        return RenderComponent<LeaderboardDays>(p => p.Add(c => c.Mix, MixEnum.Phoenix2).Add(c => c.UserId, _player)
            .Add(c => c.OnOpenChart, chart => _opened = chart));
    }

    private static string Text(IElement element) =>
        string.Join(' ', element.TextContent.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

    [Fact]
    [Trait("Verifies", "BOARDS-010")]
    public async Task ARowOpensToTheNewestFourWeeksAndTheRestOnAsking()
    {
        var cut = OpenWeeks(24);

        Assert.Equal(new[] { "Leaderboards: Week of 21 Dec live now", "Leaderboards: Week of 14 Dec 6 played",
                "Leaderboards: Week of 7 Dec 5 played", "Leaderboards: Week of 30 Nov 7 played" },
            cut.FindAll(".lb-week-when").Select(Text));
        Assert.Equal(new[] { "759.50", "759.50", "759.50", "759.50" }, cut.FindAll(".lb-week-sum").Select(Text));
        var cards = cut.FindComponents<TierListChartCard>();
        Assert.Equal(new[] { "Song 3", "Song 1" }, cards.Take(2).Select(c => c.Instance.Chart.Song.Name.ToString()));
        Assert.Equal("387.18", cards[0].Find(".pmb-corner-gain").TextContent);
        Assert.NotNull(cards[0].Find(".tier-chart-card-corner-start img"));

        var more = cut.Find(".lb-more button");
        Assert.Equal("Show all 24 weeks", Text(more));
        await more.ClickAsync(new MouseEventArgs());

        Assert.Equal(24, cut.FindAll(".lb-week").Count);
        Assert.Empty(cut.FindAll(".lb-more"));
    }

    [Fact]
    [Trait("Verifies", "BOARDS-010")]
    public async Task ARowOpensToTheNewestTwelveDaysWithTheirDatesAndTheRestOnAsking()
    {
        var cut = OpenDays(13);

        Assert.Equal(12, cut.FindAll(".lb-sticker").Count);
        Assert.Equal(new[] { "21 Dec", "20 Dec", "19 Dec" }, cut.FindAll(".lb-sticker-cap").Take(3).Select(Text));
        var cards = cut.FindComponents<TierListChartCard>();
        Assert.Equal(new[] { "349.21", "0.00", "347.21" }, cards.Take(3).Select(c => c.Find(".pmb-corner-gain").TextContent));
        Assert.Equal(new[] { false, true, false }, cut.FindComponents<LetterGradeIcon>().Take(3).Select(g => g.Instance.IsBroken));

        var more = cut.Find(".lb-more button");
        Assert.Equal("Show all 13 days", Text(more));
        await more.ClickAsync(new MouseEventArgs());

        Assert.Equal(13, cut.FindAll(".lb-sticker").Count);
        Assert.Empty(cut.FindAll(".lb-more"));
    }

    [Theory]
    [InlineData("en-US", "21 Dec")]
    [InlineData("it-IT", "21 dic")]
    [InlineData("ja-JP", "12月21日")]
    [InlineData("ko-KR", "12월 21일")]
    [Trait("Verifies", "LANG-010")]
    public void AWeekAndADayAreDatedAsThePagesLanguageWritesADayOfTheYear(string culture, string date)
    {
        var before = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo(culture);

            Assert.Equal($"Leaderboards: Week of {date} live now", Text(OpenWeeks(1).Find(".lb-week-when")));
            Assert.Equal(date, Text(OpenDays(1).Find(".lb-sticker-cap")));
        }
        finally
        {
            CultureInfo.CurrentCulture = before;
        }
    }

    [Fact]
    [Trait("Verifies", "BOARDS-010")]
    public void AShortHistoryAsksForNothingMore()
    {
        Assert.Empty(OpenWeeks(4).FindAll(".lb-more"));
        Assert.Empty(OpenDays(12).FindAll(".lb-more"));
    }

    [Fact]
    [Trait("Verifies", "BOARDS-010")]
    public async Task ChoosingAChartOpensIt()
    {
        await OpenWeeks(1).FindAll(".tier-chart-card")[1].ClickAsync(new MouseEventArgs());
        Assert.Equal(_charts[1], _opened);

        await OpenDays(1).Find(".tier-chart-card").ClickAsync(new MouseEventArgs());
        Assert.Equal(_charts[0], _opened);
    }
}
