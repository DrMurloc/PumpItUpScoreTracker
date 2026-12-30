using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using ScoreTracker.Components;
using ScoreTracker.Storybook;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class CommentThreadTests : ComponentTestBase
{
    private readonly List<CommentAct> _acts = [];

    public CommentThreadTests()
    {
        this.RenderInteractive();
    }

    [Fact]
    public async Task AFewNamesAreARowInThePagesOrderAndManyAreAList()
    {
        var picked = new List<Audience>();
        var few = Draw(p => p.Add(t => t.Audiences, SampleComments.Yours).Add(t => t.AudienceChanged, audience => picked.Add(audience)));
        Assert.Equal(["Public", "Notes", "Bay Area Pump", "Friday Bracket"], few.FindAll(".who .piu-seg label").Select(name => name.TextContent));
        await few.FindAll(".who .piu-seg input")[1].ChangeAsync(new ChangeEventArgs { Value = few.FindAll(".who .piu-seg input")[1].GetAttribute("value") });
        Assert.Equal([SampleComments.Notes], picked);

        var many = Draw(p => p.Add(t => t.Audiences, SampleComments.OfManyCommunities));
        Assert.Empty(many.FindAll(".who .piu-seg"));
        Assert.Equal((22, "Communities"), (many.FindAll(".who option").Count, many.Find(".who optgroup").GetAttribute("label")));
    }

    [Theory]
    [InlineData("public", true, "Nothing here yet. Share what you know about this chart.")]
    [InlineData("notes", true, "Notes you write here are only ever visible to you.")]
    [InlineData("public", false, "Nothing here yet.")]
    public void AnEmptyOneSaysWhatGoesThere(string audience, bool isSignedIn, string says)
    {
        var thread = RenderComponent<CommentThread>(p => p.Add(t => t.You, isSignedIn ? SamplePlayers.Nightjar : null).Add(t => t.Audience, SampleComments.Yours.Single(each => each.Id == audience)));

        Assert.Equal(says, thread.Find(".none").TextContent);
    }

    [Fact]
    public void WithoutAnybodySignedInItIsForReading()
    {
        var thread = RenderComponent<CommentThread>(p => p.Add(t => t.Items, [SampleComments.ForAVisitor(SampleComments.TheBracketRun)]).Add(t => t.Languages, SampleComments.Languages));

        Assert.Empty(thread.FindAll("textarea, form, [data-reply], [data-like], [role=menuitem], .who"));
        Assert.Equal("Helpful: 7", thread.Find(".votes").TextContent);
        Assert.StartsWith("/Login", thread.Find(".room a").GetAttribute("href"));
        Assert.Single(thread.FindAll(".how select"));
    }

    [Fact]
    public async Task TheOrderAndTheLanguageAreThereWhenThePageHandsThemOver()
    {
        var (orders, languages) = (new List<CommentOrder>(), new List<string?>());
        Assert.Empty(Draw().FindAll(".how"));
        var thread = Draw(p => p.Add(t => t.Order, CommentOrder.Top).Add(t => t.OrderChanged, order => orders.Add(order)).Add(t => t.Languages, SampleComments.Languages).Add(t => t.ReadIn, "ko").Add(t => t.ReadInChanged, language => languages.Add(language)));
        Assert.Equal(["Automatic", "English", "español", "français", "한국어", "português"], thread.FindAll(".how option").Select(language => language.TextContent.Trim()));
        Assert.Equal("한국어", thread.Find(".how option[data-on]").TextContent.Trim());

        await thread.FindAll(".how .piu-seg input")[1].ChangeAsync(new ChangeEventArgs { Value = thread.FindAll(".how .piu-seg input")[1].GetAttribute("value") });
        await thread.Find(".how select").ChangeAsync(new ChangeEventArgs { Value = "" });

        Assert.Equal([CommentOrder.Newest], orders);
        Assert.Equal([null], languages);
    }

    [Fact]
    [Trait("Verifies", "CHARTKIT-006")]
    public async Task TheRulesStandWhereTheBoxWillBeAndTheWordsAreStillThereAfterwards()
    {
        var thread = Draw(p => p.Add(t => t.Audiences, SampleComments.Yours).Add(t => t.Audience, SampleComments.BayAreaPump));
        await thread.Find("textarea").ChangeAsync(new ChangeEventArgs { Value = "Heels off." });
        thread.SetParametersAndRender(p => p.Add(t => t.Audience, SampleComments.Public).Add(t => t.Needs, CommentNeeds.Private));
        Assert.Equal("Heels off.", Line().TextContent[^10..]);

        await Line().ClickAsync(new MouseEventArgs());
        Assert.Single(thread.FindAll(".piu-commentrules"));
        await thread.FindAll(".piu-commentrules button")[0].ClickAsync(new MouseEventArgs());
        Assert.Equal("Heels off.", Line().TextContent[^10..]);

        await Line().ClickAsync(new MouseEventArgs());
        await thread.Find(".piu-commentrules input").ChangeAsync(new ChangeEventArgs { Value = true });
        await thread.Find(".piu-commentrules").SubmitAsync();
        thread.SetParametersAndRender(p => p.Add(t => t.Needs, CommentNeeds.None));

        Assert.Equal([new CommentAct(CommentDeed.Agree) { Needs = CommentNeeds.Private }], _acts);
        Assert.Equal("Heels off.", thread.Find("textarea").GetAttribute("value"));
        Assert.False(thread.Find(".room > div").HasAttribute("hidden"));

        AngleSharp.Dom.IElement Line() => thread.Find(".room > button");
    }

    [Fact]
    [Trait("Verifies", "COMMENT-010")]
    [Trait("Verifies", "COMMENT-011")]
    public async Task ReplyAsksForWhatIsLeftToAgreeToAndTheBoxComesAfterIt()
    {
        var thread = Draw(p => p.Add(t => t.Audiences, SampleComments.Yours).Add(t => t.Audience, SampleComments.Public).Add(t => t.Needs, CommentNeeds.Rules | CommentNeeds.Private));

        await thread.Find("[data-reply]").ClickAsync(new MouseEventArgs());
        Assert.Equal((1, 2, 0), (thread.FindAll(".piu-comment > .piu-commentrules").Count, thread.FindAll(".piu-commentrules input").Count, thread.FindAll(".piu-comment textarea").Count));
        await thread.FindAll(".piu-commentrules button")[0].ClickAsync(new MouseEventArgs());
        Assert.Empty(thread.FindAll(".piu-commentrules"));

        await thread.Find("[data-reply]").ClickAsync(new MouseEventArgs());
        foreach (var tick in new[] { 0, 1 }) await thread.FindAll(".piu-commentrules input")[tick].ChangeAsync(new ChangeEventArgs { Value = true });
        await thread.Find(".piu-commentrules").SubmitAsync();
        thread.SetParametersAndRender(p => p.Add(t => t.Needs, CommentNeeds.None));

        Assert.Equal([new CommentAct(CommentDeed.Agree) { Needs = CommentNeeds.Rules | CommentNeeds.Private }], _acts);
        Assert.Equal((0, 1), (thread.FindAll(".piu-commentrules").Count, thread.FindAll(".piu-comment > form textarea").Count));
    }

    [Fact]
    [Trait("Verifies", "CHARTKIT-006")]
    public async Task ComingForACommentLeavesTheAnswerThatIsBeingWrittenToIt()
    {
        var thread = Draw();
        await thread.Find("[data-reply]").ClickAsync(new MouseEventArgs());
        await thread.Find(".piu-comment textarea").ChangeAsync(new ChangeEventArgs { Value = "Shoes, but" });

        thread.SetParametersAndRender(p => p.Add(t => t.CameFor, SampleComments.Barefoot.Id));
        Assert.Equal(("Shoes, but", 1), (thread.Find(".piu-comment textarea").GetAttribute("value"), thread.FindAll("[data-came] > [data-came-for]").Count));
        thread.SetParametersAndRender(p => p.Add(t => t.CameFor, null));

        Assert.Equal(("Shoes, but", 0), (thread.Find(".piu-comment textarea").GetAttribute("value"), thread.FindAll("[data-came-for]").Count));
    }

    [Fact]
    public async Task ANewCommentIsHandedOverAndMarkedWhenItArrives()
    {
        IRenderedComponent<CommentThread>? thread = null;
        thread = Draw(answers: act => thread!.SetParametersAndRender(p => p.Add(t => t.Items, [SampleComments.Barefoot, SampleComments.FromYou(act.Text)])));
        await thread.Find("textarea").ChangeAsync(new ChangeEventArgs { Value = "Heels off." });

        await thread.Find(".room form").SubmitAsync();

        Assert.Equal([new CommentAct(CommentDeed.Post) { Text = "Heels off." }], _acts);
        Assert.Equal("Heels off.", thread.Find("[data-new] .cut").TextContent);
        Assert.Equal("", thread.Find(".room textarea").GetAttribute("value"));
    }

    [Fact]
    public void TheCommentTheReaderCameForIsMarkedAlsoWhenItIsAnAnswer()
    {
        var thread = RenderComponent<CommentThread>(p => p.Add(t => t.Items, [SampleComments.Barefoot, SampleComments.Answered]).Add(t => t.CameFor, SampleComments.Answered.Answers[0].Id));

        Assert.Equal("That was it. 986 the same evening.", thread.FindAll("[data-came]").Single().QuerySelector(".cut")!.TextContent);
    }

    [Theory]
    [InlineData(Load.First, 3, 0, "first")]
    [InlineData(Load.Replacing, 0, 1, "replacing")]
    public void WhileItLoadsItHoldsItsRoomAndIsNeverCalledEmpty(Load load, int grey, int comments, string look)
    {
        var thread = RenderComponent<CommentThread>(p => p.Add(t => t.Items, load == Load.First ? [] : [SampleComments.Barefoot]).Add(t => t.Load, load));

        Assert.Equal((grey, comments, 0, look), (thread.FindAll(".grey").Count, thread.FindAll(".piu-comment:not([aria-hidden])").Count, thread.FindAll(".none").Count, thread.Find(".piu-thread").GetAttribute("data-load")));
    }

    [Fact]
    public async Task MoreAreOfferedWhileThereAreSome()
    {
        var asked = 0;
        Assert.Empty(Draw().FindAll(".piu-more"));
        var thread = Draw(p => p.Add(t => t.HasMore, true).Add(t => t.OnMore, () => asked++));

        await thread.Find(".piu-more > button").ClickAsync(new MouseEventArgs());

        Assert.Equal(("Show more comments", 1), (thread.Find(".piu-more > button").TextContent, asked));
    }

    private IRenderedComponent<CommentThread> Draw(Action<ComponentParameterCollectionBuilder<CommentThread>>? more = null, Action<CommentAct>? answers = null) => RenderComponent<CommentThread>(p =>
    {
        p.Add(t => t.Items, [SampleComments.Barefoot]).Add(t => t.You, SamplePlayers.Nightjar).Add(t => t.OnAct, act =>
        {
            _acts.Add(act);
            answers?.Invoke(act);
        });
        more?.Invoke(p);
    });
}
