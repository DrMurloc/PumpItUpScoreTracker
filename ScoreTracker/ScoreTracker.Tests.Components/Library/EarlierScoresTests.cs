using AngleSharp.Dom;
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

    [Theory]
    [Trait("Verifies", "GAMELIB-020")]
    [InlineData("everyone", "1 2 3 4", "Weekly Charts: 4 more")]
    [InlineData("owls", "2 4 6 7", "Weekly Charts: 1 more")]
    [InlineData("rivals", "5", null)]
    public void EachGroupHasAFirstFourOfItsOwnAndSaysHowManyMoreOfItThereAre(string picked, string shown, string? more)
    {
        var older = InGroups(picked);

        Assert.Equal(shown, string.Join(' ', Shown(older, "ul > li").Select(At)));
        Assert.Equal(more, Shown(older, "button").Select(button => button.TextContent).SingleOrDefault());
        Assert.Equal($"Whose: {picked}", Assert.Single(Shown(older, ".note")).TextContent);
        Assert.Equal((picked, "8"), (older.Find("section").GetAttribute("data-narrowed"), At(((IHtmlTemplateElement)older.Find("template")).Content.QuerySelectorAll("li").Single())));
    }

    [Fact]
    [Trait("Verifies", "WEEKPAGE-013")]
    public void ASignShowsOnlyInTheGroupsWhoseOwnItIsNot()
    {
        Assert.Equal(["Rival", "In your communities"], SignsIn("everyone"));
        Assert.Equal(["Rival"], SignsIn("owls"));
        Assert.Empty(Shown(InGroups("rivals"), "ul > li .piu-sign"));

        IEnumerable<string?> SignsIn(string picked) => Shown(InGroups(picked), "ul > li[data-at='1'] .piu-sign > svg").Select(sign => sign.GetAttribute("aria-label"));
    }

    [Fact]
    public void AGroupWithoutAnyHasNoneOfItAndWithoutAnybodysThereIsNothing()
    {
        Assert.True(InGroups("nobody").Find("section").HasAttribute("hidden"));
        Assert.Equal("everyone owls rivals", InGroups("everyone").Find("section").GetAttribute("data-whose"));
        Assert.Empty(RenderComponent<EarlierScores>(p => p.Add(e => e.Scores, []).Add(e => e.Mix, MixEnum.Phoenix2).Add(e => e.Title, "Best scores from before").Add(e => e.Groups, Groups("everyone"))).Markup.Trim());
    }

    private static PlayerGroups Groups(string picked) => new(new[] { "everyone", "owls", "rivals", "nobody" }.Select(id => new PlayerGroup(id, id)).ToArray(), picked);

    private static string At(IElement line) => $"{int.Parse(line.GetAttribute("data-at")!) + 1}";

    private static IEnumerable<IElement> Shown(IRenderedFragment older, string what) => older.FindAll(what).Where(part => part.Closest("[hidden]") == null);

    private IRenderedComponent<EarlierScores> InGroups(string picked)
    {
        var scores = SampleOpenBoard.Before.Take(8).Select((score, at) => score with
        {
            In = new[] { ("everyone", at == 1 ? PlayerMark.Both : PlayerMark.Community), ("owls", at == 1 ? PlayerMark.Rival : PlayerMark.None), ("rivals", PlayerMark.None) }
                .Where(group => group.Item1 == "everyone" || (group.Item1 == "owls" && at is 1 or 3 or 5 or 6 or 7) || (group.Item1 == "rivals" && at == 4)).ToDictionary(group => group.Item1, group => group.Item2)
        }).ToArray();
        return RenderComponent<EarlierScores>(p => p.Add(e => e.Scores, scores).Add(e => e.Mix, MixEnum.Phoenix2).Add(e => e.Title, "Best scores from before").Add(e => e.Groups, Groups(picked))
            .Add(e => e.NoteIn, Groups(picked).All.ToDictionary(group => group.Id, group => $"Whose: {group.Id}")));
    }

    private IRenderedComponent<EarlierScores> Draw(int many) => RenderComponent<EarlierScores>(p => p.Add(e => e.Scores, SampleOpenBoard.Before.Take(many).ToArray()).Add(e => e.Mix, MixEnum.Phoenix2)
        .Add(e => e.Title, "Best scores from before").Add(e => e.Note, "Rivals, not on this week’s board"));
}
