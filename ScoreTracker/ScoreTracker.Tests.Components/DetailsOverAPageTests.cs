using Bunit;
using Bunit.TestDoubles;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Web.Components;
using ScoreTracker.Web.Components.Songs;
using Xunit;
using static ScoreTracker.SharedKernel.Enums.MixEnum;
using static ScoreTracker.Tests.Components.SongPages;

namespace ScoreTracker.Tests.Components;

public sealed class DetailsOverAPageTests : ComponentTestBase
{
    private readonly SongPage _page = OfGoodNight();

    private IRenderedComponent<DetailsOverAPage> Draw()
    {
        ComponentFactories.AddStub<ChartDetailsDialog>();
        Mediator.Setup(m => m.Send(new GetSongsAtAddressQuery("good-night", Phoenix2, null), It.IsAny<CancellationToken>())).ReturnsAsync(new SongsAtAnAddress(Known, _page, []));
        return RenderComponent<DetailsOverAPage>(p => p.Add(d => d.Of, Listed.Songs).Add(d => d.Address, "good-night").Add(d => d.Mix, Phoenix2));
    }

    [Fact]
    [Trait("Verifies", "DETAILS-001")]
    [Trait("Verifies", "DETAILS-002")]
    [Trait("Verifies", "DETAILS-023")]
    [Trait("Verifies", "SONGPAGE-004")]
    public async Task APressOnAChartOpensItsDetailsOnTheMixItStandsOnWithTheSongsOthersInTheDrawingsOrder()
    {
        var details = Draw();
        var gone = _page.Charts[2].Chart;

        var isOpen = await details.InvokeAsync(() => details.Instance.Open(gone.Id, null, false, ""));

        var dialog = details.FindComponent<Stub<ChartDetailsDialog>>().Instance.Parameters;
        Assert.True(isOpen);
        Assert.Equal((gone, XX, true, false, "/Songs/good-night"), (dialog.Get(d => d.Chart), dialog.Get(d => d.Mix), dialog.Get(d => d.Visible), dialog.Get(d => d.AutoPlay), dialog.Get(d => d.OpenedOn)));
        Assert.Equal(_page.Charts.Select(chart => (chart.Chart, (MixEnum?)chart.Chart.Mix)), dialog.Get(d => d.List)!().Select(chart => (chart.Chart, chart.Mix)));
    }

    [Fact]
    [Trait("Verifies", "DETAILS-002")]
    public async Task InWhatHappenedToItAChartOpensOnTheMixOfItsLine()
    {
        var details = Draw();
        var then = _page.Charts[0].Chart with { Mix = Prime2, Level = 19 };
        Mediator.Setup(m => m.Send(It.Is<GetChartsQuery>(q => q.Mix == Prime2 && q.ChartIds!.Single() == then.Id), It.IsAny<CancellationToken>())).ReturnsAsync([then]);

        await details.InvokeAsync(() => details.Instance.Open(then.Id, "Prime2", false, ""));

        var dialog = details.FindComponent<Stub<ChartDetailsDialog>>().Instance.Parameters;
        Assert.Equal((then, Prime2), (dialog.Get(d => d.Chart), dialog.Get(d => d.Mix)));
    }

    [Fact]
    [Trait("Verifies", "SONGPAGE-004")]
    public async Task AChartThatIsNotTheSongsOpensNothing()
    {
        var details = Draw();

        Assert.False(await details.InvokeAsync(() => details.Instance.Open(Guid.NewGuid(), null, false, "")));
        Assert.Empty(details.FindComponents<Stub<ChartDetailsDialog>>());
    }

    [Fact]
    public async Task ThePressNobodyWaitsForAnyMoreIsNotWorkedOut()
    {
        Mediator.Setup(m => m.Send(It.IsAny<GetStepArtistQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(new ArtistAtAnAddress<StepArtistPage>(null));
        var details = RenderComponent<DetailsOverAPage>(p => p.Add(d => d.Of, Listed.StepArtists).Add(d => d.Address, "nimgo").Add(d => d.Mix, Phoenix2));
        Task<bool>[] pressed = [];

        await details.InvokeAsync(() => { pressed = new[] { "level = S20", "level = S21", "level = S22" }.Select(filter => details.Instance.Open(Guid.NewGuid(), null, false, $"?Filter={filter}")).ToArray(); });

        var areAnswered = await Task.WhenAll(pressed);
        Assert.Equal([true, true, false], areAnswered);
        Mediator.Verify(m => m.Send(It.Is<GetStepArtistQuery>(q => q.Filter == "level = S22"), It.IsAny<CancellationToken>()), Times.Once);
        Mediator.Verify(m => m.Send(It.IsAny<GetStepArtistQuery>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "DETAILS-024")]
    public async Task AScoreSavedInTheDetailsIsDrawnOnThePageBehindThemAtOnce()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        var script = JSInterop.SetupModule(_ => true);
        var details = Draw();
        await details.InvokeAsync(() => details.Instance.Open(_page.Charts[0].Chart.Id, null, false, ""));
        var dialog = details.FindComponent<Stub<ChartDetailsDialog>>().Instance.Parameters;

        await details.InvokeAsync(() => dialog.Get(d => d.OnScored).InvokeAsync(null!));

        script.VerifyInvoke("drawYoursAgain");
    }
}
