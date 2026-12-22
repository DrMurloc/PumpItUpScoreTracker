using Bunit;
using MediatR;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.ChartIntelligence.Contracts;
using ScoreTracker.ChartIntelligence.Contracts.Queries;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.PlayerProgress.Contracts.Queries;
using ScoreTracker.Rivals.Contracts;
using ScoreTracker.Rivals.Contracts.Queries;
using ScoreTracker.ScoreLedger.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web.Pages.TierLists;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class TierListPageTests : ComponentTestBase
{
    private static readonly Guid Me = Guid.NewGuid();

    [Fact]
    [Trait("Verifies", "CTIER-001")]
    [Trait("Verifies", "FSTATS-004")]
    public async Task ARiseFolderShowsItsScoreDifficultyAndItsPassesInFolder()
    {
        var hard = RiseHalfDouble("Hard to score");
        var easy = RiseHalfDouble("Easy to score");
        var cut = RenderRiseFolder(new[] { hard, easy });

        var sections = cut.FindAll(".tier-section-header").Select(s => s.TextContent.Trim()).ToArray();
        Assert.Equal(2, sections.Length);
        Assert.Contains("Easy", sections[0]);
        Assert.Contains("Hard", sections[1]);

        await cut.Find("button[aria-label='Folder Stats']").ClickAsync(new MouseEventArgs());

        var passes = Assert.Single(cut.FindAll(".tier-cohort-bar"));
        Assert.Contains("Passes in Folder", passes.TextContent);
        Assert.Contains("75%", passes.TextContent);
        Assert.Contains("You: 1 · similar players average 1.5", passes.TextContent);
    }

    private IRenderedComponent<ChartSkills> RenderRiseFolder(Chart[] charts)
    {
        CurrentUser.SetupGet(c => c.IsLoggedIn).Returns(true);
        CurrentUser.SetupGet(c => c.User)
            .Returns(new User(Me, "Tester", true, null, new Uri("https://piu.test/me.png"), null));
        UiSettings.Setup(s => s.GetSelectedMix(It.IsAny<CancellationToken>())).ReturnsAsync(MixEnum.Rise);
        Services.AddSingleton(Mock.Of<IRandomNumberGenerator>());

        Mediator.Setup(m => m.Send(It.Is<GetChartsQuery>(q => q.Mix == MixEnum.Rise), It.IsAny<CancellationToken>()))
            .ReturnsAsync(charts);
        Mediator.Setup(m => m.Send(It.IsAny<GetPhoenixRecordsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                new RecordedPhoenixScore(charts[0].Id, 965_000, null, false,
                    new DateTimeOffset(2026, 6, 1, 0, 0, 0, TimeSpan.Zero))
            });
        Mediator.Setup(m => m.Send(It.Is<GetPlayerStatsQuery>(q => q.UserId == Me && q.Mix == MixEnum.Rise),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PlayerStatsRecord(Me, 0, 1, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 24.6, 23.4, 24.6));
        Mediator.Setup(m => m.Send(It.IsAny<GetTierListWithFallbackQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new TierListResult(Array.Empty<SongTierListEntry>(), false));
        Mediator.Setup(m => m.Send(
                new GetBlendedTierListQuery(ChartType.HalfDouble, 24, "Score", false, null, MixEnum.Rise),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new TierListResult(new[]
            {
                new SongTierListEntry("Final", charts[0].Id, TierListCategory.Hard, 100),
                new SongTierListEntry("Final", charts[1].Id, TierListCategory.Easy, -100)
            }, false));
        Mediator.Setup(m => m.Send(new GetFolderCohortStatsQuery(MixEnum.Rise, ChartType.HalfDouble, 24, 24.6, 1),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new FolderCohortSummaryRecord(4, 1.5, .75));
        Mediator.Setup(m => m.Send(It.IsAny<GetChartIdentityQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, ChartIdentityRecord>());
        Mediator.Setup(m => m.Send(It.IsAny<GetChartBadgePresenceQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, IReadOnlyList<ChartBadgePresenceRecord>>());
        Mediator.Setup(m => m.Send(It.IsAny<GetPeerStandingsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, PeerStanding>());
        Mediator.Setup(m => m.Send(It.IsAny<GetCrossMixPassesQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new HashSet<Guid>());

        this.RenderInteractive();
        Services.GetRequiredService<NavigationManager>().NavigateTo("/TierLists/Double/24?TierListType=Score");
        return RenderComponent<ChartSkills>(page => page
            .Add(p => p.ChartTypeRoute, "Double")
            .Add(p => p.LevelRoute, 24));
    }

    private static Chart RiseHalfDouble(string song)
    {
        return new Chart(Guid.NewGuid(), MixEnum.Rise,
            new Song(song, SongType.Arcade, new Uri("https://piu.test/art.png"), TimeSpan.FromSeconds(125), "BanYa",
                Bpm.From(160, 160)),
            ChartType.HalfDouble, 24, MixEnum.Rise, "SUNNY", 700);
    }
}
