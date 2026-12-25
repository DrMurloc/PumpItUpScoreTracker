using Bunit;
using ScoreTracker.Components;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class PlayMarksTests : ComponentTestBase
{
    private static readonly PlayMark[] Five =
    [
        new(PlayMarkKind.Tries, "12 tries", "Attempts before this clear"), new(PlayMarkKind.Gain, "+7.6", "What this play added to your PUMBILITY"), new(PlayMarkKind.Top50, "6th", "In your PUMBILITY top 50"),
        new(PlayMarkKind.Folder, null, "Nearly complete folder"), new(PlayMarkKind.Official, "~412", "Estimated place on the official board")
    ];

    [Fact]
    public void ItPutsThemInTheirOrderAndTheRestAreANumber()
    {
        var marks = RenderComponent<PlayMarks>(p => p.Add(m => m.Items, Five));
        var button = marks.Find("button.piu-earned");

        Assert.Equal(["top50", "gain"], button.QuerySelectorAll(".mark").Select(mark => mark.GetAttribute("data-kind")));
        Assert.Equal(["6th, In your PUMBILITY top 50", "+7.6, What this play added to your PUMBILITY"], button.QuerySelectorAll(".mark").Select(mark => mark.GetAttribute("aria-label")));
        Assert.StartsWith("+3", button.QuerySelector(".more")!.TextContent);
    }

    [Fact]
    public void ItsButtonOpensAllOfThemInWords()
    {
        var marks = RenderComponent<PlayMarks>(p => p.Add(m => m.Items, Five));
        var box = marks.Find("[popover]");

        Assert.Equal((box.Id, "false", "What this play earned"), (marks.Find("button.piu-earned").GetAttribute("popovertarget"), marks.Find("button.piu-earned").GetAttribute("aria-expanded"), box.GetAttribute("aria-label")));
        Assert.Equal(["In your PUMBILITY top 50", "What this play added to your PUMBILITY", "Nearly complete folder", "Estimated place on the official board", "Attempts before this clear"],
            box.QuerySelectorAll("ul[data-words] > li > .say").Select(words => words.TextContent));
        Assert.Equal(["6th", "+7.6", "", "~412", "12 tries"], box.QuerySelectorAll("li > .mark").Select(mark => mark.TextContent));
    }

    [Fact]
    public void OnACardItIsAPictureOfTheFirstAndWithNoneThereIsNothing()
    {
        var one = RenderComponent<PlayMarks>(p => p.Add(m => m.Items, Five).Add(m => m.Limit, 1));

        Assert.Equal("6th", one.Find("span.piu-earned[data-one]").TextContent);
        Assert.Empty(one.FindAll("button, [popover]"));
        Assert.Equal("", RenderComponent<PlayMarks>(p => p.Add(m => m.Items, [])).Markup.Trim());
    }

    [Fact]
    public void AllThirteenHaveAKindTheStylesKnow()
    {
        Assert.Equal(["top50", "gain", "hard", "hard-gain", "folder", "rates", "first", "official", "tries", "elsewhere", "over", "better", "pass"], Enum.GetValues<PlayMarkKind>()
            .Select(kind => RenderComponent<PlayMarks>(p => p.Add(m => m.Items, [new PlayMark(kind, "1", "One")]).Add(m => m.Limit, 1)).Find(".mark").GetAttribute("data-kind")));
    }
}
