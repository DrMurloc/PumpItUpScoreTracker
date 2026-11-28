using System;
using System.Linq;
using System.Threading;
using AngleSharp.Dom;
using Bunit;
using MediatR;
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

    private static void TypeUrl(IRenderedComponent<ToolWebhookPanel> panel, string value)
    {
        panel.FindAll("input").First().Input(value);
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
    public void VerifyIsWithheldWhileTheBoxHoldsAnUnsavedUrl()
    {
        var panel = Render(Configured());

        TypeUrl(panel, "https://planner.example/v2/score");

        Assert.True(Button(panel, "Verify").HasAttribute("disabled"));
        Assert.Contains("Save first.", panel.Markup);
    }

    [Fact]
    [Trait("Verifies", "HOOKS-010")]
    public void ATrailingSlashFromTheServerIsNotAnUnsavedEdit()
    {
        var panel = Render(Configured("https://planner.example/"));

        TypeUrl(panel, "https://planner.example");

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
    public void SavingAsksTheParentToRereadTheRecord()
    {
        var reloads = 0;
        var panel = Render(Configured(), () => reloads++);

        Button(panel, "Save").Click();

        Assert.Equal(1, reloads);
    }

    [Fact]
    [Trait("Verifies", "HOOKS-007")]
    public void AFirstHeaderValueSavesWithNoStoredHeaderName()
    {
        var panel = Render(Configured(hasHeader: false));

        panel.FindAll("input[type=password]").First().Change("s3cret");
        Button(panel, "Save").Click();

        _mediator.Verify(m => m.Send(
            It.Is<SetToolOutboundHeaderCommand>(c => c.ToolId == ToolId && c.Value == "s3cret"),
            It.IsAny<CancellationToken>()), Times.Once);
    }
}
