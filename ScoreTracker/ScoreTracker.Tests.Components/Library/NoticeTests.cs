using Bunit;
using Microsoft.AspNetCore.Components.Web;
using ScoreTracker.Components;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class NoticeTests : ComponentTestBase
{
    [Theory]
    [InlineData(Tone.Plain, null)]
    [InlineData(Tone.Info, "info")]
    [InlineData(Tone.Good, "ok")]
    [InlineData(Tone.Caution, "warn")]
    [InlineData(Tone.Danger, "danger")]
    public void EachToneHasAColorAndAPictureOfItsOwn(Tone tone, string? color)
    {
        var pictures = Enum.GetValues<Tone>().ToDictionary(each => each, each => Draw(each).QuerySelector("svg")!.InnerHtml);

        Assert.Equal(color, Draw(tone).GetAttribute("data-tone"));
        Assert.Single(pictures.Values, pictures[tone]);
    }

    [Fact]
    public void ItSaysWhatIsTheMatterThenWhatItMeansThenWhatToDo()
    {
        var notice = RenderComponent<Notice>(p => p.Add(n => n.Title, "Your key ends in 6 days").AddChildContent("Make a new one first.").Add(n => n.Actions, "<button>New key</button>"));

        Assert.Equal(["Your key ends in 6 days", "Make a new one first.", "New key"], notice.Find(".text").Children.Select(e => e.TextContent));
        Assert.Equal("info", notice.Find(".piu-notice").GetAttribute("data-tone"));
    }

    [Theory]
    [InlineData(false, Tone.Danger, "note")]
    [InlineData(true, Tone.Info, "status")]
    [InlineData(true, Tone.Danger, "alert")]
    public void OnlyOneThatComesWhileThePageIsOpenIsReadAloud(bool live, Tone tone, string role)
    {
        Assert.Equal(role, RenderComponent<Notice>(p => p.Add(n => n.Live, live).Add(n => n.Tone, tone)).Find(".piu-notice").GetAttribute("role"));
    }

    [Fact]
    public void OneThatCanBeClosedForGoodIsNotDrawnUntilTheScriptKnowsWhetherItWas()
    {
        var once = RenderComponent<Notice>(p => p.Add(n => n.RememberAs, "TierLists__TitlePointerDismissed").AddChildContent("It has its own page now")).Find(".piu-notice");
        var always = RenderComponent<Notice>(p => p.AddChildContent("Rankings are being updated")).Find(".piu-notice");

        Assert.Equal((true, "TierLists__TitlePointerDismissed", "Hide this"), (once.HasAttribute("hidden"), once.GetAttribute("data-remember"), once.QuerySelector("button")!.GetAttribute("aria-label")));
        Assert.False(always.HasAttribute("hidden"));
        Assert.Null(always.QuerySelector("button"));
    }

    [Fact]
    public async Task ClosingItTellsThePageSoThatItCanBeKeptOnTheAccount()
    {
        var closed = 0;
        var notice = RenderComponent<Notice>(p => p.Add(n => n.RememberAs, "TierLists__TitlePointerDismissed").Add(n => n.OnClose, () => closed++));

        await notice.Find("button").ClickAsync(new MouseEventArgs());

        Assert.Equal(1, closed);
    }

    private AngleSharp.Dom.IElement Draw(Tone tone) => RenderComponent<Notice>(p => p.Add(n => n.Tone, tone).AddChildContent("Words")).Find(".piu-notice");
}
