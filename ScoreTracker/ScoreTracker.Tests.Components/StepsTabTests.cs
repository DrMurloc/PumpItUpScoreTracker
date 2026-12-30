using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Moq;
using ScoreTracker.ChartComments.Contracts;
using ScoreTracker.ChartComments.Contracts.Commands;
using ScoreTracker.ChartComments.Contracts.Queries;
using ScoreTracker.Components;
using ScoreTracker.Domain.Exceptions;
using ScoreTracker.Web.Components;
using Xunit;
using static ScoreTracker.Web.Components.ChartDetailsDialog;

namespace ScoreTracker.Tests.Components;

public sealed class StepsTabTests : ChartTalkTestBase
{
    private const string Script = "./js/chart-details.js";

    [Theory]
    [Trait("Verifies", "STEPS-014")]
    [Trait("Verifies", "DETAILS-008")]
    [InlineData(true, "Full")]
    [InlineData(false, "StepsOnly")]
    public void ItIsTheStepChartWithItsCommentsAndWithMarkersWhereItEarnedThem(bool withMarkers, string visibility)
    {
        HasSteps(withMarkers);

        var dialog = OpenOn(DetailsTab.Steps);

        Assert.Equal(("Steps", visibility), (OpenTab(dialog), dialog.FindComponent<ChartStepsTab>().Instance.Visibility));
        Assert.Single(dialog.FindAll("[data-panel=Steps] [data-testid=sc-panel]"));
    }

    [Fact]
    [Trait("Verifies", "DETAILS-013")]
    public async Task ACommentsTimeOpensTheStepsAtThatSecondAndWithoutStepsIsOnlyALabel()
    {
        Assert.False(Thread(OpenOn(DetailsTab.Comments)).OnStep.HasDelegate);
        HasSteps();
        var script = JSInterop.SetupModule(Script);
        script.Mode = JSRuntimeMode.Loose;
        var dialog = OpenOn(DetailsTab.Comments);

        await dialog.InvokeAsync(() => Thread(dialog).OnStep.InvokeAsync(107.4m));

        Assert.Equal("Steps", OpenTab(dialog));
        dialog.WaitForAssertion(() => Assert.Equal(107.4m, Assert.Single(script.Invocations["goTo"]).Arguments[1]));
        UiSettings.Verify(s => s.SetSetting("ChartDetails__Tab", "Steps", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "DETAILS-013")]
    public async Task OpenInCommentsLeadsToTheCommentInItsAudienceForThatOpening()
    {
        HasSteps();
        var said = Said("Breathe here") with { AnchorAt = 66.2m };
        Says(said);
        SaysAtASecond(said);
        var dialog = OpenOn(DetailsTab.Steps);
        await dialog.InvokeAsync(() => dialog.FindComponent<ScoreTracker.Web.Components.ChartComments.StepChartCommentPanel>().Instance.OnOpenThread.InvokeAsync((said.Id, Crew)));

        Assert.Equal(("Comments", "Step Club", said.Id), (OpenTab(dialog), Thread(dialog).Audience!.Name, Thread(dialog).CameFor));

        dialog.SetParametersAndRender(p => p.Add(d => d.Visible, false));
        dialog.SetParametersAndRender(p => p.Add(d => d.Visible, true).Add(d => d.InitialTab, DetailsTab.Comments));
        Assert.Equal(("Public", null), (Thread(dialog).Audience!.Name, Thread(dialog).CameFor));
    }

    [Theory]
    [InlineData(true, true, "Steps")]
    [InlineData(true, false, "Comments")]
    [InlineData(false, true, "Comments")]
    public async Task AThreadOfAnotherAudienceAsksForAHalfWrittenAnswerFirst(bool isAnother, bool stays, string tab)
    {
        HasSteps();
        var asks = JSInterop.Setup<bool>("PIU.stays", _ => true).SetResult(stays);
        var dialog = OpenOn(DetailsTab.Comments);
        await dialog.InvokeAsync(() => Thread(dialog).OnStep.InvokeAsync(1m));

        await dialog.InvokeAsync(() => Panel(dialog).OnOpenThread.InvokeAsync((Guid.NewGuid(), isAnother ? Crew : CommentAudience.Public)));

        Assert.Equal(tab, OpenTab(dialog));
        Assert.Equal(isAnother ? [".piu-comments"] : [], asks.Invocations.Select(asked => asked.Arguments[1]));
    }

    [Fact]
    [Trait("Verifies", "STEPCMT-011")]
    [Trait("Verifies", "STEPCMT-012")]
    [Trait("Verifies", "STEPCMT-014")]
    public async Task WhatIsRefusedInTheStepsIsSaidInTheDialogAndTheWordsStay()
    {
        HasSteps();
        SaysAtASecond(Said("This quad is a bracket.") with { AnchorAt = 33.455m });
        Mediator.Setup(m => m.Send(It.IsAny<VoteOnCommentCommand>(), It.IsAny<CancellationToken>())).ThrowsAsync(new CommentNotAllowedException("That comment is no longer there."));
        Mediator.Setup(m => m.Send(It.IsAny<PostCommentCommand>(), It.IsAny<CancellationToken>())).ThrowsAsync(new CommentNotAllowedException("You can't comment in this community right now."));
        var dialog = OpenOn(DetailsTab.Steps);

        await dialog.Find("[data-testid=sc-vote]").ClickAsync(new MouseEventArgs());
        Assert.Contains("That comment is no longer there.", Toast());
        await dialog.InvokeAsync(() => Panel(dialog).OnPick(33.455m));
        Assert.Equal("Comment on 0:33…", dialog.Find(".cd-steps textarea").GetAttribute("placeholder"));
        await dialog.Find(".cd-steps textarea").ChangeAsync(new ChangeEventArgs { Value = "Left foot" });
        await dialog.Find(".cd-steps form").SubmitAsync();

        Assert.Equal(("You can't comment in this community right now.", "Left foot"), (Plain(dialog, ".cd-steps [role=alert]"), dialog.Find(".cd-steps textarea").GetAttribute("value")));
        Mediator.Verify(m => m.Send(new PostCommentCommand(NineteenFifty.Id, CommentAudience.Public, "Left foot", 33.455m), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory]
    [Trait("Verifies", "STEPCMT-008")]
    [Trait("Verifies", "STEPCMT-011")]
    [InlineData("Notes", "Note on 0:33…", "Save note", 0, 0)]
    [InlineData("Step Club", "Comment on 0:33…", "Comment", 1, 0)]
    [InlineData("Muted Club", "Comment on 0:33…", "Comment", 0, 1)]
    public async Task WordsStayWhereverTheyWillGoAlsoBehindTheRulesAndWhereTheReaderMayNotPost(string audience, string hint, string sends, int rules, int shut)
    {
        HasSteps();
        var muted = CommentAudience.Community(Guid.NewGuid());
        Audiences(new CommentScopeRecord(CommentAudience.Public, "Public"), new CommentScopeRecord(CommentAudience.Private, "Notes"), new CommentScopeRecord(Crew, "Step Club"), new CommentScopeRecord(muted, "Muted Club", false));
        Mediator.Setup(m => m.Send(It.Is<GetCommentConsentQuery>(q => q.Audience == Crew), It.IsAny<CancellationToken>())).ReturnsAsync(new CommentConsentRecord(true, false));
        var dialog = OpenOn(DetailsTab.Steps);
        await dialog.InvokeAsync(() => Panel(dialog).OnPick(33.455m));
        await dialog.Find(".cd-steps textarea").ChangeAsync(new ChangeEventArgs { Value = "Left foot" });

        await dialog.Find("[data-testid=sc-scope-compose]").ClickAsync(new MouseEventArgs());
        await dialog.Find($"[data-testid='sc-scope-item-{audience}']").ClickAsync(new MouseEventArgs());

        var words = dialog.Find(".cd-steps textarea");
        Assert.Equal((hint, "Left foot", sends), (words.GetAttribute("placeholder"), words.GetAttribute("value"), Plain(dialog, ".cd-steps [data-send]")));
        Assert.Equal((rules, shut), (dialog.FindAll(".cd-steps .piu-commentrules").Count, dialog.FindAll(".cd-steps [data-shut]").Count));
    }
}
