using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Bunit;
using MediatR;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using ScoreTracker.CommunityTools.Contracts;
using ScoreTracker.CommunityTools.Contracts.Commands;
using ScoreTracker.CommunityTools.Contracts.Queries;
using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web.Pages.Admin;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class CommunityToolsReviewPageTests : ComponentTestBase
{
    private static readonly DateTimeOffset Now = new(2026, 8, 1, 12, 0, 0, TimeSpan.Zero);
    private static readonly Guid ToolId = Guid.Parse("cccccccc-3333-3333-3333-333333333333");

    private readonly Mock<IMediator> _mediator = new();

    public CommunityToolsReviewPageTests()
    {
        Services.AddSingleton(_mediator.Object);

        _mediator.Setup(m => m.Send(It.IsAny<GetAllToolsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<ToolRecord>());
        _mediator.Setup(m => m.Send(It.IsAny<GetToolMakerBansQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<ToolMakerBanRecord>());
    }

    private static readonly Guid AdminId = Guid.Parse("E38954C4-B1B1-418A-93F6-C4B25C98B713");

    private void GivenAdmin(bool isAdmin)
    {
        CurrentUser.SetupGet(c => c.IsLoggedIn).Returns(true);
        CurrentUser.SetupGet(c => c.User).Returns(new User(
            isAdmin ? AdminId : Guid.NewGuid(), Name.From("DrMurloc"), true, null,
            new Uri("https://piu.test/a.png"), null));
    }

    private void GivenQueue(params ToolRecord[] tools)
    {
        _mediator.Setup(m => m.Send(It.IsAny<GetToolsAwaitingReviewQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(tools);
    }

    private const string TusasDiscord = "123456789012345678";

    private static ToolRecord Pending(WebhookMode mode = WebhookMode.ScorePush,
        string? rejection = null, string? repository = "https://github.com/tusa/planner",
        string? discordId = TusasDiscord, string? discordHandle = "tusa.piu")
    {
        return new ToolRecord(ToolId, Guid.NewGuid(), "TUSA", "Planner", "Plans your sessions.",
            "https://planner.example/", ToolVisibility.PendingApproval, false, mode,
            "https://planner.example/hook", Array.Empty<MixEnum>(), 3, Now, null, rejection, Now,
            "X-Planner-Token", true, true,
            repository, repository is null ? null : "tusa", Now, discordId is not null, discordId,
            discordHandle, ToolKind.Integrated, true, true);
    }

    private IRenderedFragment Render()
    {
        return Render(builder =>
        {
            builder.OpenComponent<MudBlazor.MudDialogProvider>(0);
            builder.CloseComponent();
            builder.OpenComponent<CommunityToolsReview>(1);
            builder.CloseComponent();
        });
    }

    [Fact]
    [Trait("Verifies", "NAV-017")]
    [Trait("Verifies", "REVIEW-001")]
    public void ANonAdminSeesNothingAndTheQueueIsNeverQueried()
    {
        GivenAdmin(false);
        GivenQueue(Pending());

        var cut = Render();

        Assert.Contains("Admins only", cut.Markup);
        Assert.DoesNotContain("Planner", cut.Markup);
        _mediator.Verify(m => m.Send(It.IsAny<GetToolsAwaitingReviewQuery>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    [Trait("Verifies", "REVIEW-004")]
    public void TheQueueShowsWhatPlayersWillSeeAndWhoRegisteredIt()
    {
        GivenAdmin(true);
        GivenQueue(Pending());

        var cut = Render();

        Assert.Contains("Planner", cut.Markup);
        Assert.Contains("Plans your sessions.", cut.Markup);
        Assert.Contains("https://planner.example/", cut.Markup);
        Assert.Contains("TUSA", cut.Markup);
    }

    [Fact]
    [Trait("Verifies", "REVIEW-004")]
    public void AnEmptyQueueSaysSoRatherThanRenderingNothing()
    {
        GivenAdmin(true);
        GivenQueue();

        var cut = Render();

        Assert.Contains("Nothing waiting.", cut.Markup);
    }

    [Fact]
    [Trait("Verifies", "REVIEW-005")]
    public void ApproveSendsTheCommand()
    {
        GivenAdmin(true);
        GivenQueue(Pending());
        var cut = Render();

        cut.FindAll("button").First(b => b.TextContent.Contains("Approve")).Click();

        _mediator.Verify(m => m.Send(new ApproveToolCommand(ToolId, "Planner", "Plans your sessions.",
            "https://planner.example/", "https://github.com/tusa/planner"), It.IsAny<CancellationToken>()), Times.Once);
    }

    private sealed class Refused() : CommunityToolsException("It changed.");

    [Fact]
    [Trait("Verifies", "REVIEW-005")]
    public async Task AToolThatChangedMeanwhileShowsWhatItSaysNow()
    {
        GivenAdmin(true);
        GivenQueue(Pending());
        var cut = Render();
        _mediator.Setup(m => m.Send(It.IsAny<ApproveToolCommand>(), It.IsAny<CancellationToken>()))
            .Callback(() => GivenQueue(Pending() with { Description = "Something else entirely." }))
            .ThrowsAsync(new Refused());

        await cut.FindAll("button").First(b => b.TextContent.Contains("Approve")).ClickAsync(new MouseEventArgs());

        Assert.Contains("Something else entirely.", cut.Markup);
        Assert.Equal("It changed.", Assert.Single(Services.GetRequiredService<MudBlazor.ISnackbar>().ShownSnackbars).Message);
    }

    [Fact]
    [Trait("Verifies", "REVIEW-006")]
    public void RejectAsksForAReasonBeforeSendingAnything()
    {
        GivenAdmin(true);
        GivenQueue(Pending());
        var cut = Render();

        cut.FindAll("button").First(b => b.TextContent.Contains("Reject")).Click();

        Assert.Contains("What should they change?", cut.Markup);
        _mediator.Verify(m => m.Send(It.IsAny<RejectToolCommand>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    [Trait("Verifies", "REVIEW-006")]
    public void RejectSendsTheReasonTheAdminTyped()
    {
        GivenAdmin(true);
        GivenQueue(Pending());
        var cut = Render();
        cut.FindAll("button").First(b => b.TextContent.Contains("Reject")).Click();

        cut.Find("textarea").Input("The description doesn't say what it does.");
        cut.Find(".mud-dialog").QuerySelectorAll("button")
            .First(b => b.TextContent.Contains("Reject")).Click();

        _mediator.Verify(m => m.Send(It.Is<RejectToolCommand>(c =>
                c.ToolId == ToolId && c.Reason == "The description doesn't say what it does."),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "REVIEW-004")]
    public void ASessionModeToolCarriesTheExtraWarning()
    {
        GivenAdmin(true);
        GivenQueue(Pending(WebhookMode.PiuGameSession));

        var cut = Render();

        Assert.Contains("asks players for their PIUGame session", cut.Markup);
    }

    [Fact]
    [Trait("Verifies", "REVIEW-004")]
    public void AnOrdinaryToolDoesNotCarryTheSessionWarning()
    {
        GivenAdmin(true);
        GivenQueue(Pending());

        var cut = Render();

        Assert.DoesNotContain("asks players for their PIUGame session", cut.Markup);
    }

    [Fact]
    [Trait("Verifies", "REVIEW-004")]
    public void TheQueueShowsTheMakersLinkedDiscordAndOpensTheirProfile()
    {
        GivenAdmin(true);
        GivenQueue(Pending());

        var cut = Render();

        var discord = cut.FindAll("a").Single(a => a.TextContent.Contains("@tusa.piu"));
        Assert.Equal($"https://discord.com/users/{TusasDiscord}", discord.GetAttribute("href"));
    }

    [Fact]
    [Trait("Verifies", "REVIEW-004")]
    public void AMakerWithNoDiscordLinkedReadsNotLinked()
    {
        GivenAdmin(true);
        GivenQueue(Pending(discordId: null, discordHandle: null));

        var cut = Render();

        Assert.Contains("Not linked", cut.Markup);
    }

    [Fact]
    public void TheSourceCarriesNoReachabilityVerdict()
    {
        GivenAdmin(true);
        GivenQueue(Pending());

        var cut = Render();

        Assert.Contains("https://github.com/tusa/planner", cut.Markup);
        Assert.DoesNotContain("Not checked", cut.Markup);
        Assert.DoesNotContain("Reachable", cut.Markup);
    }

    [Fact]
    public void APreviousRejectionReasonIsShownOnResubmission()
    {
        GivenAdmin(true);
        GivenQueue(Pending(rejection: "No description."));

        var cut = Render();

        Assert.Contains("No description.", cut.Markup);
    }
}
