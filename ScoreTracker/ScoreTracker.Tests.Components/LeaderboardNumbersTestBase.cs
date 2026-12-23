using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using AngleSharp.Dom;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Leaderboards.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web.Components.Leaderboards;
using ScoreTracker.Web.Services;
using ScoreTracker.Web.Services.HomeDashboard;
using ChartType = ScoreTracker.SharedKernel.Enums.ChartType;

namespace ScoreTracker.Tests.Components;

public abstract class LeaderboardNumbersTestBase : ComponentTestBase
{
    protected static readonly DateTimeOffset ReadAt = new(2026, 12, 22, 16, 40, 0, TimeSpan.Zero);

    protected static readonly Chart Paradoxx = new(Guid.NewGuid(), MixEnum.Phoenix2, new Song("Paradoxx", SongType.Arcade,
            new Uri("https://example.com/paradoxx.png"), TimeSpan.FromMinutes(2), "Artist", Bpm.From(160, 160)), ChartType.Single, 26,
        MixEnum.Phoenix2, null, 900);

    private static readonly LeaderboardKind[] Shared =
    {
        LeaderboardKind.ArrowsPressed, LeaderboardKind.TimePlayed, LeaderboardKind.Plays, LeaderboardKind.DaysPlayed,
        LeaderboardKind.Perfects, LeaderboardKind.LongestStreak, LeaderboardKind.PerfectGames
    };

    protected readonly User Viewer = Player("PlayerFifteen");

    protected LeaderboardNumbersTestBase()
    {
        Services.AddSingleton(Mock.Of<IUserRepository>());
        Services.AddScoped<ShellContext>();
        Services.AddScoped<ChartCatalogCache>();
        ComponentFactories.AddStub<LeaderboardOpenRows>();
        SetRendererInfo(new RendererInfo("Static", false));
        Mediator.Setup(m => m.Send(It.IsAny<GetChartsQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(new[] { Paradoxx });
    }

    protected NavigationManager Nav => Services.GetRequiredService<NavigationManager>();

    protected static IReadOnlyList<LeaderboardKind> NumbersOn(MixEnum mix)
    {
        return Shared.Concat(mix switch
        {
            MixEnum.Rise => new[] { LeaderboardKind.FullCombos, LeaderboardKind.Bads, LeaderboardKind.Misses },
            MixEnum.RiseArcade => new[] { LeaderboardKind.ChartsPassed, LeaderboardKind.Bads, LeaderboardKind.Misses },
            _ => new[] { LeaderboardKind.ChartsPassed, LeaderboardKind.Bads, LeaderboardKind.RoughGames, LeaderboardKind.StageBreaks }
        }).Append(LeaderboardKind.MostTries).ToArray();
    }

    protected static User Player(string name) => new(Guid.NewGuid(), Name.From(name), true, null,
        new Uri("https://example.com/p.png"), null);

    protected LeaderboardRow Row(int place, string name, double figure, PlayerFigures? figures = null, bool isYou = false)
    {
        return new LeaderboardRow(place, isYou ? Viewer : Player(name), new PlayerVisibility(true, isYou, true, false, Array.Empty<Name>()),
            figure, figures ?? new PlayerFigures { Numbers = new NumberFigures() });
    }

    protected void SignIn()
    {
        CurrentUser.SetupGet(c => c.IsLoggedIn).Returns(true);
        CurrentUser.SetupGet(c => c.User).Returns(Viewer);
    }

    protected void GivenMix(MixEnum mix)
    {
        UiSettings.Setup(s => s.GetSelectedMix(It.IsAny<CancellationToken>())).ReturnsAsync(mix);
    }

    protected static string Text(IElement element) =>
        string.Join(' ', element.TextContent.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

    protected static string[] Texts(IEnumerable<IElement> elements) => elements.Select(Text).ToArray();
}
