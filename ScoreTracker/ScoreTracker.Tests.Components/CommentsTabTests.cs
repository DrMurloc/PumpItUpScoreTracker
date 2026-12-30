using Bunit;
using MediatR;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Moq;
using ScoreTracker.ChartComments.Contracts;
using ScoreTracker.ChartComments.Contracts.Commands;
using ScoreTracker.ChartComments.Contracts.Queries;
using ScoreTracker.Communities.Contracts.Queries;
using ScoreTracker.Components;
using ScoreTracker.Domain.Exceptions;
using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web.Services;
using Xunit;
using static ScoreTracker.Web.Components.ChartDetailsDialog;

namespace ScoreTracker.Tests.Components;

public sealed class CommentsTabTests : ChartTalkTestBase
{
    [Theory]
    [Trait("Verifies", "COMMENT-004")]
    [Trait("Verifies", "COMMENT-014")]
    [Trait("Verifies", "COMMENT-015")]
    [Trait("Verifies", "COMMENT-018")]
    [Trait("Verifies", "CMOD-001")]
    [Trait("Verifies", "CMOD-005")]
    [Trait("Verifies", "CMOD-014")]
    [Trait("Verifies", "NOTE-004")]
    [Trait("Verifies", "NOTE-005")]
    [InlineData("a visitor", CommentRights.None, CommentRights.None)]
    [InlineData("another player", CommentRights.Like | CommentRights.Report | CommentRights.Answer, CommentRights.Like | CommentRights.Report)]
    [InlineData("its author", CommentRights.Delete | CommentRights.Edit | CommentRights.Answer, CommentRights.Delete | CommentRights.Edit)]
    [InlineData("another player, muted", CommentRights.Like | CommentRights.Report, CommentRights.Like | CommentRights.Report)]
    [InlineData("its author, muted", CommentRights.Delete, CommentRights.Delete)]
    [InlineData("a moderator", CommentRights.Like | CommentRights.Report | CommentRights.Answer | CommentRights.Remove, CommentRights.Like | CommentRights.Report | CommentRights.Remove)]
    [InlineData("a note's owner", CommentRights.Delete | CommentRights.Edit, CommentRights.Delete | CommentRights.Edit)]
    public void EachReaderIsOfferedWhatTheyMayDoAndNoMore(string who, CommentRights onAComment, CommentRights onAnAnswer)
    {
        var (isNote, isMuted) = (who.StartsWith("a note", StringComparison.Ordinal), who.EndsWith("muted", StringComparison.Ordinal));
        if (who == "a visitor") CurrentUser.SetupGet(u => u.IsLoggedIn).Returns(false);
        Audiences(new CommentScopeRecord(CommentAudience.Public, "Public", !isMuted));
        var comment = Said("Left foot first") with { ViewerIsAuthor = isNote || who.StartsWith("its author", StringComparison.Ordinal), ViewerMayModerate = isNote || who == "a moderator" };

        var offered = CommentOffers.To(comment, isNote, false, who != "a visitor", !isMuted);
        Assert.Equal((onAComment, onAnAnswer), (offered, CommentOffers.To(comment, isNote, true, who != "a visitor", !isMuted)));
        if (isNote) return;
        Says(comment with { Replies = [comment with { Id = Guid.NewGuid() }] });

        var shown = Thread(OpenOn(DetailsTab.Comments)).Items.Single();

        Assert.Equal((onAComment, onAnAnswer), (shown.May, shown.Answers.Single().May));
    }

    [Theory]
    [Trait("Verifies", "COMMENT-017")]
    [InlineData(CommentDeletion.ByAuthor, CommentGone.Deleted)]
    [InlineData(CommentDeletion.ByModerator, CommentGone.Removed)]
    [InlineData(CommentDeletion.ByDeletedAccount, CommentGone.WithItsAccount)]
    public void ADeletedCommentHandsOverNoNameNoWordsAndNothingToDo(CommentDeletion deletion, CommentGone gone)
    {
        Says(Said("Taken back") with { Deletion = deletion, ViewerMayModerate = true, Replies = [Said("Still here")] });

        var dialog = OpenOn(DetailsTab.Comments);

        var shown = Thread(dialog).Items.Single();
        Assert.Equal((gone, null, 0, CommentRights.None), (shown.Gone, shown.By, shown.Words.Count, shown.May));
        Assert.DoesNotContain("Taken back", dialog.Markup);
        Assert.Equal("Still here", shown.Answers.Single().Words.Single().Words);
    }

    [Fact]
    [Trait("Verifies", "COMMENT-012")]
    [Trait("Verifies", "CXLATE-008")]
    [Trait("Verifies", "CXLATE-009")]
    public void WhatACommentSaysOfItselfIsHandedOver()
    {
        var translated = Said("Watch https://piu.test/run") with
        {
            Body = [CommentSpan.OfText("Watch "), CommentSpan.OfLink("https://piu.test/run", false), CommentSpan.Break, CommentSpan.OfText("then rest")], AnchorAt = 107.4m, EditedAt = When, ViewerVoted = true,
            Translation = new CommentTranslationRecord("ko", true, "en-US", [CommentSpan.OfText("원문")], ["en-US"], false)
        };
        Says(translated, Said("Mine", Reader.Id) with { Translation = new CommentTranslationRecord(null, false, null, [], [], true) }, Said("Left") with { AuthorName = null });

        var (first, mine, left) = (Thread(OpenOn(DetailsTab.Comments)).Items) switch { [var a, var b, var c] => (a, b, c), _ => throw new InvalidOperationException() };

        Assert.Equal(("PLAYERTWO", "https://piu.test/two.png", null, null), (first.By!.Name, first.By.Picture, first.By.Href, first.By.Country));
        Assert.Equal([new CommentPart("Watch "), new CommentPart("https://piu.test/run") { Href = "https://piu.test/run" }, new CommentPart("\n"), new CommentPart("then rest")], first.Words);
        Assert.Equal((107.4m, 3, true, true, false), (first.Second!.Value, first.Likes, first.IsLiked, first.IsEdited, first.IsQueued));
        Assert.Equal(("원문", "한국어", "ko"), (first.Original!.Words.Single().Words, first.Original.Language, first.Original.Tag));
        Assert.Equal((PlayerMark.You, true, null), (mine.Mark, mine.IsQueued, mine.Original));
        Assert.True(left.By!.HasLeft);
    }

    [Theory]
    [InlineData(CommentDeed.Post)]
    [InlineData(CommentDeed.Answer)]
    [InlineData(CommentDeed.Edit)]
    [InlineData(CommentDeed.Delete)]
    [InlineData(CommentDeed.Remove)]
    [InlineData(CommentDeed.Like)]
    [InlineData(CommentDeed.TakeLikeBack)]
    [InlineData(CommentDeed.Agree)]
    public async Task EveryDeedIsSentAndTheCommentsAreReadAgain(CommentDeed deed)
    {
        var comment = Said("Left foot first");
        Says(comment);
        var dialog = OpenOn(DetailsTab.Comments);
        var thread = Thread(dialog);
        IBaseRequest sent = deed switch
        {
            CommentDeed.Post => new PostCommentCommand(NineteenFifty.Id, CommentAudience.Public, "Words"),
            CommentDeed.Answer => new ReplyToCommentCommand(comment.Id, "Words"),
            CommentDeed.Edit => new EditCommentCommand(comment.Id, "Words"),
            CommentDeed.Delete => new DeleteCommentCommand(comment.Id),
            CommentDeed.Remove => new RemoveCommentCommand(comment.Id),
            CommentDeed.Agree => new AcceptCommentTermsCommand(true),
            _ => new VoteOnCommentCommand(comment.Id, deed == CommentDeed.Like)
        };
        Mediator.Invocations.Clear();

        await dialog.InvokeAsync(() => thread.OnAct.InvokeAsync(new CommentAct(deed) { To = thread.Items[0], Text = "Words", Needs = CommentNeeds.Rules | CommentNeeds.Private }));

        Assert.Equal(sent, Mediator.Invocations[0].Arguments[0]);
        Mediator.Verify(m => m.Send(new GetChartCommentsQuery(NineteenFifty.Id, CommentAudience.Public, CommentSort.Top, 20, "en-US", null), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory]
    [Trait("Verifies", "CMOD-001")]
    [InlineData(false, "en-US")]
    [InlineData(true, null)]
    public async Task AReportNamesTheTranslationThatWasReadAndLeavesTheThreadAlone(bool readTheOriginal, string? locale)
    {
        var comment = Said("Translated") with { Translation = new CommentTranslationRecord("ko", true, "en-US", [CommentSpan.OfText("원문")], ["en-US"], false) };
        Says(comment);
        var dialog = OpenOn(DetailsTab.Comments);
        var thread = Thread(dialog);
        Assert.Equal(["Spam or advertising", "Off topic", "Wrong information", "Hate or discrimination", "Threats or harassment", "I just want attention. Hi."], thread.Reasons.Select(reason => reason.Words));

        await dialog.InvokeAsync(() => thread.OnAct.InvokeAsync(new CommentAct(CommentDeed.Report) { To = thread.Items[0], Reason = thread.Reasons[3].Value, ReadTheOriginal = readTheOriginal }));

        Mediator.Verify(m => m.Send(new ReportCommentCommand(comment.Id, CommentReportReason.HateOrDiscrimination, locale), It.IsAny<CancellationToken>()), Times.Once);
        Mediator.Verify(m => m.Send(It.IsAny<GetChartCommentsQuery>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "COMMENT-020")]
    public async Task SomebodyWhoLeftTheCommunityMeanwhileIsToldUnderTheirWords()
    {
        Mediator.Setup(m => m.Send(It.IsAny<PostCommentCommand>(), It.IsAny<CancellationToken>())).ThrowsAsync(new CommentNotAllowedException("You are not a member of that community."));
        var dialog = OpenOn(DetailsTab.Comments);

        await WriteAsync(dialog, "Friday then");

        Assert.Equal(("You are not a member of that community.", "Friday then"), (Plain(dialog, ".room [role=alert]"), dialog.Find(".room textarea").GetAttribute("value")));
    }

    [Fact]
    public async Task ACommentThatWasKeptIsNeverSaidToBeLostAlsoWhenReadingAgainFails()
    {
        var dialog = OpenOn(DetailsTab.Comments);
        Fails<GetChartCommentsQuery, CommentPageRecord>();

        await WriteAsync(dialog, "Friday then");

        Assert.Equal((0, ""), (dialog.FindAll(".room [role=alert]").Count, dialog.Find(".room textarea").GetAttribute("value")));
        Assert.Contains("Something went wrong.", Plain(dialog, ".cd-talk > .piu-notice"));
        Says(Said("Friday then", Reader.Id));
        await dialog.Find(".cd-talk > .piu-notice button").ClickAsync(new MouseEventArgs());
        Assert.Equal((0, 1), (dialog.FindAll(".cd-talk > .piu-notice").Count, Thread(dialog).Items.Count));
    }

    [Fact]
    [Trait("Verifies", "COMMENT-010")]
    public async Task NobodyCanWriteBeforeItIsKnownWhatTheyHaveToAgreeToAlsoWhenThatFails()
    {
        Fails<GetCommentConsentQuery, CommentConsentRecord>();
        var dialog = OpenOn(DetailsTab.Comments);
        Assert.Single(dialog.FindAll(".piu-thread[inert]"));

        Mediator.Setup(m => m.Send(It.IsAny<GetCommentConsentQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(new CommentConsentRecord(true, false));
        await dialog.Find(".cd-talk > .piu-notice button").ClickAsync(new MouseEventArgs());

        Assert.Equal((0, CommentNeeds.Rules), (dialog.FindAll(".piu-thread[inert]").Count, Thread(dialog).Needs));
    }

    [Theory]
    [Trait("Verifies", "COMMENT-010")]
    [Trait("Verifies", "COMMENT-011")]
    [Trait("Verifies", "NOTE-003")]
    [InlineData("Public", CommentNeeds.Rules | CommentNeeds.Private)]
    [InlineData("Step Club", CommentNeeds.Rules)]
    [InlineData("Notes", CommentNeeds.None)]
    public async Task WhatHasToBeAgreedToFirstDependsOnWhoWillReadIt(string audience, CommentNeeds needs)
    {
        Mediator.Setup(m => m.Send(It.IsAny<GetCommentConsentQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(new CommentConsentRecord(true, true));
        var dialog = OpenOn(DetailsTab.Comments);

        await TurnToAsync(dialog, audience);

        Assert.Equal(needs, Thread(dialog).Needs);
    }

    [Fact]
    [Trait("Verifies", "COMMENT-011")]
    public async Task APrivateProfileIsAskedBeforeItIsKnownWhetherItAgreedAndWordsOfOneAudienceNeverStandUnderAnother()
    {
        CurrentUser.SetupGet(u => u.User).Returns(new User(Reader.Id, Reader.Name, false, null, Reader.ProfileImage, null));
        Mediator.Setup(m => m.Send(It.Is<GetChartCommentsQuery>(q => q.Audience == Crew), It.IsAny<CancellationToken>())).ReturnsAsync(new CommentPageRecord([Said("Crew only")], 1, false));
        var dialog = Open(more: p => p.Add(d => d.InitialTab, DetailsTab.Comments).Add(d => d.InitialCommentAudience, Crew));
        var late = new TaskCompletionSource<CommentPageRecord>();
        Mediator.Setup(m => m.Send(It.Is<GetChartCommentsQuery>(q => q.Audience.IsPublic), It.IsAny<CancellationToken>())).Returns(late.Task);

        var turning = TurnToAsync(dialog, "Public");

        dialog.WaitForAssertion(() => Assert.Equal((CommentNeeds.Private, Load.Replacing), (Thread(dialog).Needs, Thread(dialog).Load)));
        var back = TurnToAsync(dialog, "Step Club");
        await dialog.InvokeAsync(() => late.SetResult(new CommentPageRecord([Said("For everyone")], 1, false)));
        await Task.WhenAll(turning, back);
        Assert.Equal(("Step Club", "Crew only"), (Thread(dialog).Audience!.Name, Thread(dialog).Items.Single().Words.Single().Words));
    }

    [Theory]
    [Trait("Verifies", "COMMENT-002")]
    [Trait("Verifies", "COMMENT-003")]
    [InlineData(true, "Public|Notes|Step Club")]
    [InlineData(false, "")]
    public void WhoItIsForIsWhereTheReaderMayRead(bool isSignedIn, string names)
    {
        CurrentUser.SetupGet(u => u.IsLoggedIn).Returns(isSignedIn);
        if (!isSignedIn) Audiences();

        var thread = Thread(OpenOn(DetailsTab.Comments));

        Assert.Equal(names, string.Join('|', thread.Audiences.Select(audience => audience.Name)));
        Assert.Equal((isSignedIn, isSignedIn ? "PLAYERONE" : null), (thread.Audiences.Any(audience => audience.IsNotes), thread.You?.Name));
    }

    [Fact]
    [Trait("Verifies", "COMMENT-006")]
    [Trait("Verifies", "CXLATE-010")]
    public async Task TheOrderAndTheLanguageAreThereWhereTheyMeanSomethingAndTheLanguageIsRemembered()
    {
        Assert.Null(Thread(OpenOn(DetailsTab.Comments)).Order);
        Mediator.Setup(m => m.Send(It.IsAny<GetChartCommentsQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(new CommentPageRecord([Said("One"), Said("Two")], 2, false, true));
        var dialog = OpenOn(DetailsTab.Comments);
        Assert.Equal((CommentOrder.Top, 5), (Thread(dialog).Order!.Value, Thread(dialog).Languages.Count));

        await dialog.InvokeAsync(() => Thread(dialog).ReadInChanged.InvokeAsync("ko-KR"));
        UiSettings.Verify(s => s.SetSetting("Comments__ReadIn", "ko-KR", It.IsAny<CancellationToken>()), Times.Once);
        Mediator.Verify(m => m.Send(It.Is<GetChartCommentsQuery>(q => q.PreferredLocale == "ko-KR"), It.IsAny<CancellationToken>()), Times.Once);

        await TurnToAsync(dialog, "Notes");
        Assert.Equal((null, 0), (Thread(dialog).Order, Thread(dialog).Languages.Count));
        await TurnToAsync(dialog, "Public");
        Assert.Equal(CommentOrder.Newest, Thread(dialog).Order);
    }

    [Theory]
    [Trait("Verifies", "DETAILS-010")]
    [Trait("Verifies", "CMOD-012")]
    [Trait("Verifies", "COMMENT-002")]
    [Trait("Verifies", "COMMENT-007")]
    [InlineData(true)]
    [InlineData(false)]
    public void AReportedCommentOpensInItsAudienceWhichTheMaintainerMayOnlyRead(bool isAMember)
    {
        SignIn();
        if (!isAMember) Audiences(new CommentScopeRecord(CommentAudience.Public, "Public"), new CommentScopeRecord(CommentAudience.Private, "Notes"));
        Mediator.Setup(m => m.Send(It.IsAny<GetCommunityNamesQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(new Dictionary<Guid, Name> { [Crew.CommunityId!.Value] = "Step Club" });
        var reported = Said("Hostile words");
        Says(reported);

        var dialog = Open(more: p => p.Add(d => d.InitialTab, DetailsTab.Comments).Add(d => d.FocusCommentId, reported.Id).Add(d => d.InitialCommentAudience, Crew));

        var thread = Thread(dialog);
        Assert.Equal(("Comments", "Step Club", isAMember, reported.Id), (OpenTab(dialog), thread.Audience!.Name, thread.Audience.MayPost, thread.CameFor));
        Mediator.Verify(m => m.Send(It.Is<GetChartCommentsQuery>(q => q.Audience == Crew && q.TakeRoots == 500), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public void PublicAndNotesAreNamedByTheSiteAndACommunityByItself()
    {
        Audiences(new CommentScopeRecord(CommentAudience.Public, "Everybody"), new CommentScopeRecord(CommentAudience.Private, "Yours"), new CommentScopeRecord(Crew, "Step Club"));

        Assert.Equal(["Public", "Notes", "Step Club"], Thread(OpenOn(DetailsTab.Comments)).Audiences.Select(audience => audience.Name));
    }

    private static Task TurnToAsync(IRenderedFragment dialog, string name) => dialog.InvokeAsync(() => Thread(dialog).AudienceChanged.InvokeAsync(Thread(dialog).Audiences.Single(audience => audience.Name == name)));

    private static async Task WriteAsync(IRenderedFragment dialog, string words)
    {
        await dialog.Find(".room textarea").ChangeAsync(new ChangeEventArgs { Value = words });
        await dialog.Find(".room form").SubmitAsync();
    }
}
