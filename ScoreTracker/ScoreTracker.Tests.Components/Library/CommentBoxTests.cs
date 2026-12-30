using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using ScoreTracker.Components;
using ScoreTracker.Storybook;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class CommentBoxTests : ComponentTestBase
{
    private const string SaidLikeThis = "Left foot first.";

    private readonly List<string> _sent = [];

    public CommentBoxTests()
    {
        this.RenderInteractive();
    }

    [Theory]
    [InlineData(false, "Posting to Step Club as NIGHTJAR", "Add a comment…", "Comment")]
    [InlineData(true, "Only you can see this", "Add a note…", "Save note")]
    [Trait("Verifies", "CHARTKIT-006")]
    public void ItSaysWhoWillReadIt(bool isNote, string who, string asks, string sends)
    {
        var box = Draw(audience: new Audience("club", "Step Club") { IsNotes = isNote });

        Assert.Equal((who, asks, sends), (box.Find(".whom").TextContent, Words(box).GetAttribute("placeholder"), box.Find("[data-send]").TextContent));
        Assert.Equal(box.Find(".whom").Id, Words(box).GetAttribute("aria-describedby"));
        Assert.Equal(isNote, box.FindAll(".piu-face.own").Count == 1);
    }

    [Fact]
    public void OneThatWasAskedForStandsOpenAndSaysWhatItIsAbout()
    {
        var box = RenderComponent<CommentBox>(p => p.Add(b => b.Audience, SampleComments.Public).Add(b => b.You, SamplePlayers.Nightjar).Add(b => b.Open, true).Add(b => b.Hint, "Comment on 0:33…"));

        Assert.Equal(("Comment on 0:33…", "Comment on 0:33…"), (Words(box).GetAttribute("placeholder"), Words(box).GetAttribute("aria-label")));
        Assert.True(box.Find("form").HasAttribute("data-open"));
        Assert.False(RenderComponent<CommentBox>(p => p.Add(b => b.Audience, SampleComments.Public).Add(b => b.You, SamplePlayers.Nightjar)).Find("form").HasAttribute("data-open"));
    }

    [Theory]
    [InlineData(true, SampleComments.Refused)]
    [InlineData(false, "It didn’t send. Your words are still here.")]
    [Trait("Verifies", "CHARTKIT-006")]
    public async Task WhenItCanNotBeSentTheWordsStayWithTheReasonUnderThem(bool isRefused, string why)
    {
        var tries = 0;
        var box = Draw(sends: _ => tries++ > 0 ? Task.CompletedTask : throw (isRefused ? new RefusedException(SampleComments.Refused) : new TimeoutException()));
        await TypeAsync(box, SaidLikeThis);

        await SendAsync(box);
        Assert.Equal((SaidLikeThis, why, true), (Words(box).GetAttribute("value"), box.Find("[role=alert]").TextContent, box.Find("form").HasAttribute("data-failed")));

        await SendAsync(box);
        Assert.Equal("", Words(box).GetAttribute("value"));
        Assert.Empty(box.FindAll("[role=alert]"));
    }

    [Fact]
    [Trait("Verifies", "CHARTKIT-006")]
    public async Task OneThatIsTooLongIsKeptWholeAndNotSentUntilItFits()
    {
        var box = Draw();
        var words = new string('a', 512);
        await TypeAsync(box, words);

        await SendAsync(box);
        Assert.Empty(_sent);
        Assert.Equal(words, Words(box).GetAttribute("value"));

        await TypeAsync(box, words[..500]);
        await SendAsync(box);
        Assert.Equal([words[..500]], _sent);
    }

    [Theory]
    [InlineData(449, true, "51 left")]
    [InlineData(450, false, "50 left")]
    [InlineData(500, false, "0 left")]
    [InlineData(520, false, "20 over")]
    [Trait("Verifies", "CHARTKIT-006")]
    public void TheCountComesForTheLastFiftyAndThenSaysByHowMuch(int letters, bool isHidden, string says)
    {
        var count = Draw(p => p.Add(b => b.Value, new string('a', letters))).Find(".count");

        Assert.Equal((isHidden, says, letters > 500), (count.HasAttribute("hidden"), count.TextContent, count.HasAttribute("data-over")));
    }

    [Fact]
    public async Task SpacesAloneAreNothingToSend()
    {
        var box = Draw();
        await TypeAsync(box, "  \n ");
        await SendAsync(box);
        Assert.Empty(_sent);

        await TypeAsync(box, "  Two\nlines ");
        await SendAsync(box);
        Assert.Equal(["Two\nlines"], _sent);
    }

    [Fact]
    public async Task WhileItIsSentItGoesOnlyOnceAndCanNotBeChanged()
    {
        var isDone = new TaskCompletionSource();
        var box = Draw(sends: _ => isDone.Task);
        await TypeAsync(box, SaidLikeThis);

        var first = SendAsync(box);
        await SendAsync(box);
        Assert.True(Words(box).HasAttribute("readonly"));
        Assert.Equal("true", box.Find("[data-send]").GetAttribute("aria-busy"));
        isDone.SetResult();
        await first;

        Assert.Equal([SaidLikeThis], _sent);
        Assert.False(Words(box).HasAttribute("readonly"));
    }

    [Fact]
    public async Task CancelEmptiesItAndTellsThePage()
    {
        var (kept, cancels) = ("", 0);
        var box = Draw(p => p.Add(b => b.ValueChanged, words => kept = words).Add(b => b.OnCancel, () => cancels++));
        await TypeAsync(box, SaidLikeThis);
        Assert.Equal(SaidLikeThis, kept);

        await box.Find("[data-cancel]").ClickAsync(new MouseEventArgs());

        Assert.Equal(("", "", 1), (kept, Words(box).GetAttribute("value"), cancels));
    }

    [Theory]
    [InlineData(CommentUse.New, false, true, true)]
    [InlineData(CommentUse.Answer, true, true, false)]
    [InlineData(CommentUse.Edit, true, false, false)]
    public void AnAnswerAndAnEditStandOpen(CommentUse use, bool isOpen, bool hasAFace, bool saysWhereItGoes)
    {
        var box = Draw(p => p.Add(b => b.For, use));

        Assert.Equal((isOpen, hasAFace, saysWhereItGoes), (box.Find("form").HasAttribute("data-open"), box.FindAll(".piu-face").Count == 1, box.FindAll(".whom").Count == 1));
    }

    [Fact]
    public void WhereYouMayNotPostALineSaysSoAndAVisitorCanSignInAndComeBack()
    {
        Services.GetService<NavigationManager>()!.NavigateTo("/TierLists?level=21");

        Assert.Equal("You can't post here right now.", Draw(audience: SampleComments.SeoulSteps).Find("p").TextContent);
        var visitor = RenderComponent<CommentBox>(p => p.Add(b => b.Audience, SampleComments.Public));
        Assert.Equal(("Sign in to add a comment", "/Login?returnUrl=%2FTierLists%3Flevel%3D21"), (visitor.Find("a").TextContent, visitor.Find("a").GetAttribute("href")));
        Assert.Empty(visitor.FindAll("textarea"));
    }

    private IRenderedComponent<CommentBox> Draw(Action<ComponentParameterCollectionBuilder<CommentBox>>? more = null, Audience? audience = null, Func<string, Task>? sends = null) => RenderComponent<CommentBox>(p =>
    {
        p.Add(b => b.Audience, audience ?? SampleComments.Public).Add(b => b.You, SamplePlayers.Nightjar).Add(b => b.OnSend, EventCallback.Factory.Create<string>(this, words =>
        {
            _sent.Add(words);
            return sends?.Invoke(words) ?? Task.CompletedTask;
        }));
        more?.Invoke(p);
    });

    private static AngleSharp.Dom.IElement Words(IRenderedFragment box) => box.Find("textarea");

    private static Task TypeAsync(IRenderedFragment box, string words) => Words(box).ChangeAsync(new ChangeEventArgs { Value = words });

    private static Task SendAsync(IRenderedFragment box) => box.Find("form").SubmitAsync();
}
