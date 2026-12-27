using System.Text;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using ScoreTracker.CommunityTools.Contracts;
using ScoreTracker.CommunityTools.Contracts.Queries;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web.Controllers;
using ScoreTracker.Web.Services;
using Swashbuckle.AspNetCore.Swagger;

namespace ScoreTracker.Tests.Api.ToolGuides;

public sealed class ToolGuideControllerTests
{
    private static readonly Guid Maker = Guid.Parse("c5a0f1d8-2b7e-4963-8e15-90d4b3a6c271");
    private static readonly Guid Maintainer = Guid.Parse("E38954C4-B1B1-418A-93F6-C4B25C98B713");
    private static readonly DateTimeOffset Now = new(2026, 12, 27, 15, 30, 0, TimeSpan.Zero);

    private static readonly ToolRecord Almanac = new(Guid.Parse("7f3d9a52-6c1e-4b08-9d24-5a1c8e60b7f3"), Maker, "NIGHTJAR", "Arrow / “Almanac”", null, null, ToolVisibility.Private, true,
        WebhookMode.None, null, [], 0, Now, null, null, null, null, false, false, null, null, Now, true, null, null, ToolKind.Integrated, true, false);

    private readonly Mock<ICurrentUserAccessor> _currentUser = new();
    private readonly Mock<IMediator> _mediator = new();
    private FeatureState _state = FeatureState.Live;

    public ToolGuideControllerTests()
    {
        SignedInAs(Maker);
        _mediator.Setup(m => m.Send(new GetToolQuery(Almanac.Id), It.IsAny<CancellationToken>())).ReturnsAsync(Almanac);
        _mediator.Setup(m => m.Send(new GetToolApiKeysQuery(Almanac.Id), It.IsAny<CancellationToken>()))
            .ReturnsAsync([new ApiKeyRecord(Guid.NewGuid(), "production", "9f3e", Now, null, null, false)]);
    }

    private void SignedInAs(Guid? user)
    {
        _currentUser.SetupGet(c => c.IsLoggedIn).Returns(user != null);
        if (user is { } id) _currentUser.SetupGet(c => c.User).Returns(new User(id, Name.From("Somebody"), true, null, new Uri("https://example.invalid/a.png"), null));
        else _currentUser.SetupGet(c => c.User).Throws<InvalidOperationException>();
    }

    private async Task<IActionResult> AskAsync(Guid? tool = null, string? language = "python")
    {
        var toggles = new Mock<IFeatureToggleReader>();
        toggles.Setup(t => t.IsOnFor(FeatureToggle.CommunityToolsPages, It.IsAny<User?>())).Returns((FeatureToggle _, User? person) => _state.IsOnFor(person));
        var schema = new Mock<IAsyncSwaggerProvider>();
        schema.Setup(s => s.GetSwaggerAsync("v1", null, null)).Returns(TheSite.SchemaAsync);
        var controller = new ToolGuideController(_mediator.Object, _currentUser.Object, new FeatureGate(toggles.Object, _currentUser.Object), Mock.Of<IDateTimeOffsetAccessor>(c => c.Now == Now), schema.Object)
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() }
        };
        (controller.Request.Scheme, controller.Request.Host) = ("https", new HostString("piu.example"));
        return await controller.Guide(tool ?? Almanac.Id, language, CancellationToken.None);
    }

    private static string Text(IActionResult answer) => Encoding.UTF8.GetString(Assert.IsType<FileContentResult>(answer).FileContents);

    [Fact]
    [Trait("Verifies", "CONSOLE-027")]
    public async Task TheMakerGetsAMarkdownFileNamedAfterTheTool()
    {
        var answer = await AskAsync();

        var file = Assert.IsType<FileContentResult>(answer);
        Assert.Equal(("text/markdown; charset=utf-8", "arrow-almanac-piu-scores.md"), (file.ContentType, file.FileDownloadName));
        var guide = Text(answer);
        Assert.StartsWith("# Arrow / “Almanac”: building on PIU Scores\n", guide);
        Assert.Contains("- **Address:** `https://piu.example`", guide);
        Assert.Contains("- **Keys:** production (…9f3e, never expires).", guide);
        Assert.Contains("**`/api/v2/players/{playerId}/scores`** Their best on each chart of a mix", guide);
    }

    [Theory]
    [Trait("Verifies", "CONSOLE-027")]
    [InlineData("csharp", "## A start in C#")]
    [InlineData("java", "## A start in Java")]
    [InlineData("python", "## A start in Python")]
    [InlineData("typescript", "## A start in TypeScript")]
    [InlineData(null, "## A start in C#")]
    [InlineData("3", "## A start in C#")]
    public async Task ItsSamplesAreInTheLanguagePickedOnThePage(string? language, string says)
    {
        Assert.Contains(says, Text(await AskAsync(language: language)));
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-027")]
    public async Task NobodySignedInGetsAnAddressNoPageAnswersAndNothingIsRead()
    {
        SignedInAs(null);

        Assert.IsType<NotFoundResult>(await AskAsync());
        _mediator.VerifyNoOtherCalls();
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-027")]
    public async Task SomebodyElsesToolAndOneThatDoesNotExistAnswerTheSame()
    {
        Assert.IsType<NotFoundResult>(await AskAsync(Guid.NewGuid()));
        _mediator.Verify(m => m.Send(It.IsAny<GetToolApiKeysQuery>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Theory]
    [InlineData(FeatureState.Dark, false, false)]
    [InlineData(FeatureState.Dark, true, false)]
    [InlineData(FeatureState.SemiDark, false, false)]
    [InlineData(FeatureState.SemiDark, true, true)]
    public async Task WhileTheToggleIsOffThereIsNoGuide(FeatureState state, bool isTheOwner, bool gets)
    {
        _state = state;
        if (isTheOwner) SignedInAs(Maintainer);

        Assert.Equal(gets, await AskAsync() is FileContentResult);
    }
}
