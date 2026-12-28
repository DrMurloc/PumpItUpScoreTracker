using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Bunit;
using MediatR;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using ScoreTracker.CommunityTools.Contracts;
using ScoreTracker.CommunityTools.Contracts.Commands;
using ScoreTracker.CommunityTools.Contracts.Queries;
using ScoreTracker.Identity.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Web.Components.Account;
using ScoreTracker.Web.Components.CommunityTools;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class KeysShownOnceTests : ComponentTestBase
{
    private const string Key = "piu_scores_live_made-up";
    private static readonly Guid Tool = Guid.Parse("eeeeeeee-5555-5555-5555-555555555555");
    private static readonly Guid Token = Guid.Parse("0f9d2f3a-5a0f-4c55-9f57-1d2c3b4a5968");

    private readonly Mock<IMediator> _mediator = new();

    public KeysShownOnceTests()
    {
        Services.AddSingleton(_mediator.Object);
        _mediator.Setup(m => m.Send(It.IsAny<CreateToolCommand>(), It.IsAny<CancellationToken>())).ReturnsAsync(Tool);
        _mediator.Setup(m => m.Send(It.IsAny<CreateToolApiKeyCommand>(), It.IsAny<CancellationToken>())).ReturnsAsync(new MintedApiKey(Guid.NewGuid(), Key, null));
        _mediator.Setup(m => m.Send(It.IsAny<GetToolApiKeysQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(Array.Empty<ApiKeyRecord>());
        _mediator.Setup(m => m.Send(It.IsAny<GetUserApiTokenQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(Token);
    }

    private static void IsMasked(IRenderedFragment page, string secret, int times)
    {
        var shown = page.FindAll("*").Where(element => element.Children.Length == 0 && element.OuterHtml.Contains(secret)).ToArray();
        Assert.Equal(times, shown.Length);
        Assert.All(shown, element => Assert.NotNull(element.Closest("[data-clarity-mask=true]")));
    }

    private static Task PressAsync(IRenderedFragment page, string button) =>
        page.FindAll("button").First(b => b.TextContent.Trim() == button).ClickAsync(new MouseEventArgs());

    [Fact]
    public async Task ANewKeyIsMasked()
    {
        var page = Render(builder =>
        {
            builder.OpenComponent<MudBlazor.MudPopoverProvider>(0);
            builder.CloseComponent();
            builder.OpenComponent<MudBlazor.MudDialogProvider>(1);
            builder.CloseComponent();
            builder.OpenComponent<ToolKeyPanel>(2);
            builder.AddAttribute(3, nameof(ToolKeyPanel.ToolId), Tool);
            builder.CloseComponent();
        });
        await PressAsync(page, "Create key");
        await page.FindAll("input").First().InputAsync(new ChangeEventArgs { Value = "production" });

        await PressAsync(page, "Create key");

        IsMasked(page, Key, 2);
    }

    [Fact]
    public async Task ANewSecretIsMasked()
    {
        var page = RenderComponent<ToolWebhookPanel>(p => p.Add(x => x.Tool, new ToolRecord(Tool, Guid.NewGuid(), "Maker", "Planner", null, null, ToolVisibility.Private, true, WebhookMode.ScorePush,
            "https://planner.example/score", new[] { MixEnum.Phoenix }, 0, DateTimeOffset.UnixEpoch, null, null, null, null, false, false, null, null, null, false, null, null, ToolKind.Integrated, true, true)));

        await PressAsync(page, "Generate one");

        Assert.StartsWith(WebhookVerificationSecret.Prefix, page.Find(".ct-secret pre").TextContent);
        IsMasked(page, page.Find(".ct-secret pre").TextContent, 2);
    }

    [Fact]
    public void AnAccountsTokenIsMasked()
    {
        var page = RenderComponent<ApiTokenPanel>();

        Assert.Contains("Authorization Header: Basic ", page.Markup);
        Assert.NotNull(page.Find("input").Closest("[data-clarity-mask=true]"));
        IsMasked(page, "Authorization Header: Basic ", 1);
    }
}
