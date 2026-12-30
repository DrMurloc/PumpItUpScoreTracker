using AngleSharp.Dom;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using ScoreTracker.Components;
using ScoreTracker.Storybook;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class CommentTests : ComponentTestBase
{
    private const string Rel = "noopener noreferrer nofollow ugc";

    private readonly List<CommentAct> _acts = [];

    public CommentTests()
    {
        this.RenderInteractive();
        JSInterop.SetupVoid("PIU.toast", _ => true).SetVoidResult();
    }

    [Theory]
    [InlineData(CommentRights.None, false, false)]
    [InlineData(SampleComments.OnAnyoneElses, true, true, "Report")]
    [InlineData(SampleComments.WhereYouCantPost, true, false, "Report")]
    [InlineData(SampleComments.OnYours, false, true, "Edit", "Delete")]
    [InlineData(CommentRights.Delete, false, false, "Delete")]
    [InlineData(SampleComments.AsAModerator, true, true, "Report", "Remove comment")]
    public void ItOffersWhatThePageSaysAndNothingElse(CommentRights may, bool votes, bool answers, params string[] menu)
    {
        var comment = Draw(SampleComments.Barefoot with { Likes = 3, May = may });

        Assert.Equal((votes, answers), (comment.FindAll("[data-like]").Count == 1, comment.FindAll("[data-reply]").Count == 1));
        Assert.Equal(menu, comment.FindAll("[role=menuitem]").Select(row => row.TextContent.Trim()));
        Assert.Equal(votes ? "Helpful3" : "Helpful: 3", comment.Find(votes ? "[data-like]" : ".votes").TextContent);
    }

    [Theory]
    [InlineData(CommentGone.Deleted, "Deleted")]
    [InlineData(CommentGone.Removed, "Removed by a moderator")]
    [InlineData(CommentGone.WithItsAccount, "Comment from a deleted user")]
    public void OneThatIsGoneSaysOnlyThatAndKeepsItsAnswers(CommentGone gone, string says)
    {
        var comment = Draw(SampleComments.Answered with { Gone = gone, May = SampleComments.AsAModerator });

        Assert.Equal(says, comment.Find(".piu-comment > .stub").TextContent);
        Assert.Empty(comment.FindAll(".piu-comment:not([data-answer]) > .say"));
        Assert.DoesNotContain("Haneul", comment.Markup);
        Assert.Equal("That was it. 986 the same evening.", comment.Find("[data-answer] .cut").TextContent);
    }

    [Fact]
    public void ANoteHasALockForAFaceAndNoName()
    {
        var note = Draw(SampleComments.YourNotes[0]);

        Assert.Single(note.FindAll(".piu-face.own"));
        Assert.Empty(note.FindAll(".piu-player, [data-like], .votes, [data-reply]"));
        Assert.Equal(["Edit", "Delete"], note.FindAll("[role=menuitem]").Select(row => row.TextContent.Trim()));
        Assert.Equal("1:20", note.Find("span.step").TextContent);
        Assert.Contains("(edited)", note.Find(".by").TextContent);
    }

    [Fact]
    public void OneWithoutAnAuthorIsNeverTheReaders()
    {
        var comment = Draw(SampleComments.Barefoot with { By = null });

        Assert.Equal("Someone who left", comment.Find(".piu-player > .name").TextContent);
        Assert.DoesNotContain("NIGHTJAR", comment.Markup);
    }

    [Fact]
    public void WhatWasWrittenIsShownAsTextWithItsLines()
    {
        var comment = Draw(SampleComments.Barefoot with { Words = [new CommentPart("**drill** <img src=x onerror=alert(1)>\n\njavascript:alert(1) "), new CommentPart("[here](")] });

        Assert.Equal("**drill** <img src=x onerror=alert(1)>\n\njavascript:alert(1) [here](", comment.Find(".cut").TextContent);
        Assert.Empty(comment.FindAll(".cut *"));
    }

    [Fact]
    public void ALinkTheSiteKnowsOpensAtOnceAndAnyOtherIsMarkedAndHasItsWarningReady()
    {
        var known = Draw(SampleComments.ItsVideo);
        var other = Draw(SampleComments.DrawnFeet);
        var (video, feet) = (known.Find(".cut a"), other.Find(".cut a"));

        Assert.Equal(("https://www.youtube.com/watch?v=odin&t=95", "_blank", Rel, false), (video.GetAttribute("href"), video.GetAttribute("target"), video.GetAttribute("rel"), video.HasAttribute("data-unchecked")));
        Assert.Empty(known.FindAll(".leave"));
        Assert.Equal(("https://stepnotes.example.com/odin-d23", "https://stepnotes.example.com/odin-d23", "_blank", Rel, true), (feet.TextContent, feet.GetAttribute("href"), feet.GetAttribute("target"), feet.GetAttribute("rel"), feet.HasAttribute("data-unchecked")));
        Assert.Equal("This link goes to a site I don't know anything about:", other.Find($"#{feet.GetAttribute("aria-describedby")}").TextContent);
        Assert.True(other.Find(".leave").HasAttribute("hidden"));
        Assert.Equal((Rel, "_blank"), (other.Find("[data-go]").GetAttribute("rel"), other.Find("[data-go]").GetAttribute("target")));
    }

    [Fact]
    public async Task ATranslationSaysSoAndItsOriginalIsWhatIsReportedAfterwards()
    {
        var comment = Draw(SampleComments.FromKorean);
        Assert.Equal("Translated from 한국어 Show original", comment.Find(".read").TextContent);
        await ReportAsync(comment);

        await comment.Find(".read > button").ClickAsync(new MouseEventArgs());
        Assert.Equal("Original Show translation", comment.Find(".read").TextContent);
        Assert.Equal(("ko", "1:37 초반에 다리를 다 써 버리면 이 드릴에서 발이 패드에서 안 떨어집니다."), (comment.Find(".words").GetAttribute("lang"), comment.Find(".cut").TextContent));
        await ReportAsync(comment);

        Assert.Equal([("Off topic", false), ("Off topic", true)], _acts.Select(act => (act.Reason, act.ReadTheOriginal)));
        Assert.Equal("Queued for translation", Draw(SampleComments.NotTranslatedYet).Find(".read").TextContent);
    }

    [Fact]
    public async Task ReportAsksWhyInTheCommentAndSaysThanks()
    {
        var comment = Draw(SampleComments.Barefoot);
        await Row(comment, "Report").ClickAsync(new MouseEventArgs());
        Assert.Equal(SampleComments.Reasons.Select(reason => reason.Words), comment.FindAll(".report label").Select(line => line.TextContent.Trim()));
        Assert.True(comment.Find(".report [type=submit]").HasAttribute("disabled"));
        await comment.Find(".report").SubmitAsync();
        Assert.Empty(_acts);

        await ReportAsync(comment);

        Assert.Equal([new CommentAct(CommentDeed.Report) { To = SampleComments.Barefoot, Reason = "Off topic" }], _acts);
        Assert.Equal("Thanks — a moderator will take a look.", comment.Find("[role=status]").TextContent);
        Assert.Empty(comment.FindAll(".report"));
    }

    [Fact]
    public async Task ARefusedReportSaysWhyAndKeepsTheReason()
    {
        var comment = Draw(SampleComments.Barefoot, _ => throw new RefusedException("That comment is no longer there."));

        await ReportAsync(comment);

        Assert.Equal("That comment is no longer there.", comment.Find(".report [role=alert]").TextContent);
        Assert.Single(comment.FindAll(".report input[data-on]"));
    }

    [Theory]
    [InlineData(SampleComments.OnYours, "Delete", CommentDeed.Delete, "Delete this comment?", "It stops showing. Anyone who replied keeps their reply.", "Delete")]
    [InlineData(SampleComments.AsAModerator, "Remove comment", CommentDeed.Remove, "Remove this comment?", "It stops showing, and the thread keeps its shape. The author is not told.", "Remove")]
    public async Task NothingGoesBeforeItsQuestionIsAnswered(CommentRights may, string row, CommentDeed deed, string question, string note, string yes)
    {
        var comment = Draw(SampleComments.Barefoot with { May = may }, _ => throw new RefusedException("You cannot remove that comment."));
        var asks = comment.Find($"#{Row(comment, row).GetAttribute("commandfor")}");
        Assert.Equal((question, note), (asks.QuerySelector(".words > b")!.TextContent, asks.QuerySelector(".words > small")!.TextContent));
        Assert.Equal(("Cancel", yes), (asks.QuerySelector("[data-no]")!.TextContent, asks.QuerySelector(".yes")!.TextContent));

        await comment.Find("[data-yes]").ClickAsync(new MouseEventArgs());

        Assert.Equal([deed], _acts.Select(act => act.Deed));
        Assert.Equal("You cannot remove that comment.", comment.Find(".wrong").TextContent);
    }

    [Fact]
    public async Task AVoteShowsAtOnceAndGoesBackWhenItIsRefused()
    {
        var isDone = new TaskCompletionSource();
        var comment = Draw(SampleComments.Barefoot with { Likes = 3, IsLiked = true }, _ => isDone.Task);

        var press = comment.Find("[data-like]").ClickAsync(new MouseEventArgs());
        Assert.Equal(("false", "Helpful2"), Vote());
        await comment.Find("[data-like]").ClickAsync(new MouseEventArgs());
        isDone.SetException(new RefusedException("That comment is no longer there."));
        await press;

        Assert.Equal(("true", "Helpful3"), Vote());
        Assert.Equal([CommentDeed.TakeLikeBack], _acts.Select(act => act.Deed));
        Assert.Contains("no longer there", System.Text.Json.JsonSerializer.Serialize(JSInterop.Invocations["PIU.toast"].Single().Arguments[1]));

        (string?, string) Vote() => (comment.Find("[data-like]").GetAttribute("aria-pressed"), comment.Find("[data-like]").TextContent);
    }

    [Fact]
    public async Task AnEditHasTheAuthorsOwnWordsAndStaysOpenWhenItFails()
    {
        var tries = 0;
        var comment = Draw(SampleComments.FromKorean with { Words = [new CommentPart("See "), new CommentPart("https://example.com") { Href = "https://example.com" }], Original = new CommentOriginal([new CommentPart("Mira\n\n"), new CommentPart("https://example.com") { Href = "https://example.com" }], "español"), May = SampleComments.OnYours },
            _ => tries++ == 0 ? throw new RefusedException("You can't comment in this community right now.") : Task.CompletedTask);
        await Row(comment, "Edit").ClickAsync(new MouseEventArgs());
        Assert.Equal("Mira\n\nhttps://example.com", comment.Find("textarea").GetAttribute("value"));
        Assert.Empty(comment.FindAll(".say > .words"));

        await comment.Find("textarea").ChangeAsync(new ChangeEventArgs { Value = "Mira esto" });
        await comment.Find(".piu-commentbox").SubmitAsync();
        Assert.Equal(("Mira esto", "You can't comment in this community right now."), (comment.Find("textarea").GetAttribute("value"), comment.Find("[role=alert]").TextContent));
        await comment.Find(".piu-commentbox").SubmitAsync();

        Assert.Equal([(CommentDeed.Edit, "Mira esto"), (CommentDeed.Edit, "Mira esto")], _acts.Select(act => (act.Deed, act.Text)));
        Assert.Empty(comment.FindAll("textarea"));
    }

    [Fact]
    public async Task AnAnswerGoesToTheCommentAndIsMarkedWhenItArrives()
    {
        IRenderedComponent<Comment>? comment = null;
        var mine = SampleComments.FromYou("Shoes.");
        comment = Draw(SampleComments.Answered, _ =>
        {
            comment!.SetParametersAndRender(p => p.Add(c => c.Item, SampleComments.Answered with { Answers = [.. SampleComments.Answered.Answers, mine] }));
            return Task.CompletedTask;
        });
        await comment.Find("[data-reply]").ClickAsync(new MouseEventArgs());
        await comment.Find("textarea").ChangeAsync(new ChangeEventArgs { Value = "Shoes." });

        await comment.Find(".piu-commentbox").SubmitAsync();

        Assert.Equal((CommentDeed.Answer, "Shoes.", SampleComments.Answered.Id), (_acts.Single().Deed, _acts.Single().Text, _acts.Single().To!.Id));
        Assert.Equal("Shoes.", comment.Find("[data-new] .cut").TextContent);
        Assert.Empty(comment.FindAll("textarea"));
    }

    [Fact]
    [Trait("Verifies", "CHARTKIT-006")]
    public async Task AHalfWrittenAnswerOutlivesAReportThatIsCancelled()
    {
        var comment = Draw(SampleComments.Barefoot);
        await comment.Find("[data-reply]").ClickAsync(new MouseEventArgs());
        await comment.Find("textarea").ChangeAsync(new ChangeEventArgs { Value = "Shoes, but" });

        await Row(comment, "Report").ClickAsync(new MouseEventArgs());
        await comment.Find(".report [data-cancel]").ClickAsync(new MouseEventArgs());

        Assert.Empty(comment.FindAll(".report"));
        Assert.Equal("Shoes, but", comment.Find("textarea").GetAttribute("value"));
    }

    [Fact]
    public async Task WhileANoteIsEditedNothingElseCanBeAskedOfIt()
    {
        var note = Draw(SampleComments.YourNotes[0]);

        await Row(note, "Edit").ClickAsync(new MouseEventArgs());

        Assert.True(note.Find(".by > .piu-tail").HasAttribute("hidden"));
    }

    [Fact]
    public async Task ItsTimeLeadsToTheStepsWhereThereAreAny()
    {
        var at = new List<decimal>();
        Assert.Equal("0:48", Draw(SampleComments.TheBracketRun).Find("span.step").TextContent);
        var comment = RenderComponent<Comment>(p => p.Add(c => c.Item, SampleComments.TheBracketRun).Add(c => c.OnStep, second => at.Add(second)));

        await comment.Find("button.step").ClickAsync(new MouseEventArgs());

        Assert.Equal([48.25m], at);
        Assert.Equal("At 0:48, see it in the steps", comment.Find("button.step").GetAttribute("aria-label"));
    }

    private IRenderedComponent<Comment> Draw(CommentItem item, Func<CommentAct, Task>? answers = null) => RenderComponent<Comment>(p => p.Add(c => c.Item, item).Add(c => c.You, SamplePlayers.Nightjar).Add(c => c.Reasons, SampleComments.Reasons)
        .Add(c => c.OnAct, EventCallback.Factory.Create<CommentAct>(this, act =>
        {
            _acts.Add(act);
            return answers?.Invoke(act) ?? Task.CompletedTask;
        })));

    private static IElement Row(IRenderedFragment comment, string words) => comment.FindAll("[role=menuitem]").Single(row => row.TextContent.Trim() == words);

    private static async Task ReportAsync(IRenderedFragment comment)
    {
        await Row(comment, "Report").ClickAsync(new MouseEventArgs());
        await comment.FindAll(".report input")[1].ChangeAsync(new ChangeEventArgs { Value = "1" });
        await comment.Find(".report").SubmitAsync();
    }
}
