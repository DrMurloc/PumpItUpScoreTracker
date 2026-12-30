using System.Security.Claims;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using Moq;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.ChartIntelligence.Contracts;
using ScoreTracker.ChartIntelligence.Contracts.Queries;
using ScoreTracker.Communities.Contracts.Queries;
using ScoreTracker.Components;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Identity.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web.Configuration;
using ScoreTracker.Web.Pages;
using ScoreTracker.Web.Services;
using ScoreTracker.Web.Services.Contracts;
using ScoreTracker.WeeklyChallenge.Contracts.Queries;
using Xunit;
using ChartType = ScoreTracker.SharedKernel.Enums.ChartType;

namespace ScoreTracker.Tests.Components;

public sealed class FrontDoorModelTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 24, 12, 0, 0, TimeSpan.Zero);

    private readonly List<Chart> _phoenix2 = new();
    private readonly Dictionary<Guid, double> _scoringLevels = new();
    private readonly List<SongTierListEntry> _ranked = new();
    private readonly Mock<IMediator> _mediator = new();
    private readonly Mock<IHardmodeChartReader> _hardmode = new();

    private Chart On(MixEnum mix, string song, int level, ChartType type = ChartType.Single)
    {
        return ChartSlugsTests.BuildChart(Guid.NewGuid(), song, mix, level, type);
    }

    private Chart Ranked(string song, TierListCategory band, int order, double scoringLevel)
    {
        var chart = On(MixEnum.Phoenix2, song, 21);
        _phoenix2.Add(chart);
        _ranked.Add(new SongTierListEntry("Final", chart.Id, band, order));
        _scoringLevels[chart.Id] = scoringLevel;
        return chart;
    }

    [Fact]
    [Trait("Verifies", "HMLIST-010")]
    public async Task TheBubbleOfAWeeklyChartGlows()
    {
        var chart = On(MixEnum.Phoenix2, "Conflict", 22);
        _phoenix2.Add(chart);
        _hardmode.Setup(h => h.GetQualifyingCharts(MixEnum.Phoenix2, It.IsAny<CancellationToken>())).ReturnsAsync([new HardmodeChartEntry(chart.Id, chart.Type, 22, 0, 0, 0, 0)]);

        var page = await Open([new WeeklyTournamentChart(chart.Id, Now.AddDays(3))]);

        Assert.Equal(BubbleGlow.Rare, page.BubbleOf(Assert.Single(page.WeeklyRows).Chart)!.Glow);
    }

    private async Task<FrontDoorModel> Open(IEnumerable<WeeklyTournamentChart>? board = null,
        IEnumerable<WeeklyTournamentEntry>? entries = null)
    {
        _mediator.Setup(m => m.Send(It.IsAny<GetPlayerbaseStatsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PlayerbaseCounts(1, 1));
        _mediator.Setup(m => m.Send(It.IsAny<GetCommunityCountQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);
        _mediator.Setup(m => m.Send(It.Is<GetChartsQuery>(q => q.Mix == MixEnum.Phoenix2),
            It.IsAny<CancellationToken>())).ReturnsAsync(_phoenix2);
        _mediator.Setup(m => m.Send(
                new GetBlendedTierListQuery(ChartType.Single, 21, "Pass", false, null, MixEnum.Phoenix2),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new TierListResult(_ranked, false));
        _mediator.Setup(m => m.Send(new GetChartScoringLevelsQuery(MixEnum.Phoenix2), It.IsAny<CancellationToken>()))
            .ReturnsAsync(_scoringLevels);
        _mediator.Setup(m => m.Send(new GetWeeklyChartsQuery(MixEnum.Phoenix2), It.IsAny<CancellationToken>()))
            .ReturnsAsync(board ?? Array.Empty<WeeklyTournamentChart>());
        _mediator.Setup(m => m.Send(new GetWeeklyChartEntriesQuery(null, MixEnum.Phoenix2),
            It.IsAny<CancellationToken>())).ReturnsAsync(entries ?? Array.Empty<WeeklyTournamentEntry>());

        _hardmode.Setup(h => h.GetMostHeldCharts(It.IsAny<MixEnum>(), It.IsAny<CancellationToken>())).ReturnsAsync([]);
        if (_hardmode.Setups.Count == 1) _hardmode.Setup(h => h.GetQualifyingCharts(It.IsAny<MixEnum>(), It.IsAny<CancellationToken>())).ReturnsAsync([]);
        var clock = new Mock<IDateTimeOffsetAccessor>();
        clock.SetupGet(c => c.Now).Returns(Now);
        var page = new FrontDoorModel(_mediator.Object, Options.Create(new DevAuthConfiguration()),
            new MemoryCache(new MemoryCacheOptions()), clock.Object, new DifficultyGlow(_hardmode.Object, Mock.Of<IUiSettingsAccessor>(), Mock.Of<ICurrentUserAccessor>()))
        {
            PageContext = new PageContext { HttpContext = new DefaultHttpContext() }
        };
        await page.OnGetAsync(CancellationToken.None);
        return page;
    }

    [Theory]
    [Trait("Verifies", "WELCOME-001")]
    [Trait("Verifies", "SIGNIN-008")]
    [InlineData("", "/")]
    [InlineData("?returnUrl=%2FPlayer%2FMe%2FRecap", "/Player/Me/Recap")]
    [InlineData("?returnUrl=https%3A%2F%2Felsewhere.example%2F", "/")]
    public async Task SomebodySignedInIsLedOnToWhereTheyWereGoingOrHome(string asked, string leadsTo)
    {
        var page = new FrontDoorModel(_mediator.Object, Options.Create(new DevAuthConfiguration()), new MemoryCache(new MemoryCacheOptions()), Mock.Of<IDateTimeOffsetAccessor>(),
            new DifficultyGlow(_hardmode.Object, Mock.Of<IUiSettingsAccessor>(), Mock.Of<ICurrentUserAccessor>()))
        {
            PageContext = new PageContext { HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity("Cookies")), Request = { Path = "/Login", QueryString = new QueryString(asked) } } }
        };

        var answer = await page.OnGetAsync(CancellationToken.None);

        Assert.Equal(leadsTo, Assert.IsType<LocalRedirectResult>(answer).Url);
        _mediator.VerifyNoOtherCalls();
    }

    [Fact]
    [Trait("Verifies", "WELCOME-007")]
    public async Task TheTierListCardShowsPhoenix2sS21sTwoToABand()
    {
        Ranked("Jupin", TierListCategory.Hard, 100, 22.06);
        Ranked("Gargoyle", TierListCategory.Hard, 100, 18.88);
        Ranked("DUEL", TierListCategory.Hard, 100, 19.01);
        Ranked("Glimmer Gleam", TierListCategory.Easy, -100, 20.85);
        Ranked("Conflict", TierListCategory.VeryHard, 200, 21.4);
        Ranked("Headless Chicken", TierListCategory.Overrated, -300, 20.1);
        Ranked("Cygnus", TierListCategory.Underrated, 300, 22.4);
        Ranked("Nyarlathotep", TierListCategory.Unrecorded, 999999, 21);

        var page = await Open();

        Assert.Equal(new[] { TierListCategory.Easy, TierListCategory.Hard, TierListCategory.VeryHard },
            page.TierBands.Select(b => b.Category));
        var hard = page.TierBands[1];
        Assert.Equal(new[] { "Gargoyle", "DUEL" }, hard.Charts.Select(c => c.Song.Name.ToString()));
        Assert.Equal(1, hard.MoreCount);
        Assert.Equal(0, page.TierBands[0].MoreCount);
    }

    [Fact]
    [Trait("Verifies", "WELCOME-008")]
    public async Task TheWeeklyCardShowsPhoenix2sBoardWithThePlayedChartFirst()
    {
        var played = On(MixEnum.Phoenix2, "Napalm", 24, ChartType.Double);
        _phoenix2.Add(played);
        for (var level = 15; level < 22; level++) _phoenix2.Add(On(MixEnum.Phoenix2, $"Song {level}", level));
        var board = _phoenix2.Select(c => new WeeklyTournamentChart(c.Id, Now.AddDays(3).AddHours(2))).ToArray();
        var entries = new[]
        {
            new WeeklyTournamentEntry(Guid.NewGuid(), played.Id, 951_200, PhoenixPlate.SuperbGame, false, null, 23.1),
            new WeeklyTournamentEntry(Guid.NewGuid(), played.Id, 960_000, null, true, null, 23.1),
            new WeeklyTournamentEntry(Guid.NewGuid(), _phoenix2[1].Id, 700_000, null, true, null, 15.2)
        };

        var page = await Open(board, entries);

        Assert.Equal(new[] { "Napalm", "Song 15" }, page.WeeklyRows.Select(r => r.Chart.Song.Name.ToString()));
        Assert.Equal(new int?[] { 951_200, null }, page.WeeklyRows.Select(r => r.LeaderScore));
        Assert.Equal(6, page.WeeklyMoreCount);
        Assert.Equal(new TimeSpan(3, 2, 0, 0), page.WeeklyRotatesIn);
    }
}
