using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using ScoreTracker.Components;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Storybook;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class ChartCardTests : ComponentTestBase
{
    private static readonly ChartItem Odin = SampleScores.On("Odin D23", MixEnum.Phoenix2);

    public ChartCardTests()
    {
        this.RenderStatic();
    }

    [Theory]
    [InlineData("todo", ChartState.Top50, ChartState.ToDo)]
    [InlineData("top", ChartState.Passed, ChartState.Top50)]
    [InlineData("passed", ChartState.PassedElsewhere, ChartState.Passed)]
    [InlineData("elsewhere", ChartState.Played, ChartState.PassedElsewhere)]
    [InlineData("played", ChartState.Played)]
    [InlineData(null, ChartState.None)]
    [InlineData(null)]
    [Trait("Verifies", "GAMELIB-004")]
    public void OfWhatIsTrueAboutYouTheUpperOneIsTheBorder(string? border, params ChartState[] yours)
    {
        var item = Odin with { Yours = yours };

        Assert.Equal(border, Card(item).Find(".piu-chart").GetAttribute("data-state"));
        Assert.Equal(border, RenderComponent<ChartTile>(p => p.Add(t => t.Item, item)).Find(".piu-tile").GetAttribute("data-state"));
    }

    [Fact]
    [Trait("Verifies", "GAMELIB-004")]
    [Trait("Verifies", "GAMELIB-009")]
    public void SomeoneElsesScoreHasNoBorderNoColorAndNothingToPress()
    {
        var card = Card(Odin with { ScoreOf = SamplePlayers.Twistr, Yours = [ChartState.ToDo, ChartState.Top50] });

        Assert.False(card.Find(".piu-chart").HasAttribute("data-state"));
        Assert.Equal(("SPAN", null, null), (card.Find(".piu-score").TagName, card.Find(".piu-score").GetAttribute("style"), card.Find(".piu-score").GetAttribute("popovertarget")));
    }

    [Fact]
    [Trait("Verifies", "GAMELIB-005")]
    public void EveryBadgeItIsGivenIsOnItInTheOrderItCameIn()
    {
        var skills = Enumerable.Range(1, 9).Select(at => new Skill($"Badge {at}", SkillKind.Tech) { Core = at < 4 }).ToArray();

        foreach (var note in new[] { null, "#11 of 94 peers" })
        {
            var card = Card(Odin with { Skills = skills, Note = note });
            Assert.Equal(skills.Select(skill => skill.Name), card.FindAll(".piu-skill").Select(badge => badge.TextContent.Trim()));
            Assert.Equal(3, card.FindAll(".piu-skill[data-core]").Count);
            Assert.DoesNotContain("more", string.Concat(card.FindAll(".skills").Select(all => all.TextContent)), StringComparison.OrdinalIgnoreCase);
        }
    }

    [Fact]
    public void ItsNameSaysToAScreenReaderWhatThePictureTheBorderAndTheCheckSay()
    {
        var card = Card(Odin with { Yours = [ChartState.ToDo], Picked = true, Off = true });

        Assert.Equal("Odin, Double 23, To Do, Picked, Off", card.Find("a.name").TextContent);
        Assert.Equal(Odin.Chart.CanonicalPath(), card.Find("a.name").GetAttribute("href"));
        Assert.True(card.Find(".piu-chart").HasAttribute("data-picked") && card.Find(".piu-chart").HasAttribute("data-off"));
    }

    [Fact]
    public async Task WhereAPressPicksItIsAButtonThatSaysSo()
    {
        Chart? picked = null;
        var card = RenderComponent<ChartCard>(p => p.Add(c => c.Item, Odin with { Yours = [] }).Add(c => c.OnOpen, EventCallback.Factory.Create<Chart>(this, chart => picked = chart)));

        await card.Find("button.name").ClickAsync(new MouseEventArgs());

        Assert.Equal(Odin.Chart, picked);
        Assert.Equal("false", card.Find("button.name").GetAttribute("aria-pressed"));
        Assert.Empty(card.FindAll("a"));
    }

    [Fact]
    public async Task ABookmarkSendsWhatItShouldBeAndWithoutAnyoneToHearItThereIsNone()
    {
        var heard = new List<bool>();
        var card = RenderComponent<ChartCard>(p => p.Add(c => c.Item, Odin).Add(c => c.OnToDo, EventCallback.Factory.Create<bool>(this, on => heard.Add(on))));

        await card.Find(".foot > .piu-iconbtn").ClickAsync(new MouseEventArgs());
        card.SetParametersAndRender(p => p.Add(c => c.Item, Odin with { Yours = [ChartState.ToDo] }));
        await card.Find(".foot > .piu-iconbtn").ClickAsync(new MouseEventArgs());

        Assert.Equal([true, false], heard);
        Assert.Equal("true", card.Find(".foot > .piu-iconbtn").GetAttribute("aria-pressed"));
        Assert.Empty(Card(Odin).FindAll(".foot > .piu-iconbtn"));
    }

    [Theory]
    [InlineData("361", true, ChartState.Passed)]
    [InlineData("361", false, ChartState.Top50, ChartState.Passed)]
    [InlineData("+4.9", false, ChartState.Passed)]
    [InlineData("361", false, ChartState.ToDo)]
    [InlineData("361", false)]
    public void TheBoxOfItsValueIsHollowOnlyForAScoreOfYoursOutsideYourTop50(string value, bool hollow, params ChartState[] yours)
    {
        var card = Card(Odin with { Value = value, Yours = yours });

        Assert.Equal(hollow, card.Find(".piu-value").HasAttribute("data-hollow"));
    }

    [Fact]
    public void AListThatIsNotAboutScoresNeverSaysNotPlayed()
    {
        var played = Card(Odin with { Score = null, Value = null });
        var popular = Card(Odin with { Score = null, Value = null, ShowScore = false });

        Assert.Equal("Not played", played.Find(".line").TextContent);
        Assert.Empty(popular.FindAll(".line"));
    }

    private IRenderedComponent<ChartCard> Card(ChartItem item) => RenderComponent<ChartCard>(p => p.Add(c => c.Item, item));
}
