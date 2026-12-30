using Bunit;
using Moq;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.ChartComments.Contracts;
using ScoreTracker.ChartComments.Contracts.Queries;
using ScoreTracker.Components;
using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web.Components;
using ScoreTracker.Web.Components.ChartComments;

namespace ScoreTracker.Tests.Components;

public abstract class ChartTalkTestBase : OneChartTestBase
{
    protected static readonly CommentAudience Crew = CommentAudience.Community(Guid.Parse("c0330000-0000-0000-0000-000000000001"));

    private static readonly SongLineRecord Steps = new([new SongLineBar(1, SectionDifficulty.Hardest)], null, 120m, true);

    protected static User Reader { get; } = new(Guid.Parse("5eed0000-0000-0000-0000-000000000001"), Name.From("PLAYERONE"), true, null, new Uri("https://piu.test/one.png"), Name.From("Chile"));

    protected ChartTalkTestBase()
    {
        CurrentUser.SetupGet(u => u.IsLoggedIn).Returns(true);
        CurrentUser.SetupGet(u => u.User).Returns(Reader);
        Audiences(new CommentScopeRecord(CommentAudience.Public, "Public"), new CommentScopeRecord(CommentAudience.Private, "Notes"), new CommentScopeRecord(Crew, "Step Club"));
        Mediator.Setup(m => m.Send(It.IsAny<GetCommentConsentQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(new CommentConsentRecord(false, false));
        Says();
    }

    protected static CommentRecord Said(string words, Guid? by = null) => new(Guid.NewGuid(), NineteenFifty.Id, by ?? Guid.NewGuid(), "PLAYERTWO", "Korea", new Uri("https://piu.test/two.png"),
        [CommentSpan.OfText(words)], 3, false, by == Reader.Id, false, When, null, null, []);

    protected void Audiences(params CommentScopeRecord[] audiences) => Mediator.Setup(m => m.Send(It.IsAny<GetMyCommentScopesQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(audiences);

    protected void Says(params CommentRecord[] comments) => Mediator.Setup(m => m.Send(It.IsAny<GetChartCommentsQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(new CommentPageRecord(comments, comments.Length, false));

    protected void SaysAtASecond(params CommentRecord[] comments) => Mediator.Setup(m => m.Send(It.IsAny<GetChartCommentMarksQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(comments);

    protected void HasSteps(bool withMarkers = true) => Mediator.Setup(m => m.Send(It.IsAny<GetSongLineQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(Steps with { HasMarkers = withMarkers });

    protected IRenderedComponent<ChartDetailsDialog> OpenOn(ChartDetailsDialog.DetailsTab tab) => Open(more: p => p.Add(d => d.InitialTab, tab));

    protected static CommentThread Thread(IRenderedFragment dialog) => dialog.FindComponent<CommentThread>().Instance;

    protected static StepChartCommentPanel Panel(IRenderedFragment dialog) => dialog.FindComponent<StepChartCommentPanel>().Instance;

    protected static string OpenTab(IRenderedFragment dialog) => Plain(dialog, "[role=tab][aria-selected=true]");

    protected string Toast() => $"{JSInterop.Invocations["PIU.toast"].Last().Arguments[1]}";
}
