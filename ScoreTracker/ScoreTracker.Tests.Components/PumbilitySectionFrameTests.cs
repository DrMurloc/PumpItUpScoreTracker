using Bunit;
using Moq;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.PlayerProgress.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Web.Pages.Progress;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class PumbilitySectionFrameTests : ComponentTestBase
{
    [Theory]
    [InlineData(MixEnum.Phoenix2, "Phoenix 2 · PUMBILITY", "/PumbilityCalculator/phoenix-2")]
    [InlineData(MixEnum.Phoenix, "Phoenix · PUMBILITY", "/PumbilityCalculator/phoenix")]
    [Trait("Verifies", "PMBPLAY-003")]
    public void TheEyebrowLeadsToTheMixesOwnCalculator(MixEnum mix, string eyebrow, string calculator)
    {
        var cut = Render(mix);

        Assert.Equal(eyebrow, cut.Find(".pmb-eyebrow span").TextContent);
        Assert.Equal(calculator, cut.Find(".pmb-eyebrow a").GetAttribute("href"));
    }

    [Theory]
    [InlineData(MixEnum.Rise, "Rise · PUMBILITY")]
    [InlineData(MixEnum.RiseArcade, "Rise Arcade · PUMBILITY")]
    [Trait("Verifies", "PMBPLAY-003")]
    public void AMixWithNoCalculatorPageGetsTheEyebrowAlone(MixEnum mix, string eyebrow)
    {
        var cut = Render(mix);

        Assert.Equal(eyebrow, cut.Find(".pmb-eyebrow").TextContent.Trim());
        Assert.NotEmpty(cut.FindAll(".pmb-frame-nav a"));
    }

    private IRenderedComponent<PumbilitySectionFrame> Render(MixEnum mix)
    {
        CurrentUser.SetupGet(u => u.IsLoggedIn).Returns(true);
        CurrentUser.SetupGet(u => u.User).Returns(Owner);
        UiSettings.Setup(s => s.GetSelectedMix(It.IsAny<CancellationToken>())).ReturnsAsync(mix);
        Mediator.Setup(m => m.Send(It.IsAny<GetChartsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<Chart>());
        Mediator.Setup(m => m.Send(It.IsAny<GetPumbilityPageQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PumbilityPageRecord(mix, null, 0, null, null,
                Array.Empty<PoolEntry>(), Array.Empty<PoolEntry>(), Array.Empty<PumbilityTarget>()));

        this.RenderInteractive();
        return RenderComponent<PumbilitySectionFrame>(p => p
            .Add(f => f.Active, "breakdown")
            .Add(f => f.HeroFromBody, true)
            .Add(f => f.Body, _ => "<p>the section</p>"));
    }
}
