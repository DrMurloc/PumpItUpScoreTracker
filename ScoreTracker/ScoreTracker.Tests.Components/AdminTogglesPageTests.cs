using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Bunit;
using Microsoft.AspNetCore.Components.Web;
using Moq;
using ScoreTracker.Application.Commands;
using ScoreTracker.Application.Queries;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using TogglesPage = ScoreTracker.Web.Pages.Admin.Toggles;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class AdminTogglesPageTests : ComponentTestBase
{
    private FeatureToggleRecord _seasons = new(FeatureToggle.Seasons, FeatureState.SemiDark, null);

    public AdminTogglesPageTests()
    {
        CurrentUser.SetupGet(c => c.IsLoggedIn).Returns(true);
        CurrentUser.SetupGet(c => c.User).Returns(Owner);
        Mediator.Setup(m => m.Send(It.IsAny<GetFeatureTogglesQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => new List<FeatureToggleRecord> { _seasons });
        Mediator.Setup(m => m.Send(It.IsAny<SetFeatureStateCommand>(), It.IsAny<CancellationToken>()))
            .Callback<object, CancellationToken>((command, _) => _seasons = _seasons with
            {
                State = ((SetFeatureStateCommand)command).State, ChangedAt = new DateTimeOffset(2026, 12, 21, 9, 0, 0, TimeSpan.Zero)
            })
            .Returns(Task.CompletedTask);
    }

    private void VerifyFlips(FeatureState state, Times times)
    {
        Mediator.Verify(m => m.Send(It.Is<SetFeatureStateCommand>(c => c.Toggle == FeatureToggle.Seasons && c.State == state),
            It.IsAny<CancellationToken>()), times);
    }

    [Fact]
    [Trait("Verifies", "TOGGLE-004")]
    public void EachToggleShowsItsNameItsStateAndThatNobodyHasFlippedIt()
    {
        var page = RenderComponent<TogglesPage>();

        var row = page.Find("[data-testid=toggle-Seasons]");
        Assert.Contains("Phoenix 2 seasons", row.TextContent);
        Assert.Contains("Never flipped", row.TextContent);
        Assert.Contains("mud-button-filled", page.Find("[data-testid=toggle-Seasons-SemiDark]").ClassName);
    }

    [Fact]
    [Trait("Verifies", "TOGGLE-004")]
    public void TheComponentLibraryIsOneOfThem()
    {
        Mediator.Setup(m => m.Send(It.IsAny<GetFeatureTogglesQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Enum.GetValues<FeatureToggle>()
                .Select(t => new FeatureToggleRecord(t, FeatureState.SemiDark, null)).ToList());

        var page = RenderComponent<TogglesPage>();

        Assert.Contains("Component library", page.Find("[data-testid=toggle-ComponentLibrary]").TextContent);
    }

    [Fact]
    [Trait("Verifies", "TOGGLE-004")]
    public async Task DarkTakesOnePress()
    {
        var page = RenderComponent<TogglesPage>();

        await page.Find("[data-testid=toggle-Seasons-Dark]").ClickAsync(new MouseEventArgs());

        VerifyFlips(FeatureState.Dark, Times.Once());
        Assert.Contains("2026-12-21", page.Find("[data-testid=toggle-Seasons-since]").TextContent);
    }

    [Fact]
    [Trait("Verifies", "TOGGLE-004")]
    public async Task LiveAsksFirstAndActsOnlyOnYes()
    {
        var page = RenderComponent<TogglesPage>();

        await page.Find("[data-testid=toggle-Seasons-Live]").ClickAsync(new MouseEventArgs());

        Assert.Contains("Show it to every player?", page.Markup);
        VerifyFlips(FeatureState.Live, Times.Never());

        await page.Find("[data-testid=toggle-go-live]").ClickAsync(new MouseEventArgs());

        VerifyFlips(FeatureState.Live, Times.Once());
        Assert.DoesNotContain("Show it to every player?", page.Markup);
    }
}
