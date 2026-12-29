using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using ScoreTracker.Domain.Exceptions;
using ScoreTracker.Domain.Models;
using ScoreTracker.Randomizer.Contracts;
using ScoreTracker.Randomizer.Contracts.Commands;
using ScoreTracker.Randomizer.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Web.Components.Randomizer;
using ScoreTracker.Web.Pages.Tools;
using Xunit;

namespace ScoreTracker.Tests.Components.Randomizer;

public sealed class SharedPresetTests : RandomizerTestBase
{
    private readonly Guid _link = Guid.NewGuid();

    public SharedPresetTests()
    {
        Toggles.Set(FeatureToggle.Randomizer, FeatureState.Live);
        var plan = DrawPlan.From([DrawBucket.From(1, 5, "level between S20-S22 and songType = 'Arcade' and passed = false"), DrawBucket.From(2, 1, "level = D21")], DrawOrder.EasiestFirst);
        Mediator.Setup(m => m.Send(new GetSharedSettingsQuery(_link), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new SavedRandomizerSettings("<b>Bracket</b> Warmup", new RandomSettings(), MixEnum.Phoenix2, plan));
    }

    [Fact]
    [Trait("Verifies", "PRESET-008")]
    [Trait("Verifies", "PRESET-010")]
    public void AVisitorSeesWhatItDrawsAndIsSentToSignIn()
    {
        var page = Open();

        Assert.Equal(("<b>Bracket</b> Warmup", "Phoenix 2"), (page.Find("h1").TextContent, page.Find(".piu-lede").TextContent));
        Assert.Equal(["5 S20–S22 Arcade only, Not passed", "1 D21"], page.FindAll(".one").Select(one =>
            $"{one.QuerySelector("b")!.TextContent} {one.QuerySelector(".piu-levelspan")!.GetAttribute("aria-label")} {one.QuerySelector("small")?.TextContent}".Trim()));
        Assert.Equal("Easiest first", page.Find(".rules").TextContent);
        Assert.Contains("Log in to save these settings to your library.", page.Markup);
        Assert.Equal(("Login", "/Login"), (page.Find("a.piu-btn").TextContent.Trim(), page.Find("a.piu-btn").GetAttribute("href")));
        Assert.DoesNotContain("Save to my settings", page.Markup);
    }

    [Fact]
    [Trait("Verifies", "PRESET-009")]
    public async Task ASignedInPlayerSavesACopyAndGoesToTheRandomizer()
    {
        SignIn();
        Mediator.Setup(m => m.Send(new CopyPresetCommand(_link), It.IsAny<CancellationToken>())).ReturnsAsync(true);
        var page = Open();

        await page.FindAll("button").Single(button => button.TextContent.Trim() == "Save to my settings").ClickAsync(new MouseEventArgs());

        Assert.Equal("<b>Bracket</b> Warmup Saved!", JSInterop.Messages().Single().Words);
        Assert.EndsWith("/ChartRandomizer", Services.GetRequiredService<NavigationManager>().Uri);
    }

    [Fact]
    [Trait("Verifies", "PRESET-002")]
    [Trait("Verifies", "PRESET-009")]
    public async Task ACopyTooManyIsRefusedOnThePageAndTheButtonStillWorks()
    {
        SignIn();
        Mediator.SetupSequence(m => m.Send(new CopyPresetCommand(_link), It.IsAny<CancellationToken>())).ThrowsAsync(new RandomizerException("A player has 100 presets at most.")).ReturnsAsync(true);
        var page = Open();
        Task SaveAsync() => page.FindAll("button").Single(button => button.TextContent.Trim() == "Save to my settings").ClickAsync(new MouseEventArgs());

        await SaveAsync();
        Assert.Equal("A player has 100 presets at most.", JSInterop.Messages().Single().Words);
        await SaveAsync();

        Assert.EndsWith("/ChartRandomizer", Services.GetRequiredService<NavigationManager>().Uri);
    }

    [Fact]
    [Trait("Verifies", "PRESET-007")]
    [Trait("Verifies", "PRESET-008")]
    public async Task ALinkThatNobodyHasAnyMoreSaysSo()
    {
        SignIn();
        var page = Open();
        await page.FindAll("button").Single(button => button.TextContent.Trim() == "Save to my settings").ClickAsync(new MouseEventArgs());
        Assert.Contains("This settings link is invalid", page.Markup);

        Assert.Contains("Ask whoever shared it for a fresh link.", RenderComponent<RandomizerSharedSettings>(p => p.Add(s => s.Token, Guid.NewGuid())).Markup);
    }

    [Fact]
    public void WithoutTheToggleThePageOfALinkIsTodays()
    {
        Toggles.Set(FeatureToggle.Randomizer, FeatureState.Dark);

        var page = Open();

        Assert.Empty(page.FindComponents<SharedPreset>());
        Assert.Contains("rand-empty", page.Markup);
        Assert.Contains("Log in to save these settings to your library.", page.Markup);
    }

    private IRenderedComponent<RandomizerSharedSettings> Open() => RenderComponent<RandomizerSharedSettings>(p => p.Add(s => s.Token, _link));
}
