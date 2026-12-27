using Bunit;
using ScoreTracker.Components;
using ScoreTracker.Storybook;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class SwipeBoardsTests : ComponentTestBase
{
    public SwipeBoardsTests()
    {
        this.RenderInteractive();
    }

    [Fact]
    public void EveryBoardIsThereAndTheOnesBesideTheOpenOneLieAtItsSides()
    {
        var boards = Boards(SampleWeek.Keys, "s21");

        Assert.Equal(SampleWeek.Keys.Select(key => $"Board of {key.Id}"), boards.FindAll("[role=tabpanel]").Select(board => board.TextContent));
        Assert.Equal(["d22 before", "s21 now", "d21 after"], Lying(boards));
        Assert.Equal(("Digitalis, Single 21", "week-s21"), (boards.Find("[data-pos=now]").GetAttribute("aria-label"), boards.Find("[data-pos=now]").Id));
    }

    [Theory]
    [Trait("Verifies", "GAMELIB-019")]
    [InlineData("s21", "d23 before,s21 now,d21 after")]
    [InlineData("s20", "d21 before,s20 now,s19 after")]
    [InlineData("d16", "s17 before,d16 now")]
    public void WhatIsSwitchedOffIsNotBesideTheOpenOne(string open, string lying)
    {
        Assert.Equal(lying.Split(','), Lying(Boards(SampleWeek.KeysOfRivals, open)));
    }

    [Fact]
    public void WithEveryChartSwitchedOffNoneIsPassedBy()
    {
        Assert.Equal(["d22 before", "s21 now", "d21 after"], Lying(Boards(SampleWeek.Keys.Select(key => key with { Off = true }).ToArray(), "s21")));
    }

    private static string[] Lying(IRenderedFragment boards) => boards.FindAll("[data-pos]").Select(board => $"{board.GetAttribute("data-key")} {board.GetAttribute("data-pos")}").ToArray();

    private IRenderedComponent<SwipeBoards> Boards(IReadOnlyList<DeckKey> keys, string open) =>
        RenderComponent<SwipeBoards>(p => p.Add(b => b.Deck, "week").Add(b => b.Keys, keys).Add(b => b.Open, open).Add(b => b.ChildContent, key => $"Board of {key.Id}"));
}
