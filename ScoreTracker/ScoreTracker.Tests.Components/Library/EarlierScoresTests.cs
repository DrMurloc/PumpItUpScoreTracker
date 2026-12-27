using AngleSharp.Html.Dom;
using Bunit;
using ScoreTracker.Components;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Storybook;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class EarlierScoresTests : ComponentTestBase
{
    [Fact]
    [Trait("Verifies", "GAMELIB-020")]
    public void OfThirtyThreeFourShowAndAButtonSaysHowManyMoreThereAre()
    {
        var older = Draw(33);

        Assert.Equal(SampleOpenBoard.Before.Take(4).Select(score => score.Player.Name), older.FindAll("ul > li .name").Select(name => name.TextContent));
        Assert.Equal(SampleOpenBoard.Before.Skip(4).Select(score => score.Player.Name), ((IHtmlTemplateElement)older.Find("template")).Content.QuerySelectorAll("li .name").Select(name => name.TextContent));
        Assert.Equal("Weekly Charts: 29 more", older.Find("button").TextContent);
    }

    [Fact]
    [Trait("Verifies", "GAMELIB-020")]
    public void EachHasTheDayItWasSetAndNoPlace()
    {
        var older = Draw(4);

        Assert.Equal(SampleOpenBoard.Before.Take(4).Select(score => score.On.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'")), older.FindAll("li > time[data-as=date]").Select(day => day.GetAttribute("datetime")));
        Assert.Empty(older.FindAll(".place, button, template"));
        Assert.DoesNotContain("#", older.Find("ul").TextContent);
    }

    [Fact]
    public void ThePlayersHaveTheirSignsAndTheNumbersTheirGradeAlone()
    {
        var older = Draw(4);

        Assert.Equal(["Rival", "In your communities", null, "Also from United States"], older.FindAll("li").Select(line => line.QuerySelector(".piu-sign [role=img][aria-label], .piu-sign img")).Select(sign => sign?.GetAttribute("aria-label") ?? sign?.GetAttribute("alt")));
        Assert.Equal(("You", 4), (older.FindAll("li")[2].QuerySelector(".piu-sign")!.TextContent, older.FindAll("li img.piu-grade").Count));
        Assert.Empty(older.FindAll(".piu-plate"));
        Assert.Equal(("Best scores from before", "Rivals, not on this week’s board"), (older.Find("h3").TextContent, older.Find(".note").TextContent));
    }

    private IRenderedComponent<EarlierScores> Draw(int many) => RenderComponent<EarlierScores>(p => p.Add(e => e.Scores, SampleOpenBoard.Before.Take(many).ToArray()).Add(e => e.Mix, MixEnum.Phoenix2)
        .Add(e => e.Title, "Best scores from before").Add(e => e.Note, "Rivals, not on this week’s board"));
}
