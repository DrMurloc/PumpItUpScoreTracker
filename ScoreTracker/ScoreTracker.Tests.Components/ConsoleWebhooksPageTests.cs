using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using AngleSharp.Dom;
using Bunit;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using ScoreTracker.CommunityTools.Contracts;
using ScoreTracker.CommunityTools.Contracts.Queries;
using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web.Pages.CommunityTools;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class ConsoleWebhooksPageTests : ComponentTestBase
{
    private static readonly Guid ToolId = Guid.Parse("eeeeeeee-5555-5555-5555-555555555555");
    private static readonly Guid OwnerId = Guid.Parse("ffffffff-6666-6666-6666-666666666666");

    private readonly Mock<IMediator> _mediator = new();

    private ToolRecord _stored = Tool();

    public ConsoleWebhooksPageTests()
    {
        Services.AddSingleton(_mediator.Object);

        CurrentUser.SetupGet(c => c.IsLoggedIn).Returns(true);
        CurrentUser.SetupGet(c => c.User).Returns(new User(OwnerId, Name.From("TUSA"), true, null,
            new Uri("https://piu.test/a.png"), null));

        _mediator.Setup(m => m.Send(It.IsAny<GetMyToolsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => new[] { _stored });
    }

    private static ToolRecord Tool(string? webhookUrl = null, bool hasSecret = true)
    {
        return new ToolRecord(ToolId, OwnerId, "TUSA", "Planner", null, "https://planner.example",
            ToolVisibility.Private, true,
            webhookUrl is null ? WebhookMode.None : WebhookMode.ScorePush, webhookUrl,
            Array.Empty<MixEnum>(), 0, DateTimeOffset.Now, null, null, null,
            "X-PIU-Scores-Token", true, hasSecret,
            null, null, null, false, null, null, ToolKind.Integrated, true, webhookUrl is not null);
    }

    private IRenderedComponent<ConsoleWebhooks> Render()
    {
        return RenderComponent<ConsoleWebhooks>(p => p.Add(x => x.ToolId, ToolId));
    }

    private static IElement Button(IRenderedComponent<ConsoleWebhooks> page, string label)
    {
        return page.FindAll("button").First(b => b.TextContent.Trim() == label);
    }

    [Fact]
    [Trait("Verifies", "HOOKS-009")]
    public void VerifyLightsUpOnceTheSavedRecordHasTheUrl()
    {
        var page = Render();

        Button(page, "Score Push").Click();
        page.FindAll("input").First().Input("https://planner.example/score");
        Assert.True(Button(page, "Verify").HasAttribute("disabled"));

        _stored = Tool("https://planner.example/score");
        Button(page, "Save").Click();

        Assert.False(Button(page, "Verify").HasAttribute("disabled"));
    }

    [Fact]
    [Trait("Verifies", "HOOKS-010")]
    public void TheSaveANullSecretNudgeClearsOnceOneIsStored()
    {
        _stored = Tool("https://planner.example/score", hasSecret: false);
        var page = Render();

        Assert.Contains("Save a verification secret first.", page.Markup);

        _stored = Tool("https://planner.example/score");
        Button(page, "Save").Click();

        Assert.DoesNotContain("Save a verification secret first.", page.Markup);
    }
}
