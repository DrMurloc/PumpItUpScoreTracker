using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Threading;
using Bunit;
using MediatR;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using Moq;
using MudBlazor;
using MudBlazor.Services;
using ScoreTracker.ChartComments.Contracts;
using ScoreTracker.ChartComments.Contracts.Commands;
using ScoreTracker.ChartComments.Contracts.Queries;
using ScoreTracker.Communities.Contracts.Queries;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web;
using ScoreTracker.Web.Components.ChartComments;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class ChartCommentsTabTests : TestContext
{
    private static readonly Guid Chart = Guid.Parse("cccccccc-0000-0000-0000-00000000000c");
    private static readonly Guid Club = Guid.Parse("aaaaaaaa-0000-0000-0000-00000000000a");

    private readonly Mock<ICurrentUserAccessor> _currentUser = new();
    private readonly Mock<IMediator> _mediator = new();

    private readonly User _viewer = new(Guid.NewGuid(), Name.From("ERRLENA"), true, null,
        new Uri("https://example.com/a.png"), Name.From("US"));

    public ChartCommentsTabTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddMudServices(o => o.PopoverOptions.CheckForPopoverProvider = false);
        Services.AddSingleton(_mediator.Object);
        Services.AddSingleton(_currentUser.Object);
        Services.AddSingleton<IStringLocalizer<App>>(new PassThroughLocalizer());
        Services.AddSingleton(Mock.Of<ScoreTracker.Web.Services.Contracts.IUiSettingsAccessor>());

        _currentUser.Setup(u => u.IsLoggedIn).Returns(true);
        _currentUser.SetupGet(u => u.User).Returns(() => _viewer);
        Scopes(new CommentScopeRecord(CommentAudience.Public, Name.From("Public")),
            new CommentScopeRecord(CommentAudience.Private, Name.From("Notes")),
            new CommentScopeRecord(CommentAudience.Community(Club), Name.From("Murloc Lab")));
        Consent(false, false);
        Page();
    }

    private void Scopes(params CommentScopeRecord[] scopes)
    {
        _mediator.Setup(m => m.Send(It.IsAny<GetMyCommentScopesQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(scopes);
    }

    private void Consent(bool needsTerms, bool needsIdentity)
    {
        _mediator.Setup(m => m.Send(It.IsAny<GetCommentConsentQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CommentConsentRecord(needsTerms, needsIdentity));
    }

    private void Page(params CommentRecord[] roots)
    {
        _mediator.Setup(m => m.Send(It.IsAny<GetChartCommentsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CommentPageRecord(roots, roots.Length, false));
    }

    private static CommentRecord Comment(string text, bool isAuthor = false, bool mayModerate = false,
        bool untrustedLink = false, CommentDeletion? deletion = null, params CommentRecord[] replies)
    {
        var body = untrustedLink
            ? new[] { CommentSpan.OfLink("https://stepcharts.example.net/x", false) }
            : new[] { CommentSpan.OfText(text) };

        return new CommentRecord(Guid.NewGuid(), Chart, isAuthor ? Guid.NewGuid() : Guid.NewGuid(),
            Name.From("TUSA"), Name.From("KR"), new Uri("https://example.com/t.png"),
            deletion == null ? body : Array.Empty<CommentSpan>(), 3, false, isAuthor, mayModerate,
            DateTimeOffset.UtcNow.AddDays(-1), null, deletion, replies);
    }

    private IRenderedComponent<ChartCommentsTab> Render()
    {
        return RenderComponent<ChartCommentsTab>(p => p.Add(c => c.ChartId, Chart).Add(c => c.Active, true));
    }

    [Fact]
    [Trait("Verifies", "COMMENT-003")]
    public void TheRailIsTheAudiencePicker()
    {
        var chips = Render().FindAll(".cld-chip");

        Assert.Equal(new[] { "Public", "Notes", "Murloc Lab" }, chips.Select(c => c.TextContent.Trim()));
    }

    [Fact]
    [Trait("Verifies", "NOTE-004")]
    public async Task TheNotesScopeDropsTheAvatarAndEveryConversationControl()
    {
        Page(Comment("left foot leads the drill"), Comment("bpm ramps at 1:40"));
        var page = Render();

        await page.Find("[data-testid='cmt-scope-Notes']").ClickAsync(new MouseEventArgs());

        Assert.Equal(2, page.FindAll(".cmt-note").Count);
        Assert.Empty(page.FindAll(".cmt-note .cmt-avatar"));
        Assert.Empty(page.FindAll(".cmt-foot"));
        Assert.Empty(page.FindAll("[data-testid='cmt-sort']"));
    }

    [Fact]
    [Trait("Verifies", "NOTE-002")]
    public async Task ANoteComposerPromisesPrivacyRatherThanNamingYou()
    {
        var page = Render();

        await page.Find("[data-testid='cmt-scope-Notes']").ClickAsync(new MouseEventArgs());
        page.Find(".cmt-line").Focus();

        Assert.Contains("Only you can see this", page.Markup);
        Assert.DoesNotContain("Posting to", page.Markup);
    }

    [Fact]
    [Trait("Verifies", "NOTE-002")]
    public async Task ANoteComposerDropsTheAvatarColumnAndNotJustTheAvatar()
    {
        var page = Render();

        await page.Find("[data-testid='cmt-scope-Notes']").ClickAsync(new MouseEventArgs());

        var composer = page.Find(".cmt-compose");
        Assert.Contains("cmt-compose-bare", composer.ClassName);
        Assert.Empty(composer.QuerySelectorAll(".cmt-avatar"));
    }

    [Fact]
    [Trait("Verifies", "COMMENT-008")]
    public void ThePublicComposerKeepsItsAvatarColumn()
    {
        var composer = Render().Find(".cmt-compose");

        Assert.DoesNotContain("cmt-compose-bare", composer.ClassName);
        Assert.NotEmpty(composer.QuerySelectorAll(".cmt-avatar"));
    }

    [Fact]
    [Trait("Verifies", "COMMENT-008")]
    public void ThePublicComposerSaysWhereItIsGoingAndUnderWhoseName()
    {
        var page = Render();

        page.Find(".cmt-line").Focus();

        Assert.Contains("Posting to Public as ERRLENA", page.Markup);
    }

    [Fact]
    [Trait("Verifies", "CMOD-001")]
    [Trait("Verifies", "COMMENT-018")]
    public void SomebodyElsesCommentCarriesReportAndOnlyReport()
    {
        Page(Comment("not mine"));
        var page = Render();

        Assert.NotEmpty(page.FindAll(".cmt-foot .cmt-act"));
        Assert.Empty(page.FindAll("[data-testid^='own-']"));
        Assert.Single(page.FindAll("[data-testid^='other-']"));
        Assert.DoesNotContain(page.FindComponents<MudMenu>(),
            m => m.Instance.Icon == Icons.Material.Filled.Shield);
    }

    [Fact]
    [Trait("Verifies", "CMOD-001")]
    public async Task ReportingAsksInPlaceAndSendsTheReasonPicked()
    {
        var theirs = Comment("hostile words");
        Page(theirs);
        var page = Render();

        var row = page.FindComponent<CommentRow>();
        await page.InvokeAsync(() => row.Instance.OnReport.InvokeAsync(theirs));

        page.Find($"[data-testid='report-{theirs.Id}']");
        Assert.Contains("hostile words", page.Markup);
        Assert.True(page.Find($"[data-testid='report-go-{theirs.Id}']").HasAttribute("disabled"));

        await page.Find($"[data-testid='report-reason-{theirs.Id}-HateOrDiscrimination']")
            .ChangeAsync(new ChangeEventArgs());
        await page.Find($"[data-testid='report-go-{theirs.Id}']").ClickAsync(new MouseEventArgs());

        _mediator.Verify(m => m.Send(It.Is<ReportCommentCommand>(c =>
                c.CommentId == theirs.Id && c.Reason == CommentReportReason.HateOrDiscrimination),
            It.IsAny<CancellationToken>()), Times.Once);
        Assert.Empty(page.FindAll($"[data-testid='report-{theirs.Id}']"));
    }

    [Fact]
    [Trait("Verifies", "CMOD-014")]
    [Trait("Verifies", "COMMENT-014")]
    [Trait("Verifies", "COMMENT-015")]
    public async Task AScopeYouCannotPostToAlsoHidesReplyAndEdit()
    {
        Scopes(new CommentScopeRecord(CommentAudience.Public, Name.From("Public"), false),
            new CommentScopeRecord(CommentAudience.Private, Name.From("Notes")));
        var mine = Comment("my old words", isAuthor: true);
        var theirs = Comment("their words");
        Page(mine, theirs);
        var page = Render();

        Assert.Empty(page.FindAll($"[data-testid='reply-{theirs.Id}']"));
        var ownMenu = page.FindComponents<MudMenu>()
            .First(m => m.Instance.Icon == Icons.Material.Filled.MoreHoriz &&
                        m.Markup.Contains($"own-{mine.Id}"));
        await page.InvokeAsync(() => ownMenu.Find("button").ClickAsync(new MouseEventArgs()));
        Assert.DoesNotContain("Edit", ownMenu.Markup);
        Assert.False(page.Find($"[data-testid='vote-{theirs.Id}']").HasAttribute("disabled"));
    }

    [Fact]
    [Trait("Verifies", "CMOD-012")]
    [Trait("Verifies", "COMMENT-003")]
    [Trait("Verifies", "COMMENT-007")]
    public async Task TheModerationHandoffOpensStandingInTheRightScopeWithAFocusSizedPage()
    {
        var page = RenderComponent<ChartCommentsTab>(p => p
            .Add(c => c.ChartId, Chart)
            .Add(c => c.Active, true)
            .Add(c => c.FocusCommentId, Guid.NewGuid())
            .Add(c => c.InitialAudience, CommentAudience.Community(Club)));

        page.WaitForAssertion(() => _mediator.Verify(m => m.Send(It.Is<GetChartCommentsQuery>(q =>
                q.Audience == CommentAudience.Community(Club) && q.TakeRoots == 500),
            It.IsAny<CancellationToken>()), Times.Once));
    }

    [Fact]
    public async Task APublicHandoffReAimsATabStandingInNotes()
    {
        var page = Render();
        await page.Find("[data-testid='cmt-scope-Notes']").ClickAsync(new MouseEventArgs());
        Assert.Contains("cld-chip-on", page.Find("[data-testid='cmt-scope-Notes']").ClassName);

        page.SetParametersAndRender(p => p
            .Add(c => c.InitialAudience, CommentAudience.Public)
            .Add(c => c.FocusCommentId, Guid.NewGuid())
            .Add(c => c.FocusRequest, 1));

        page.WaitForAssertion(() =>
            Assert.Contains("cld-chip-on", page.Find("[data-testid='cmt-scope-Public']").ClassName));
    }

    [Fact]
    public async Task TheSameScopeHandedOverAgainReAimsTheTab()
    {
        var page = RenderComponent<ChartCommentsTab>(p => p
            .Add(c => c.ChartId, Chart)
            .Add(c => c.Active, true)
            .Add(c => c.FocusCommentId, Guid.NewGuid())
            .Add(c => c.InitialAudience, CommentAudience.Community(Club))
            .Add(c => c.FocusRequest, 1));
        page.WaitForAssertion(() =>
            Assert.Contains("cld-chip-on", page.Find("[data-testid='cmt-scope-Murloc Lab']").ClassName));
        await page.Find("[data-testid='cmt-scope-Public']").ClickAsync(new MouseEventArgs());
        Assert.Contains("cld-chip-on", page.Find("[data-testid='cmt-scope-Public']").ClassName);

        page.SetParametersAndRender(p => p.Add(c => c.FocusRequest, 2));

        page.WaitForAssertion(() =>
            Assert.Contains("cld-chip-on", page.Find("[data-testid='cmt-scope-Murloc Lab']").ClassName));
    }

    [Fact]
    [Trait("Verifies", "CMOD-012")]
    [Trait("Verifies", "COMMENT-002")]
    [Trait("Verifies", "COMMENT-003")]
    public void TheSiteAdminHandedAForeignClubGetsAReadOnlyModeratorChip()
    {
        var admin = new User(Guid.Parse("E38954C4-B1B1-418A-93F6-C4B25C98B713"), Name.From("DrMurloc"),
            true, null, new Uri("https://example.com/d.png"), Name.From("US"));
        _currentUser.SetupGet(u => u.User).Returns(admin);
        var foreignClub = Guid.NewGuid();
        Scopes(new CommentScopeRecord(CommentAudience.Public, Name.From("Public")),
            new CommentScopeRecord(CommentAudience.Private, Name.From("Notes")));
        _mediator.Setup(m => m.Send(It.IsAny<GetCommunityNamesQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, Name> { [foreignClub] = Name.From("Their Club") });

        var page = RenderComponent<ChartCommentsTab>(p => p
            .Add(c => c.ChartId, Chart)
            .Add(c => c.Active, true)
            .Add(c => c.InitialAudience, CommentAudience.Community(foreignClub)));

        var chips = page.FindAll(".cld-chip").Select(c => c.TextContent.Trim()).ToArray();
        Assert.Equal(new[] { "Public", "Notes", "Their Club" }, chips);
        Assert.Contains("cld-chip-on", page.Find("[data-testid='cmt-scope-Their Club']").ClassName);
        page.Find("[data-testid='cmt-cannot-post']");
    }

    [Fact]
    [Trait("Verifies", "COMMENT-002")]
    public void AnOrdinaryReaderHandedAForeignClubGetsNoExtraChip()
    {
        var foreignClub = Guid.NewGuid();
        Scopes(new CommentScopeRecord(CommentAudience.Public, Name.From("Public")),
            new CommentScopeRecord(CommentAudience.Private, Name.From("Notes")));

        var page = RenderComponent<ChartCommentsTab>(p => p
            .Add(c => c.ChartId, Chart)
            .Add(c => c.Active, true)
            .Add(c => c.InitialAudience, CommentAudience.Community(foreignClub)));

        Assert.Equal(new[] { "Public", "Notes" },
            page.FindAll(".cld-chip").Select(c => c.TextContent.Trim()).ToArray());
        _mediator.Verify(m => m.Send(It.IsAny<GetCommunityNamesQuery>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    [Trait("Verifies", "CMOD-014")]
    [Trait("Verifies", "COMMENT-002")]
    [Trait("Verifies", "COMMENT-010")]
    public async Task AScopeYouCannotPostToGetsASentenceInsteadOfAComposer()
    {
        Scopes(new CommentScopeRecord(CommentAudience.Public, Name.From("Public")),
            new CommentScopeRecord(CommentAudience.Private, Name.From("Notes")),
            new CommentScopeRecord(CommentAudience.Community(Club), Name.From("Murloc Lab"), false));
        Consent(true, false);
        var page = Render();

        await page.Find("[data-testid='cmt-scope-Murloc Lab']").ClickAsync(new MouseEventArgs());

        page.Find("[data-testid='cmt-cannot-post']");
        Assert.Empty(page.FindAll("[data-testid='cmt-root-composer']"));
        Assert.Empty(page.FindAll(".cmt-rules"));

        await page.Find("[data-testid='cmt-scope-Public']").ClickAsync(new MouseEventArgs());
        Assert.Empty(page.FindAll("[data-testid='cmt-cannot-post']"));
        Assert.NotEmpty(page.FindAll(".cmt-rules"));
    }

    [Fact]
    [Trait("Verifies", "CMOD-005")]
    [Trait("Verifies", "COMMENT-018")]
    public void TheShieldRendersOnlyWhenTheRecordSaysSo()
    {
        Page(Comment("moderatable", mayModerate: true), Comment("not moderatable"));
        var page = Render();

        var shields = page.FindComponents<MudMenu>()
            .Where(m => m.Instance.Icon == Icons.Material.Filled.Shield)
            .ToArray();

        Assert.Single(shields);
    }

    [Fact]
    [Trait("Verifies", "COMMENT-004")]
    [Trait("Verifies", "COMMENT-018")]
    public void ASignedOutReaderIsOfferedNoActionOnAnybodysComment()
    {
        _currentUser.Setup(u => u.IsLoggedIn).Returns(false);
        Page(Comment("public and readable"));

        var page = Render();

        Assert.All(page.FindAll(".cmt-foot button"), b => Assert.True(b.HasAttribute("disabled")));
        Assert.Empty(page.FindAll("[data-testid^='own-']"));
        Assert.Empty(page.FindComponents<MudMenu>());
    }

    [Fact]
    [Trait("Verifies", "CMOD-005")]
    [Trait("Verifies", "NOTE-005")]
    public void ANoteRowOffersNoModerationEvenWhenTheRecordIsWrong()
    {
        Page(Comment("left foot", mayModerate: true));
        var page = Render();

        page.Find("[data-testid='cmt-scope-Notes']");
        var notes = RenderComponent<CommentRow>(p => p
            .Add(c => c.Comment, Comment("left foot", mayModerate: true))
            .Add(c => c.IsNote, true)
            .Add(c => c.CanInteract, true));

        Assert.DoesNotContain(notes.FindComponents<MudMenu>(),
            m => m.Instance.Icon == Icons.Material.Filled.Shield);
    }

    [Fact]
    [Trait("Verifies", "CMOD-005")]
    public async Task RemovalAsksBeforeItSendsAnything()
    {
        var theirs = Comment("someone else's words", mayModerate: true);
        Page(theirs);
        var page = Render();

        var row = page.FindComponent<CommentRow>();
        await page.InvokeAsync(() => row.Instance.OnRemove.InvokeAsync(theirs));

        page.Find($"[data-testid='confirm-{theirs.Id}']");
        Assert.Contains("someone else's words", page.Markup);
        _mediator.Verify(m => m.Send(It.IsAny<RemoveCommentCommand>(), It.IsAny<CancellationToken>()),
            Times.Never);

        await page.Find($"[data-testid='confirm-go-{theirs.Id}']").ClickAsync(new MouseEventArgs());

        _mediator.Verify(m => m.Send(It.Is<RemoveCommentCommand>(c => c.CommentId == theirs.Id),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "CMOD-005")]
    public async Task CancellingAConfirmSendsNothing()
    {
        var theirs = Comment("someone else's words", mayModerate: true);
        Page(theirs);
        var page = Render();

        var row = page.FindComponent<CommentRow>();
        await page.InvokeAsync(() => row.Instance.OnRemove.InvokeAsync(theirs));
        await page.InvokeAsync(() => page.FindComponent<CommentRow>().Instance.OnCancelConfirm.InvokeAsync());

        Assert.Empty(page.FindAll($"[data-testid='confirm-{theirs.Id}']"));
        _mediator.Verify(m => m.Send(It.IsAny<RemoveCommentCommand>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    [Trait("Verifies", "COMMENT-016")]
    public async Task DeletingYourOwnAsksTheSameWay()
    {
        var mine = Comment("mine", isAuthor: true);
        Page(mine);
        var page = Render();

        var row = page.FindComponent<CommentRow>();
        await page.InvokeAsync(() => row.Instance.OnDelete.InvokeAsync(mine));

        page.Find($"[data-testid='confirm-{mine.Id}']");
        _mediator.Verify(m => m.Send(It.IsAny<DeleteCommentCommand>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    [Trait("Verifies", "COMMENT-004")]
    public void ASignedOutReaderStillReadsButGetsNoComposer()
    {
        _currentUser.Setup(u => u.IsLoggedIn).Returns(false);
        Page(Comment("public and readable"));

        var page = Render();

        Assert.Contains("public and readable", page.Markup);
        Assert.Empty(page.FindAll(".cmt-line"));
    }

    [Fact]
    [Trait("Verifies", "COMMENT-010")]
    public void TheRulesCardTakesTheComposersPlaceUntilItIsAccepted()
    {
        Consent(true, false);

        var page = Render();

        Assert.Contains("DrMurloc's Rules for Comments", page.Markup);
        Assert.Empty(page.FindAll(".cmt-line"));
    }

    [Fact]
    [Trait("Verifies", "COMMENT-010")]
    [Trait("Verifies", "COMMENT-011")]
    public async Task ReplyAsksForWhatIsOwedFirstAndThenTakesTheWords()
    {
        Consent(true, true);
        Page(Comment("the drill at 2:01"));
        _mediator.Setup(m => m.Send(It.IsAny<AcceptCommentTermsCommand>(), It.IsAny<CancellationToken>()))
            .Callback(() => Consent(false, false)).Returns(Task.CompletedTask);
        var page = Render();

        await page.Find("[data-testid^='reply-']").ClickAsync(new MouseEventArgs());

        Assert.Equal(2, page.FindComponents<CommentRulesCard>().Count);
        Assert.Empty(page.FindAll("[data-testid='cmt-reply-composer']"));

        var asked = page.FindComponents<CommentRulesCard>()[1];
        foreach (var owed in asked.FindComponents<MudCheckBox<bool>>())
            await page.InvokeAsync(() => owed.Instance.ValueChanged.InvokeAsync(true));
        await asked.Find("[data-testid='cmt-rules-continue']").ClickAsync(new MouseEventArgs());

        Assert.Empty(page.FindComponents<CommentRulesCard>());
        Assert.Single(page.FindAll("[data-testid='cmt-reply-composer']"));
        _mediator.Verify(m => m.Send(new AcceptCommentTermsCommand(true), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "STEPCMT-015")]
    public void EveryHandoverReadsTheThreadAgainSoAJustWrittenCommentIsThere()
    {
        var page = RenderComponent<ChartCommentsTab>(p => p.Add(c => c.ChartId, Chart).Add(c => c.Active, true)
            .Add(c => c.FocusCommentId, Guid.NewGuid()).Add(c => c.InitialAudience, CommentAudience.Public).Add(c => c.FocusRequest, 1));
        var written = Comment("just now, from the steps");
        Page(written);

        page.SetParametersAndRender(p => p.Add(c => c.FocusCommentId, written.Id).Add(c => c.FocusRequest, 2));

        Assert.Single(page.FindAll($"#comment-{written.Id}.cmt-focused"));
        _mediator.Verify(m => m.Send(It.IsAny<GetChartCommentsQuery>(), It.IsAny<CancellationToken>()), Times.Exactly(2));
    }

    [Fact]
    [Trait("Verifies", "CLINK-007")]
    public async Task AnUnknownHostIsWarnedAboutBeforeItIsOpened()
    {
        Page(Comment("look here", untrustedLink: true));
        var page = Render();

        Assert.Empty(page.FindAll("[data-testid='cmt-interstitial']"));

        await page.Find(".cmt-link-untrusted").ClickAsync(new MouseEventArgs());

        var interstitial = page.Find("[data-testid='cmt-interstitial']");
        Assert.Contains("stepcharts.example.net", interstitial.TextContent);
    }

    [Fact]
    [Trait("Verifies", "COMMENT-015")]
    public async Task EditOpensAComposerHoldingTheWordsAsTheyStand()
    {
        _mediator.Setup(m => m.Send(It.IsAny<GetMyCommentTextQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync("the drill at 2:01");
        var mine = Comment("the drill at 2:01", isAuthor: true);
        Page(mine);
        var page = Render();

        var row = page.FindComponent<CommentRow>();
        await page.InvokeAsync(() => row.Instance.OnEdit.InvokeAsync(mine));

        var composer = page.Find("[data-testid='cmt-edit-composer']");
        Assert.Equal("the drill at 2:01", composer.GetAttribute("value"));
    }

    [Fact]
    [Trait("Verifies", "COMMENT-007")]
    public void AFocusedCommentIsMarkedRatherThanScrolledTo()
    {
        var comment = Comment("the reported one");
        Page(comment);

        var page = RenderComponent<ChartCommentsTab>(p => p
            .Add(c => c.ChartId, Chart).Add(c => c.Active, true)
            .Add(c => c.FocusCommentId, comment.Id));

        Assert.Single(page.FindAll(".cmt-focused"));
    }

    [Fact]
    [Trait("Verifies", "COMMENT-017")]
    public void AStubKeepsTheThreadsShapeAndSaysWhoTookItDown()
    {
        Page(Comment("gone", deletion: CommentDeletion.ByModerator, replies: Comment("still here")));

        var page = Render();

        Assert.Contains("Removed by a moderator", page.Markup);
        Assert.Contains("still here", page.Markup);
    }

    [Fact]
    [Trait("Verifies", "COMMENT-017")]
    public void ATombstonedRootSaysTheAccountIsGoneRatherThanNamingAnybody()
    {
        Page(Comment("gone", deletion: CommentDeletion.ByDeletedAccount, replies: Comment("still here")));

        Assert.Contains("Comment from a deleted user", Render().Markup);
    }

    private sealed class PassThroughLocalizer : IStringLocalizer<App>
    {
        public LocalizedString this[string name] => new(name, name);

        public LocalizedString this[string name, params object[] arguments] =>
            new(name, string.Format(name, arguments));

        public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures)
        {
            return Array.Empty<LocalizedString>();
        }
    }

    [Fact]
    [Trait("Verifies", "STEPCMT-006")]
    public async Task ARootThatPointsAtASecondWearsTheChipAndTheChipAimsTheStrip()
    {
        Page(Comment("This quad is a bracket.") with { AnchorAt = 33.45m }, Comment("Great chart."));
        decimal? aimed = null;
        var page = RenderComponent<ChartCommentsTab>(p => p.Add(c => c.ChartId, Chart).Add(c => c.Active, true)
            .Add(c => c.OnAnchorClick, EventCallback.Factory.Create<decimal>(this, second => aimed = second)));

        var chip = Assert.Single(page.FindAll("[data-testid^='anchor-']"));
        Assert.Equal("0:33", chip.TextContent.Trim());

        await chip.ClickAsync(new MouseEventArgs());

        Assert.Equal(33.45m, aimed);
    }

    [Fact]
    public void WithoutAStripToAimTheChipIsALabel()
    {
        Page(Comment("This quad is a bracket.") with { AnchorAt = 33.45m });

        var chip = Assert.Single(Render().FindAll("[data-testid^='anchor-']"));

        Assert.Equal("span", chip.TagName.ToLowerInvariant());
    }
}
