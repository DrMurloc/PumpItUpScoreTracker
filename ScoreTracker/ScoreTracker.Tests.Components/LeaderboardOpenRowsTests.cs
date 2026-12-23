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
using ScoreTracker.Domain.Records;
using ScoreTracker.Identity.Contracts.Queries;
using ScoreTracker.Leaderboards.Contracts;
using ScoreTracker.Leaderboards.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web.Components;
using ScoreTracker.Web.Components.Leaderboards;
using ScoreTracker.Web.Services.HomeDashboard;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class LeaderboardOpenRowsTests : ComponentTestBase
{
    public LeaderboardOpenRowsTests()
    {
        Services.AddScoped<ChartCatalogCache>();
        ComponentFactories.AddStub<ChartDetailsDialog>();
        Mediator.Setup(m => m.Send(It.IsAny<GetPlayersVisibilityQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, PlayerVisibility>());
    }

    [Fact]
    [Trait("Verifies", "BOARDS-010")]
    public async Task RowsOpenSideBySideAndASecondPressClosesOne()
    {
        var first = Guid.NewGuid();
        var second = Guid.NewGuid();
        var cut = RenderComponent<LeaderboardOpenRows>(p => p.Add(c => c.Mix, MixEnum.Phoenix2)
            .Add(c => c.Board, LeaderboardKind.SinglesPumbility));

        var registered = JSInterop.VerifyInvoke("openRows.register");
        Assert.Single(registered.Arguments);
        Assert.True(await cut.InvokeAsync(() => cut.Instance.Toggle(first)));
        Assert.True(await cut.InvokeAsync(() => cut.Instance.Toggle(second)));
        Assert.Equal(new[] { $"open-{first}", $"open-{second}" }, cut.FindAll(".lb-open").Select(r => r.Id));
        Assert.All(cut.FindComponents<LeaderboardTopCharts>(), c =>
            Assert.Equal((MixEnum.Phoenix2, LeaderboardKind.SinglesPumbility), (c.Instance.Mix, c.Instance.Board)));

        Assert.False(await cut.InvokeAsync(() => cut.Instance.Toggle(first)));

        Assert.Equal(new[] { $"open-{second}" }, cut.FindAll(".lb-open").Select(r => r.Id));
    }

    [Fact]
    [Trait("Verifies", "BOARDS-010")]
    public async Task ARowOfTheTwoSumsOpensToItsWeeksOrItsDays()
    {
        var player = Guid.NewGuid();
        Mediator.Setup(m => m.Send(It.IsAny<GetChartsQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(Array.Empty<Chart>());
        Mediator.Setup(m => m.Send(It.IsAny<GetCountedWeeksQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<CountedWeek>());
        Mediator.Setup(m => m.Send(It.IsAny<GetCountedDaysQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<CountedDay>());
        var weekly = RenderComponent<LeaderboardOpenRows>(p => p.Add(c => c.Mix, MixEnum.Rise).Add(c => c.Board, LeaderboardKind.WeeklyCharts));
        var daily = RenderComponent<LeaderboardOpenRows>(p => p.Add(c => c.Mix, MixEnum.Rise).Add(c => c.Board, LeaderboardKind.DailyStep));

        await weekly.InvokeAsync(() => weekly.Instance.Toggle(player));
        await daily.InvokeAsync(() => daily.Instance.Toggle(player));

        var weeks = weekly.FindComponent<LeaderboardWeeks>().Instance;
        var days = daily.FindComponent<LeaderboardDays>().Instance;
        Assert.Equal((MixEnum.Rise, player, MixEnum.Rise, player), (weeks.Mix, weeks.UserId, days.Mix, days.UserId));
        Assert.Empty(weekly.FindComponents<LeaderboardTopCharts>());
        Assert.Empty(daily.FindComponents<LeaderboardTopCharts>());
    }

    [Fact]
    [Trait("Verifies", "NUMBERS-011")]
    public async Task ARowOfTheStreaksBoardOpensToItsPlaysAndThoseOfAPlayerYouMayNotSeeToNothing()
    {
        var player = Guid.NewGuid();
        Mediator.Setup(m => m.Send(It.IsAny<GetChartsQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(Array.Empty<Chart>());
        Mediator.Setup(m => m.Send(new GetStreakPlaysQuery(MixEnum.Phoenix2, player), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<StreakPlay>());
        var cut = RenderComponent<LeaderboardOpenRows>(p => p.Add(c => c.Mix, MixEnum.Phoenix2)
            .Add(c => c.Board, LeaderboardKind.LongestStreak));

        await cut.InvokeAsync(() => cut.Instance.Toggle(player));

        var streak = cut.FindComponent<LeaderboardStreak>();
        Assert.Equal((MixEnum.Phoenix2, player), (streak.Instance.Mix, streak.Instance.UserId));
        Assert.Empty(streak.Find(".lb-stickers").Children);
        Assert.Empty(cut.FindComponents<LeaderboardTopCharts>());
    }

    [Fact]
    [Trait("Verifies", "NUMBERS-011")]
    public async Task AChartNamedOnTheBoardOpensInTheDetailsDialogAndAnUnknownOneOpensNothing()
    {
        var chart = new Chart(Guid.NewGuid(), MixEnum.Phoenix2, new Song("Paradoxx", SongType.Arcade, new Uri("https://example.com/art.png"),
            TimeSpan.FromMinutes(2), "Artist", Bpm.From(160, 160)), SharedKernel.Enums.ChartType.Single, 26, MixEnum.Phoenix2, null, 900);
        Mediator.Setup(m => m.Send(It.IsAny<GetChartsQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(new[] { chart });
        var cut = RenderComponent<LeaderboardOpenRows>(p => p.Add(c => c.Mix, MixEnum.Phoenix2)
            .Add(c => c.Board, LeaderboardKind.MostTries));
        var dialog = cut.FindComponent<Bunit.TestDoubles.Stub<ChartDetailsDialog>>().Instance;

        await cut.InvokeAsync(() => cut.Instance.ShowChart(Guid.NewGuid()));
        Assert.False(dialog.Parameters.Get(d => d.Visible));

        await cut.InvokeAsync(() => cut.Instance.ShowChart(chart.Id));
        Assert.True(dialog.Parameters.Get(d => d.Visible));
        Assert.Equal(chart, dialog.Parameters.Get(d => d.Chart));
    }

    [Fact]
    [Trait("Verifies", "BOARDS-010")]
    public async Task AChosenChartOpensInTheDetailsDialog()
    {
        var chart = new Chart(Guid.NewGuid(), MixEnum.Rise, new Song("Conflict", SongType.Arcade, new Uri("https://example.com/art.png"),
            TimeSpan.FromMinutes(2), "Artist", Bpm.From(160, 160)), SharedKernel.Enums.ChartType.Single, 20, MixEnum.Rise, null, 900);
        var cut = RenderComponent<LeaderboardOpenRows>(p => p.Add(c => c.Mix, MixEnum.Rise).Add(c => c.Board, LeaderboardKind.Pumbility));
        await cut.InvokeAsync(() => cut.Instance.Toggle(Guid.NewGuid()));

        await cut.InvokeAsync(() => cut.FindComponent<LeaderboardTopCharts>().Instance.OnOpenChart.InvokeAsync(chart));

        var dialog = cut.FindComponent<Bunit.TestDoubles.Stub<ChartDetailsDialog>>().Instance.Parameters;
        Assert.Equal(chart, dialog.Get(d => d.Chart));
        Assert.True(dialog.Get(d => d.Visible));
        Assert.Equal(MixEnum.Rise, dialog.Get(d => d.Mix));
    }
}
