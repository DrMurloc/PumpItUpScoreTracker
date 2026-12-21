using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AngleSharp.Dom;
using Bunit;
using MediatR;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using ScoreTracker.CommunityTools.Contracts;
using ScoreTracker.CommunityTools.Contracts.Commands;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Web.Components.CommunityTools;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class ToolWebhookPanelTests : ComponentTestBase
{
    private static readonly Guid ToolId = Guid.Parse("dddddddd-4444-4444-4444-444444444444");

    private readonly Mock<IMediator> _mediator = new();

    public ToolWebhookPanelTests()
    {
        Services.AddSingleton(_mediator.Object);
    }

    private static ToolRecord Configured(string? savedUrl = "https://planner.example/score",
        bool hasSecret = true, bool hasHeader = true)
    {
        return new ToolRecord(ToolId, Guid.NewGuid(), "Maker", "Planner", null,
            "https://planner.example", ToolVisibility.Private, true,
            savedUrl is null ? WebhookMode.None : WebhookMode.ScorePush, savedUrl,
            new[] { MixEnum.Phoenix }, 0, DateTimeOffset.Now, null, null, null,
            hasHeader ? "X-PIU-Scores-Token" : null, hasHeader, hasSecret,
            null, null, null, false, null, null, ToolKind.Integrated, true, savedUrl is not null);
    }

    private IRenderedComponent<ToolWebhookPanel> Render(ToolRecord tool,
        Action? onChanged = null)
    {
        return RenderComponent<ToolWebhookPanel>(p =>
        {
            p.Add(x => x.Tool, tool);
            if (onChanged is not null) p.Add(x => x.OnChanged, onChanged);
        });
    }

    private static IElement Button(IRenderedComponent<ToolWebhookPanel> panel, string label)
    {
        return panel.FindAll("button").First(b => b.TextContent.Trim() == label);
    }

    private static Task TypeUrl(IRenderedComponent<ToolWebhookPanel> panel, string value)
    {
        return panel.FindAll("input").First().InputAsync(new ChangeEventArgs { Value = value });
    }

    [Fact]
    [Trait("Verifies", "HOOKS-010")]
    public void VerifyIsOfferedForASavedUrl()
    {
        var panel = Render(Configured());

        Assert.False(Button(panel, "Verify").HasAttribute("disabled"));
    }

    [Fact]
    [Trait("Verifies", "HOOKS-010")]
    public async Task VerifyIsWithheldWhileTheBoxHoldsAnUnsavedUrl()
    {
        var panel = Render(Configured());

        await TypeUrl(panel, "https://planner.example/v2/score");

        Assert.True(Button(panel, "Verify").HasAttribute("disabled"));
        Assert.Contains("Save first.", panel.Markup);
    }

    [Fact]
    [Trait("Verifies", "HOOKS-010")]
    public async Task ATrailingSlashFromTheServerIsNotAnUnsavedEdit()
    {
        var panel = Render(Configured("https://planner.example/"));

        await TypeUrl(panel, "https://planner.example");

        Assert.False(Button(panel, "Verify").HasAttribute("disabled"));
    }

    [Fact]
    [Trait("Verifies", "HOOKS-010")]
    public void VerifyIsWithheldUntilAVerificationSecretExists()
    {
        var panel = Render(Configured(hasSecret: false));

        Assert.True(Button(panel, "Verify").HasAttribute("disabled"));
    }

    [Fact]
    [Trait("Verifies", "HOOKS-009")]
    public async Task SavingAsksTheParentToRereadTheRecord()
    {
        var reloads = 0;
        var panel = Render(Configured(), () => reloads++);

        await Button(panel, "Save").ClickAsync(new MouseEventArgs());

        Assert.Equal(1, reloads);
    }

    [Fact]
    [Trait("Verifies", "HOOKS-007")]
    public async Task AFirstHeaderValueSavesWithNoStoredHeaderName()
    {
        var panel = Render(Configured(hasHeader: false));

        await panel.FindAll("input[type=password]").First().ChangeAsync(new ChangeEventArgs { Value = "s3cret" });
        await Button(panel, "Save").ClickAsync(new MouseEventArgs());

        _mediator.Verify(m => m.Send(
            It.Is<SetToolOutboundHeaderCommand>(c => c.ToolId == ToolId && c.Value == "s3cret"),
            It.IsAny<CancellationToken>()), Times.Once);
    }
}
