using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Bunit;
using Bunit.TestDoubles;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using MudBlazor;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Domain.Records;
using ScoreTracker.Identity.Contracts;
using ScoreTracker.Identity.Contracts.Queries;
using ScoreTracker.OfficialMirror.Contracts;
using ScoreTracker.OfficialMirror.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web.Components;
using Xunit;
using ChartType = ScoreTracker.SharedKernel.Enums.ChartType;

namespace ScoreTracker.Tests.Components;

public sealed class SiteSearchTests : ComponentTestBase
{
    private static readonly Guid RoxyId = Guid.NewGuid();
    private static readonly Guid RobbyId = Guid.NewGuid();

    private static readonly Chart[] TwelveCharts = Enumerable.Range(1, 12)
        .Select(i => ChartSlugsTests.BuildChart(song: $"Rock the house {i:00}", level: 10 + i,
            type: i % 2 == 0 ? ChartType.Double : ChartType.Single))
        .ToArray();

    public SiteSearchTests()
    {
        Mediator.Setup(m => m.Send(It.IsAny<GetChartsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(TwelveCharts);
        Mediator.Setup(m => m.Send(It.IsAny<SearchPlayersQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                new PlayerSearchHit(RoxyId, Name.From("Roxy"), Name.From("roxy#3"), new Uri("https://piu.test/roxy.png"),
                    null, new PlayerVisibility(true, false, false, false, new[] { Name.From("Seoul Pump") })),
                new PlayerSearchHit(RobbyId, Name.From("Robby"), null, new Uri("https://piu.test/robby.png"),
                    null, new PlayerVisibility(true, false, true, true, Array.Empty<Name>()))
            });
        Mediator.Setup(m => m.Send(It.IsAny<SearchOfficialBoardTagsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                new OfficialPlayerRecord(7, "ROXY#4471", null, RoxyId),
                new OfficialPlayerRecord(8, "PROTO#1180", null, null)
            });
        Mediator.Setup(m => m.Send(It.Is<GetPlayersVisibilityQuery>(q => q.UserIds.Contains(RoxyId)),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, PlayerVisibility>
            {
                [RoxyId] = new(true, false, false, false, new[] { Name.From("Seoul Pump") })
            });
    }

    private IRenderedComponent<SiteSearch> Render()
    {
        this.RenderInteractive();
        return RenderComponent<SiteSearch>(p => p.Add(s => s.Mix, MixEnum.Phoenix2));
    }

    private static Task<IEnumerable<SiteSearch.SearchHit>> SearchFor(IRenderedComponent<SiteSearch> cut, string term) =>
        cut.FindComponent<MudAutocomplete<SiteSearch.SearchHit>>().Instance.SearchFunc!(term, CancellationToken.None);

    [Fact]
    [Trait("Verifies", "SEARCH-002")]
    public async Task ThreeSectionsInOrderEachCappedEachUnderALabelYouCannotPick()
    {
        var cut = Render();

        var hits = (await SearchFor(cut, "ro")).ToArray();

        var labels = hits.Where(h => h.IsHeader).Select(h => h.Label).ToArray();
        Assert.Equal(new[] { "Charts", "Players", "Board players" }, labels);
        Assert.Equal(8, hits.Count(h => h.Chart != null));
        Assert.Equal(2, hits.Count(h => h.Player != null));
        Assert.Equal(2, hits.Count(h => h.Board != null));
        var disabled = cut.FindComponent<MudAutocomplete<SiteSearch.SearchHit>>().Instance.ItemDisabledFunc!;
        Assert.All(hits.Where(h => h.IsHeader), h => Assert.True(disabled(h)));
        Assert.All(hits.Where(h => !h.IsHeader), h => Assert.False(disabled(h)));
    }

    [Fact]
    [Trait("Verifies", "GHOST-003")]
    public async Task AGhostChartIsFoundByItsName()
    {
        var ghost = ChartSlugsTests.BuildChart(song: "Midnight Sonata", mix: MixEnum.Rise, level: 23,
            type: ChartType.Single) with { IsGhost = true };
        Mediator.Setup(m => m.Send(It.Is<GetChartsQuery>(q => q.Mix == MixEnum.Rise && q.IncludeGhosts),
            It.IsAny<CancellationToken>())).ReturnsAsync(new[] { ghost });
        this.RenderInteractive();
        var cut = RenderComponent<SiteSearch>(p => p.Add(s => s.Mix, MixEnum.Rise));

        var hits = await SearchFor(cut, "midnight sonata");

        Assert.Equal(ghost.Id, Assert.Single(hits, h => h.Chart != null).Chart!.Id);
    }

    [Fact]
    [Trait("Verifies", "SEARCH-003")]
    public async Task ABlankBoxShowsChartsAndAsksTheServerNothing()
    {
        var cut = Render();

        var hits = (await SearchFor(cut, "")).ToArray();

        Assert.Equal(8, hits.Count(h => h.Chart != null));
        Assert.DoesNotContain(hits, h => h.Player != null || h.Board != null);
        Mediator.Verify(m => m.Send(It.IsAny<SearchPlayersQuery>(), It.IsAny<CancellationToken>()), Times.Never);
        Mediator.Verify(m => m.Send(It.IsAny<SearchOfficialBoardTagsQuery>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    [Trait("Verifies", "SEARCH-009")]
    public async Task ALinkedBoardPlayerCarriesTheLinkedAccountsVisibilityAndAnUnlinkedOneNone()
    {
        var cut = Render();

        var hits = (await SearchFor(cut, "ro")).ToArray();

        var roxy = hits.Single(h => h.Board?.UserId == RoxyId);
        Assert.Equal(new[] { Name.From("Seoul Pump") }, roxy.Visibility!.SharedCommunities);
        Assert.Null(hits.Single(h => h.Board is { UserId: null }).Visibility);
    }

    [Fact]
    [Trait("Verifies", "SEARCH-002")]
    public async Task ASectionWithNoRowsHasNoLabel()
    {
        Mediator.Setup(m => m.Send(It.IsAny<SearchOfficialBoardTagsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<OfficialPlayerRecord>());
        var cut = Render();

        var hits = (await SearchFor(cut, "ro")).ToArray();

        Assert.DoesNotContain(hits, h => h.IsHeader && h.Label == "Board players");
    }

    [Fact]
    [Trait("Verifies", "SEARCH-011")]
    public async Task ASearchTypedBeforeTheChartsHaveLoadedWaitsForThem()
    {
        var loading = new TaskCompletionSource<IEnumerable<Chart>>();
        Mediator.Setup(m => m.Send(It.IsAny<GetChartsQuery>(), It.IsAny<CancellationToken>()))
            .Returns(loading.Task);
        var cut = Render();

        var search = SearchFor(cut, "ro");
        loading.SetResult(TwelveCharts);

        Assert.Equal(8, (await search).Count(h => h.Chart != null));
    }

    [Fact]
    [Trait("Verifies", "SEARCH-010")]
    public async Task PickingARowNavigatesToItsKindOfPage()
    {
        var cut = Render();
        var nav = Services.GetRequiredService<FakeNavigationManager>();
        var autocomplete = cut.FindComponent<MudAutocomplete<SiteSearch.SearchHit>>().Instance;
        var hits = (await SearchFor(cut, "ro")).ToArray();

        await cut.InvokeAsync(() => autocomplete.ValueChanged.InvokeAsync(hits.First(h => h.Player?.UserId == RoxyId)));
        Assert.EndsWith($"/Player/{RoxyId}", nav.Uri);
        Assert.True(nav.History.Last().Options.ForceLoad);

        await cut.InvokeAsync(() => autocomplete.ValueChanged.InvokeAsync(hits.First(h => h.Board != null)));
        Assert.EndsWith("/OfficialLeaderboards/Players?player=ROXY%234471", nav.Uri);
        Assert.True(nav.History.Last().Options.ForceLoad);

        await cut.InvokeAsync(() => autocomplete.ValueChanged.InvokeAsync(hits.First(h => h.Chart != null)));
        Assert.Contains("/Charts/", nav.Uri);
        Assert.True(nav.History.Last().Options.ForceLoad);

        var before = nav.Uri;
        await cut.InvokeAsync(() => autocomplete.ValueChanged.InvokeAsync(hits.First(h => h.IsHeader)));
        Assert.Equal(before, nav.Uri);
    }
}
