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
using ScoreTracker.CommunityTools.Contracts.Queries;
using ScoreTracker.Web.Components.CommunityTools;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class ToolSetupWizardTests : ComponentTestBase
{
    private static readonly Guid ToolId = Guid.Parse("aaaaaaaa-1111-1111-1111-111111111111");
    private static readonly Guid KeyId = Guid.Parse("bbbbbbbb-2222-2222-2222-222222222222");
    private static readonly Guid InviteCode = Guid.Parse("cccccccc-3333-3333-3333-333333333333");

    private readonly Mock<IMediator> _mediator = new();

    public ToolSetupWizardTests()
    {
        Services.AddSingleton(_mediator.Object);
        _mediator.Setup(m => m.Send(It.IsAny<CreateToolCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(ToolId);
        _mediator.Setup(m => m.Send(It.IsAny<CreateToolApiKeyCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new MintedApiKey(KeyId, "piu_scores_live_abc", null));
        _mediator.Setup(m => m.Send(It.IsAny<CreateToolInviteLinkCommand>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(InviteCode);
    }

    private IRenderedComponent<ToolSetupWizard> Render()
    {
        return RenderComponent<ToolSetupWizard>();
    }

    private static IElement PrimaryButton(IRenderedComponent<ToolSetupWizard> page)
    {
        return page.FindAll(".ct-wiz-foot button").Last();
    }

    private static void TypeName(IRenderedComponent<ToolSetupWizard> page, string value)
    {
        Boxes(page).First().Input(value);
    }

    private static IRefreshableElementCollection<IElement> Boxes(
        IRenderedComponent<ToolSetupWizard> page)
    {
        return page.FindAll("input:not([type=radio]):not([type=checkbox])");
    }

    private static void AcceptRules(IRenderedComponent<ToolSetupWizard> page)
    {
        page.FindAll(".ct-rules-agree input[type=checkbox]").First().Change(true);
    }

    private static void RegisterAs(IRenderedComponent<ToolSetupWizard> page, string name)
    {
        AcceptRules(page);
        PrimaryButton(page).Click();
        TypeName(page, name);
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-006")]
    public void TheStepsAreNamedCrumbsAndThereIsNoStepCount()
    {
        var page = Render();

        var crumbs = page.FindAll(".ct-wiz-crumb").Select(c => c.TextContent.Trim()).ToArray();

        Assert.Equal(4, crumbs.Length);
        Assert.Contains(crumbs, c => c.Contains("Register"));
        Assert.Contains(crumbs, c => c.Contains("API Key"));
        Assert.Contains(crumbs, c => c.Contains("Invite Players"));
        Assert.Contains(crumbs, c => c.Contains("Advanced"));
        Assert.DoesNotContain("of 7", page.Markup);
        Assert.DoesNotContain("Step 1", page.Markup);
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-008")]
    public void TheSecondScreenCannotAdvanceWithoutAName()
    {
        var page = Render();
        AcceptRules(page);
        PrimaryButton(page).Click();

        Assert.True(PrimaryButton(page).HasAttribute("disabled"));

        TypeName(page, "Murloc Planner");

        Assert.False(PrimaryButton(page).HasAttribute("disabled"));
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-007")]
    public void TheFirstScreenCannotAdvanceWithoutAcceptingTheRules()
    {
        var page = Render();

        Assert.True(PrimaryButton(page).HasAttribute("disabled"));
        Assert.Contains("Accept the rules above to continue.", page.Markup);

        AcceptRules(page);

        Assert.False(PrimaryButton(page).HasAttribute("disabled"));
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-007")]
    public void TheFirstScreenIsTheRulesAndNothingElse()
    {
        var page = Render();

        Assert.Contains("Rules for Integrated Toolmakers", page.Markup);
        Assert.Empty(Boxes(page));

        AcceptRules(page);
        PrimaryButton(page).Click();

        Assert.DoesNotContain("Rules for Integrated Toolmakers", page.Markup);
        Assert.NotEmpty(Boxes(page));
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-008")]
    public async Task TheSourceTravelsWithRegistration()
    {
        var page = await AtNameScreenAsync();

        var boxes = Boxes(page);
        await boxes[0].InputAsync(new ChangeEventArgs { Value = "Murloc Planner" });
        await boxes[1].ChangeAsync(new ChangeEventArgs { Value = "https://github.com/errlena/planner" });

        await PrimaryButton(page).ClickAsync(new MouseEventArgs());

        _mediator.Verify(m => m.Send(It.Is<CreateToolCommand>(c =>
                c.Name == "Murloc Planner" && c.RepositoryUrl == "https://github.com/errlena/planner"),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    private async Task<IRenderedComponent<ToolSetupWizard>> AtNameScreenAsync()
    {
        var page = Render();
        await page.FindAll(".ct-rules-agree input[type=checkbox]").First()
            .ChangeAsync(new ChangeEventArgs { Value = true });
        await PrimaryButton(page).ClickAsync(new MouseEventArgs());
        return page;
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-008")]
    public async Task AMakerWithNoDiscordIsToldWhereToLinkIt()
    {
        var page = await AtNameScreenAsync();

        Assert.Contains("Not linked", page.Markup);
        Assert.Contains("Before anyone else can connect, you'll need to link your Discord.", page.Markup);
        Assert.DoesNotContain("Your Discord handle", page.Markup);
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-008")]
    public async Task AMakerWithDiscordLinkedSeesTheAccount()
    {
        _mediator.Setup(m => m.Send(It.IsAny<GetMyDiscordLinkQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new DiscordLinkRecord("123456789012345678", "stepmaniac_77"));

        var page = await AtNameScreenAsync();

        Assert.Contains("@stepmaniac_77", page.Markup);
        Assert.Contains("DrMurloc can reach you here if anything goes wrong.", page.Markup);
        Assert.DoesNotContain("Not linked", page.Markup);
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-010")]
    public async Task SavingTheDescriptionKeepsTheSourceLink()
    {
        var page = await AtNameScreenAsync();
        await Boxes(page)[0].InputAsync(new ChangeEventArgs { Value = "Murloc Planner" });
        await Boxes(page)[1].ChangeAsync(new ChangeEventArgs { Value = "https://github.com/errlena/planner" });
        await PrimaryButton(page).ClickAsync(new MouseEventArgs());
        await Boxes(page).First().InputAsync(new ChangeEventArgs { Value = "Production" });
        for (var screen = 0; screen < 4; screen++) await PrimaryButton(page).ClickAsync(new MouseEventArgs());

        await page.FindAll("textarea").First().InputAsync(new ChangeEventArgs { Value = "Plans your sessions." });
        await PrimaryButton(page).ClickAsync(new MouseEventArgs());

        _mediator.Verify(m => m.Send(It.Is<UpdateToolCommand>(c =>
                c.Description == "Plans your sessions."
                && c.RepositoryUrl == "https://github.com/errlena/planner"),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-008")]
    public void NamingCreatesTheToolImmediately()
    {
        var page = Render();
        RegisterAs(page, "Murloc Planner");

        PrimaryButton(page).Click();

        _mediator.Verify(m => m.Send(It.Is<CreateToolCommand>(c => c.Name == "Murloc Planner"),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-009")]
    public void TheExitAppearsOnlyOnceTheKeyExists()
    {
        var page = Render();
        Assert.DoesNotContain("Finish later", page.Markup);

        AcceptRules(page);
        PrimaryButton(page).Click();
        Assert.Contains("You can leave once your key exists.", page.Markup);

        TypeName(page, "Murloc Planner");
        PrimaryButton(page).Click();
        TypeName(page, "Production");
        PrimaryButton(page).Click();

        Assert.Contains("Finish later", page.Markup);
        Assert.DoesNotContain("You can leave once your key exists.", page.Markup);
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-009")]
    public void TheKeyIsShownOnceAndDroppedWhenLeavingThatScreen()
    {
        var page = Render();
        RegisterAs(page, "Murloc Planner");
        PrimaryButton(page).Click();
        TypeName(page, "Production");
        PrimaryButton(page).Click();

        Assert.Contains("piu_scores_live_abc", page.Markup);

        PrimaryButton(page).Click();

        Assert.DoesNotContain("piu_scores_live_abc", page.Markup);
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-010")]
    [Trait("Verifies", "PGSESS-006")]
    public void SessionModeIsOfferedAndSelectableOnTheWebhookScreen()
    {
        var page = AtWebhookScreen();

        Assert.Contains("PIUGame session", page.Markup);

        var radios = page.FindAll("input[type=radio]");
        Assert.Equal(4, radios.Count);
        Assert.All(radios, r => Assert.False(r.HasAttribute("disabled")));
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-010")]
    public void ChoosingNothingSavesNoWebhook()
    {
        var page = AtWebhookScreen();

        PrimaryButton(page).Click();

        _mediator.Verify(m => m.Send(It.IsAny<SetToolWebhookCommand>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-010")]
    public void SkippingTheListingScreenAsksForNothing()
    {
        var page = AtWebhookScreen();
        PrimaryButton(page).Click();

        Assert.Contains("Ask to be listed", page.Markup);
        PrimaryButton(page).Click();

        _mediator.Verify(m => m.Send(It.IsAny<RequestToolListingCommand>(), It.IsAny<CancellationToken>()),
            Times.Never);
        Assert.Contains("You're set up", page.Markup);
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-010")]
    public void ADescriptionAloneDoesNotAskToBeListed()
    {
        var page = AtListingScreen();
        page.FindAll("textarea").First().Input("Plans your sessions.");

        PrimaryButton(page).Click();

        _mediator.Verify(m => m.Send(It.IsAny<RequestToolListingCommand>(), It.IsAny<CancellationToken>()),
            Times.Never);
        _mediator.Verify(m => m.Send(It.Is<UpdateToolCommand>(c => c.Description == "Plans your sessions."),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-010")]
    public void PressingSubmitForApprovalAsks()
    {
        var page = AtListingScreen();
        page.FindAll("textarea").First().Input("Plans your sessions.");

        page.FindAll("button").First(b => b.TextContent.Contains("Submit for approval")).Click();

        _mediator.Verify(m => m.Send(It.IsAny<RequestToolListingCommand>(), It.IsAny<CancellationToken>()),
            Times.Once);
        Assert.Contains("Marked for review", page.Markup);
    }

    [Fact]
    [Trait("Verifies", "CONSOLE-010")]
    public void SubmitForApprovalIsDisabledWithoutADescription()
    {
        var page = AtListingScreen();

        var submit = page.FindAll("button").First(b => b.TextContent.Contains("Submit for approval"));

        Assert.True(submit.HasAttribute("disabled"));
        Assert.Contains("Write a description to enable this.", page.Markup);
    }

    private IRenderedComponent<ToolSetupWizard> AtListingScreen()
    {
        var page = AtWebhookScreen();
        PrimaryButton(page).Click();
        return page;
    }

    private IRenderedComponent<ToolSetupWizard> AtWebhookScreen()
    {
        var page = Render();
        RegisterAs(page, "Murloc Planner");
        PrimaryButton(page).Click();
        TypeName(page, "Production");
        PrimaryButton(page).Click();
        PrimaryButton(page).Click();
        PrimaryButton(page).Click();
        return page;
    }
}
