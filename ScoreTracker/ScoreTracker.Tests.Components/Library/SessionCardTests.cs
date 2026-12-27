using Bunit;
using ScoreTracker.Components;
using ScoreTracker.Storybook;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class SessionCardTests : ComponentTestBase
{
    [Fact]
    public void ItSaysWhichSessionWhatItBroughtWhatItMovedAndWhereItCameFrom()
    {
        var card = Card();

        Assert.Equal("Session 40 Wed 25 Nov, 3:44 pm", card.Find(".when").TextContent);
        Assert.Equal(["40 new", "1 better", "1,120 plays"], card.FindAll(".counts > small").Select(count => count.TextContent));
        Assert.Equal(["40", "1", "1,120"], card.FindAll(".counts b").Select(number => number.TextContent));
        Assert.Equal("[D] ADVANCED LV.10, PUMBILITY +22", card.Find(".news > b").TextContent);
        Assert.Equal("Phoenix 2 import. S16–21", card.Find(".meta > small").TextContent);
        Assert.NotNull(card.Find(".night[aria-hidden=true] > svg"));
        Assert.Equal(1, card.FindAll(".shots > img").Count);
    }

    [Fact]
    public void OnlyTheOneThatIsShownSaysShowing()
    {
        Assert.Empty(Card().FindAll(".piu-tag, [aria-current]"));

        var shown = Card(p => p.Add(c => c.Current, true).Add(c => c.News, null));

        Assert.Equal("true", shown.Find("button").GetAttribute("aria-current"));
        Assert.Equal("Showing", shown.Find(".news").TextContent);
    }

    [Fact]
    public void APressShowsTheSessionAndPlaysWithoutOneCannotBePressed()
    {
        var pressed = 0;
        var card = Card(p => p.Add(c => c.OnOpen, () => { pressed++; }));

        card.Find("button").Click();
        Assert.Equal(1, pressed);

        card.SetParametersAndRender(p => p.Add(c => c.Off, true));
        Assert.True(card.Find("button").HasAttribute("disabled"));
    }

    [Fact]
    public void WithoutNewsThereIsNoLineForIt()
    {
        Assert.Empty(Card(p => p.Add(c => c.News, null)).FindAll(".news"));
    }

    private IRenderedComponent<SessionCard> Card(Action<ComponentParameterCollectionBuilder<SessionCard>>? more = null)
    {
        var card = RenderComponent<SessionCard>(p => p.Add(c => c.Title, "Session 40").Add(c => c.When, "Wed 25 Nov, 3:44 pm").Add(c => c.New, "40 new").Add(c => c.Better, "1 better").Add(c => c.Plays, "1,120 plays")
            .Add(c => c.News, "[D] ADVANCED LV.10, PUMBILITY +22").Add(c => c.Meta, "Phoenix 2 import. S16–21").Add(c => c.Picture, SampleSessions.Night("12", "30")).Add<Jacket>(c => c.Shots!, jacket => jacket.Add(j => j.Song, SampleCharts.Odin.Song)));
        if (more != null) card.SetParametersAndRender(more);
        return card;
    }
}
