using Bunit;
using Bunit.TestDoubles;
using MediatR;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using ScoreTracker.CommunityTools.Contracts;
using ScoreTracker.CommunityTools.Contracts.Queries;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Tests.Components.ToolPages;

public abstract class ToolPageTestBase : ComponentTestBase
{
    protected static readonly string Address = $"/Developers/{MadeUpTool.Id}";

    private readonly Dictionary<Guid, ToolPageRecord> _pages = new();

    protected ToolPageTestBase()
    {
        SignedInAs(MadeUpTool.MakerId);
        UiSettings.Setup(u => u.GetSelectedMix(It.IsAny<CancellationToken>())).ReturnsAsync(MixEnum.Phoenix2);
        Services.AddSingleton(Mock.Of<IDateTimeOffsetAccessor>(c => c.Now == MadeUpTool.Now));
        Mediator.Setup(m => m.Send(It.IsAny<GetToolPageQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((IRequest<ToolPageRecord?> asked, CancellationToken _) => _pages.GetValueOrDefault(((GetToolPageQuery)asked).ToolId));
        Mediator.Setup(m => m.Send(It.IsAny<GetMyToolNamesQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => _pages.Values.Select(page => new ToolNameRecord(page.Tool.Id, page.Tool.Name, page.Tool.Visibility)).ToArray());
        Toggles.Set(FeatureToggle.CommunityToolsPages, FeatureState.Live);
        this.RenderInteractive();
        Script = JSInterop.SetupModule("./js/tool-page.js");
        Script.Mode = JSRuntimeMode.Loose;
        WhileAKeyIsNotSaved = JSInterop.SetupModule("./js/new-key.js");
        WhileAKeyIsNotSaved.Mode = JSRuntimeMode.Loose;
    }

    protected BunitJSModuleInterop Script { get; }

    protected BunitJSModuleInterop WhileAKeyIsNotSaved { get; }

    protected FakeNavigationManager Nav => Services.GetRequiredService<FakeNavigationManager>();

    protected string At => Nav.Uri[(Nav.BaseUri.Length - 1)..];

    protected void SignedInAs(Guid userId, string name = "NIGHTJAR")
    {
        CurrentUser.SetupGet(c => c.IsLoggedIn).Returns(true);
        CurrentUser.SetupGet(c => c.User).Returns(new User(userId, Name.From(name), true, null, new Uri("https://example.invalid/a.png"), null));
    }

    private protected void ThereIs(MadeUpTool tool)
    {
        var page = tool.Page();
        _pages[page.Tool.Id] = page;
    }

    protected IRenderedComponent<TPage> Open<TPage>(string address) where TPage : ComponentBase
    {
        Nav.NavigateTo(address);
        return RenderComponent<TPage>(ComponentParameter.CreateParameter("ToolId", MadeUpTool.Id));
    }

    protected static string Text(IRenderedFragment page, string part) => string.Join(" ", page.Find(part).TextContent.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

    protected static string[] Texts(IRenderedFragment page, string part) =>
        page.FindAll(part).Select(found => string.Join(" ", found.TextContent.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))).ToArray();
}
