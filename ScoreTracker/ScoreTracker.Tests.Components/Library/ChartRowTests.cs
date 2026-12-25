using Bunit;
using ScoreTracker.Components;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Storybook;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class ChartRowTests : ComponentTestBase
{
    private static readonly ChartItem Odin = SampleScores.On("Odin D23", MixEnum.Phoenix2);

    public ChartRowTests()
    {
        this.RenderStatic();
    }

    [Theory]
    [InlineData("top", ChartState.Top50, ChartState.Passed)]
    [InlineData("passed", ChartState.Passed)]
    [InlineData("elsewhere", ChartState.PassedElsewhere)]
    [InlineData("played", ChartState.Played)]
    [Trait("Verifies", "GAMELIB-004")]
    public void WhatACardSaysWithItsBorderARowSaysWithAShape(string mark, params ChartState[] yours)
    {
        var row = Row(Odin with { Yours = yours });

        Assert.Equal(mark, row.Find(".mine > .piu-mark").GetAttribute("data-is"));
        Assert.False(row.Find(".piu-chartrow").HasAttribute("data-state"));
    }

    [Fact]
    [Trait("Verifies", "GAMELIB-004")]
    public void WithABookmarkToDoIsTheBookmarkAndTheMarkSaysTheNextThing()
    {
        var item = Odin with { Yours = [ChartState.ToDo, ChartState.Top50] };
        var pressed = RenderComponent<ChartRow>(p => p.Add(r => r.Item, item).Add(r => r.OnToDo, _ => { }));

        Assert.Equal("top", pressed.Find(".mine > .piu-mark").GetAttribute("data-is"));
        Assert.Equal("true", pressed.Find(".piu-chartrow > .piu-iconbtn").GetAttribute("aria-pressed"));
        Assert.Equal("todo", Row(item).Find(".mine > .piu-mark").GetAttribute("data-is"));
    }

    [Fact]
    public void ThereIsRoomForAMarkWhereThereCanBeOneAndNoneForAToDoThatHasItsButton()
    {
        Assert.Empty(WithABookmark(ChartState.ToDo).FindAll(".mine"));
        Assert.Empty(WithABookmark(ChartState.None).Find(".mine").Children);
        Assert.Single(Row(Odin with { Yours = [ChartState.ToDo] }).FindAll(".mine > .piu-mark"));
    }

    [Fact]
    public void ItsFactsItsNumberAndWhatIsUnderItStandWhereTheyBelong()
    {
        var row = RenderComponent<ChartRow>(p => p.Add(r => r.Item, Odin with { Note = "Gram" }).Add(r => r.Number, "2").Add(r => r.Facts, ["2:07", "165 BPM"]).Add(r => r.Under, "<b>under</b>").Add(r => r.Joined, true));

        Assert.Equal(("2", "Gram", "under"), (row.Find(".number").TextContent, row.Find(".who > .note").TextContent, row.Find(".under").TextContent.Trim()));
        Assert.Equal(["2:07", "165 BPM"], row.FindAll(".fact").Select(fact => fact.TextContent));
        Assert.True(row.Find(".piu-chartrow").HasAttribute("data-joined"));
    }

    private IRenderedComponent<ChartRow> WithABookmark(params ChartState[] yours) =>
        RenderComponent<ChartRow>(p => p.Add(r => r.Item, Odin with { Yours = yours }).Add(r => r.OnToDo, _ => { }));

    private IRenderedComponent<ChartRow> Row(ChartItem item) => RenderComponent<ChartRow>(p => p.Add(r => r.Item, item));
}
