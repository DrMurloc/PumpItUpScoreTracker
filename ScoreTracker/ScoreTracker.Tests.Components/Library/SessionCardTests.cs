using Bunit;
using Microsoft.AspNetCore.Components.Web;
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

        Assert.Equal("Session 40 Tue 24 Nov, 7:20 pm", card.Find(".when").TextContent);
        Assert.Equal(["40 new", "1 better", "1,034 plays"], card.FindAll(".counts > span").Select(count => count.TextContent));
        Assert.Equal(["40", "1", "1,034"], card.FindAll(".counts b").Select(number => number.TextContent));
        Assert.Equal("[D] ADVANCED LV.10, PUMBILITY +17", card.Find(".news > b").TextContent);
        Assert.Equal("Phoenix 2 import. S15–20", card.Find(".meta > small").TextContent);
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
    public async Task APressShowsTheSessionAndPlaysWithoutOneCannotBePressed()
    {
        var pressed = 0;
        var card = Card(p => p.Add(c => c.OnOpen, () => { pressed++; }));

        await card.Find("button").ClickAsync(new MouseEventArgs());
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
        var card = RenderComponent<SessionCard>(p => p.Add(c => c.Title, "Session 40").Add(c => c.When, "Tue 24 Nov, 7:20 pm").Add(c => c.New, "40 new").Add(c => c.Better, "1 better").Add(c => c.Plays, "1,034 plays")
            .Add(c => c.News, "[D] ADVANCED LV.10, PUMBILITY +17").Add(c => c.Meta, "Phoenix 2 import. S15–20").Add<NightSky>(c => c.Picture!, sky => sky.Add(n => n.Columns, SampleSessions.OneNight("12", "30"))).Add<Jacket>(c => c.Shots!, jacket => jacket.Add(j => j.Song, SampleCharts.Odin.Song)));
        if (more != null) card.SetParametersAndRender(more);
        return card;
    }
}
