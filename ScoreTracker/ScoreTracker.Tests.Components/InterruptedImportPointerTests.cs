using System;
using System.Threading;
using Bunit;
using MediatR;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using MudBlazor;
using ScoreTracker.Domain.Models;
using ScoreTracker.OfficialMirror.Contracts;
using ScoreTracker.OfficialMirror.Contracts.Commands;
using ScoreTracker.OfficialMirror.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Web.Components;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class InterruptedImportPointerTests : ComponentTestBase
{
    private static readonly DateTimeOffset Started = new(2026, 8, 9, 2, 39, 0, TimeSpan.Zero);
    private static readonly Guid UserId = Guid.NewGuid();

    private readonly Mock<IMediator> _mediator = new();

    public InterruptedImportPointerTests()
    {
        Services.AddSingleton(_mediator.Object);
        CurrentUser.SetupGet(u => u.IsLoggedIn).Returns(true);
        CurrentUser.SetupGet(u => u.User).Returns(new User(UserId, "Murloc", true, null, new Uri("https://piu.test/m.png"), null));
    }

    private void GivenUnacknowledged(ImportAttemptRecord? run)
    {
        _mediator.Setup(m => m.Send(It.IsAny<GetUnacknowledgedInterruptedImportQuery>(),
            It.IsAny<CancellationToken>())).ReturnsAsync(run);
    }

    private IRenderedFragment RenderPointer()
    {
        return Render(builder =>
        {
            builder.OpenComponent<MudDialogProvider>(0);
            builder.CloseComponent();
            builder.OpenComponent<InterruptedImportPointer>(1);
            builder.CloseComponent();
        });
    }

    private static ImportAttemptRecord InterruptedRun()
    {
        return new ImportAttemptRecord(Guid.NewGuid(), MixEnum.Phoenix2, ImportKind.Standard, Started,
            Started.AddMinutes(3), ImportOutcome.Interrupted, Guid.NewGuid(), null);
    }

    [Fact]
    [Trait("Verifies", "IMPHIST-012")]
    public void ShowsNothingWhenThereIsNoInterruptedRun()
    {
        GivenUnacknowledged(null);

        var pointer = RenderComponent<InterruptedImportPointer>();

        Assert.Empty(pointer.Markup.Trim());
    }

    [Fact]
    [Trait("Verifies", "IMPHIST-012")]
    public void ShowsNothingToAVisitorWhoIsNotSignedIn()
    {
        CurrentUser.SetupGet(u => u.IsLoggedIn).Returns(false);
        GivenUnacknowledged(InterruptedRun());

        var pointer = RenderComponent<InterruptedImportPointer>();

        Assert.Empty(pointer.Markup.Trim());
        _mediator.Verify(m => m.Send(It.IsAny<GetUnacknowledgedInterruptedImportQuery>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "IMPHIST-012")]
    public void AnInterruptedRunRaisesTheNoticeAndOffersARetry()
    {
        GivenUnacknowledged(InterruptedRun());

        var pointer = RenderPointer();

        Assert.Contains("Your import didn't finish", pointer.Markup);
        Assert.Contains("Import again", pointer.Markup);
        Assert.Contains("Dismiss", pointer.Markup);
    }

    [Fact]
    public void TheNoticeDoesNotCallItAFailure()
    {
        GivenUnacknowledged(InterruptedRun());

        var pointer = RenderPointer();

        Assert.DoesNotContain("failed", pointer.Markup, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    [Trait("Verifies", "IMPHIST-011")]
    public void ImportAgainLinksToTheImportPageRatherThanStartingARun()
    {
        GivenUnacknowledged(InterruptedRun());

        var pointer = RenderPointer();

        Assert.Contains("/UploadPhoenixScores", pointer.Markup);
    }

    [Fact]
    [Trait("Verifies", "IMPHIST-012")]
    public void OpeningTheNoticeAcknowledgesTheRun()
    {
        var run = InterruptedRun();
        GivenUnacknowledged(run);

        RenderComponent<InterruptedImportPointer>();

        _mediator.Verify(m => m.Send(
            It.Is<AcknowledgeImportInterruptionCommand>(c => c.ImportResultId == run.Id),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public void NothingIsAcknowledgedWhenThereIsNoNoticeToShow()
    {
        GivenUnacknowledged(null);

        RenderComponent<InterruptedImportPointer>();

        _mediator.Verify(m => m.Send(It.IsAny<AcknowledgeImportInterruptionCommand>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }
}
