using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Bunit;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.AspNetCore.Components.Web;
using Moq;
using MudBlazor;
using AngleSharp.Dom;
using ScoreTracker.Domain.Models;
using ScoreTracker.Identity.Contracts.Queries;
using ScoreTracker.OfficialMirror.Contracts;
using ScoreTracker.OfficialMirror.Contracts.Commands;
using ScoreTracker.OfficialMirror.Contracts.Events;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Web.Components;
using ScoreTracker.Web.Services;
using ScoreTracker.Web.Services.UiNotifications;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class ScoreCheckPanelTests : ComponentTestBase
{
    private readonly UiNotificationHub _hub = new();
    private readonly Mock<IMediator> _mediator = new();
    private readonly Mock<ISnackbar> _snackbar = new();
    private readonly Guid _me = Guid.NewGuid();

    public ScoreCheckPanelTests()
    {
        CurrentUser.SetupGet(c => c.IsLoggedIn).Returns(true);
        CurrentUser.SetupGet(c => c.User)
            .Returns(new User(_me, "Me", true, null, new Uri("https://piu.test/me.png"), null));
        Services.AddSingleton(_mediator.Object);
        Services.AddSingleton<IUiNotificationHub>(_hub);
        Services.AddSingleton(_snackbar.Object);
        Services.AddScoped<BrokenScorePreference>();
        Scans(3);
    }

    private void Scans(int left)
    {
        _mediator.Setup(m => m.Send(It.IsAny<GetDeepScansRemainingQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(left);
    }

    private IRenderedComponent<ScoreCheckPanel> Render(bool credentials = true, bool busy = false)
    {
        return RenderComponent<ScoreCheckPanel>(p => p
            .Add(c => c.Mix, MixEnum.Phoenix)
            .Add(c => c.CardId, "card")
            .Add(c => c.GameTag, "TAG #1")
            .Add(c => c.Busy, busy)
            .Add(c => c.Credentials, () => credentials ? new TypedCredentialSource("user", "pass") : null));
    }

    private Task Finish(IRenderedComponent<ScoreCheckPanel> panel, int added, int checkedCount = 2851)
    {
        return panel.InvokeAsync(() => _hub.PublishAsync(UiTopics.User(_me),
            new ImportCheckCompletedEvent(_me, MixEnum.Phoenix, added, checkedCount)));
    }

    private static IElement Button(IRenderedComponent<ScoreCheckPanel> panel, string text)
    {
        return panel.FindAll("button").First(b => b.TextContent.Contains(text));
    }

    [Fact]
    [Trait("Verifies", "CHECK-001")]
    [Trait("Verifies", "CHECK-005")]
    public void BothActionsAreOfferedFromTheStartWithTheDeepScanBudgetOnItsOwnButton()
    {
        var markup = Render().Markup;

        Assert.Contains("Import and check", markup);
        Assert.Contains("Deep scan", markup);
        Assert.Contains("3 left this month", markup);
    }

    [Fact]
    [Trait("Verifies", "CHECK-015")]
    public async Task AFinishedRunReportsWhatItAddedAndPointsAtTheSession()
    {
        var panel = Render();

        await Finish(panel, added: 3);

        Assert.Contains("Added 3 scores", panel.Markup);
        Assert.Contains("sessions page", panel.Markup);
        Assert.DoesNotContain("Add these", panel.Markup);
    }

    [Fact]
    [Trait("Verifies", "CHECK-015")]
    public async Task ACleanAccountSaysSoAndOffersNoSessionLink()
    {
        var panel = Render();

        await Finish(panel, added: 0);

        Assert.Contains("Nothing missing", panel.Markup);
        Assert.Contains("2,851", panel.Markup);
        Assert.DoesNotContain("sessions page", panel.Markup);
    }

    [Fact]
    [Trait("Verifies", "CHECK-015")]
    public async Task BothButtonsStayAvailableAfterARun()
    {
        var panel = Render();

        await Finish(panel, added: 0);

        Assert.Contains("Import and check", panel.Markup);
        Assert.Contains("Deep scan", panel.Markup);
    }

    [Fact]
    [Trait("Verifies", "CHECK-002")]
    [Trait("Verifies", "CHECK-005")]
    public void AnExhaustedAllowanceDisablesTheDeepScanAndNamesTheUnlock()
    {
        Scans(0);

        var panel = Render();

        Assert.True(Button(panel, "Deep scan").HasAttribute("disabled"));
        Assert.False(Button(panel, "Import and check").HasAttribute("disabled"));
        Assert.Contains("None left", panel.Markup);
    }

    [Fact]
    [Trait("Verifies", "CHECK-014")]
    public void TheRunningStateSaysLeavingIsFine()
    {
        _mediator.Setup(m => m.Send(It.IsAny<StartImportCheckCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ImportCheckStartResult(ImportCheckStartOutcome.Started, 3));
        var panel = Render();

        Button(panel, "Import and check").Click();

        Assert.Contains("You can leave", panel.Markup);
    }

    [Fact]
    [Trait("Verifies", "CHECK-003")]
    public void TheDeepScanButtonAsksForADeepScan()
    {
        var started = new List<StartImportCheckCommand>();
        _mediator.Setup(m => m.Send(It.IsAny<StartImportCheckCommand>(), It.IsAny<CancellationToken>()))
            .Callback((object c, CancellationToken _) => started.Add((StartImportCheckCommand)c))
            .ReturnsAsync(new ImportCheckStartResult(ImportCheckStartOutcome.Started, 2));
        var panel = Render();

        Button(panel, "Deep scan").Click();

        Assert.True(Assert.Single(started).DeepScan);
    }

    [Fact]
    [Trait("Verifies", "CHECK-002")]
    public void EveryActionIsBlockedWithoutACredential()
    {
        var buttons = Render(credentials: false).FindAll("button");

        Assert.NotEmpty(buttons);
        Assert.All(buttons, b => Assert.True(b.HasAttribute("disabled")));
    }

    [Fact]
    [Trait("Verifies", "CHECK-002")]
    public void EveryActionIsBlockedWhileTheImportItselfIsRunning()
    {
        var buttons = Render(busy: true).FindAll("button");

        Assert.NotEmpty(buttons);
        Assert.All(buttons, b => Assert.True(b.HasAttribute("disabled")));
    }

    [Fact]
    [Trait("Verifies", "CHECK-004")]
    public async Task ACheckInsideTheCooldownSaysHowLongIsLeft()
    {
        _mediator.Setup(m => m.Send(It.IsAny<StartImportCheckCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ImportCheckStartResult(ImportCheckStartOutcome.CoolingDown, 3,
                TimeSpan.FromSeconds(190)));
        var panel = Render();

        await Button(panel, "Import and check").ClickAsync(new MouseEventArgs());

        _snackbar.Verify(s => s.Add("You can import again in 4 min.", Severity.Error,
            It.IsAny<Action<SnackbarOptions>>(), It.IsAny<string>()), Times.Once);
        Assert.False(Button(panel, "Import and check").HasAttribute("disabled"));
    }

    [Fact]
    [Trait("Verifies", "CHECK-004")]
    public async Task ARefusedCheckLeavesTheLastResultOnScreen()
    {
        _mediator.Setup(m => m.Send(It.IsAny<StartImportCheckCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ImportCheckStartResult(ImportCheckStartOutcome.Started, 3));
        var panel = Render();
        await Button(panel, "Import and check").ClickAsync(new MouseEventArgs());
        await Finish(panel, added: 2);
        Assert.Contains("Added 2 scores", panel.Markup);
        _mediator.Setup(m => m.Send(It.IsAny<StartImportCheckCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ImportCheckStartResult(ImportCheckStartOutcome.CoolingDown, 3,
                TimeSpan.FromMinutes(4)));

        await Button(panel, "Import and check").ClickAsync(new MouseEventArgs());

        Assert.Contains("Added 2 scores", panel.Markup);
    }
}
