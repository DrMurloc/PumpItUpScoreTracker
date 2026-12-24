using Bunit;
using ScoreTracker.Storybook;
using Xunit;

namespace ScoreTracker.Tests.Components.Storybook;

public sealed class WaitingListTests : StorybookTestBase
{
    private static readonly IReadOnlyList<Waiting> List =
    [
        new("", "Press anything here: it works.", "HeroNumber", "NextStep", "StatTiles", "GraphCard", "LineGraph", "ChartCard",
            "Board", "Segmented", "DensitySwitch", "ChoiceChips", "Switch", "ChartDetails"),
        new("Usage", "New season", "Tag"),
        new("Usage", "First: shapes", "ChartCard"),
        new("Usage", "Passed on another mix", "BorderLegend"),
        new("Usage", "NEONPAD", "Board"),
        new("Usage", "220 high", "DifficultyBubble", "PlayerFace"),
        new("Link", "The line at the top is the page’s address.", "ChartRow", "ChartTile", "PageHead"),
        new("Link", "A link on its own can be hit over 44 px.", "Switch"),
        new("Link", "Your invite:", "Panel", "Notice"),
        new("Link", "The least important one shouts.", "Table"),
        new("Icon", "Press one to copy its name.", "TextField", "EmptyState", "CopyButton"),
        new("Icon", "After them: it opens", "Menu"),
        new("Icon", "In a box", "TextField"),
        new("Icon", "Five pages, five pictures.", "Menu"),
        new("Icon", "These keep their own colors.", "SignInChoices"),
        new("Button", "One small thing is asked in place", "ConfirmButton"),
        new("Button", "a link still works", "ReconnectCard"),
        new("Button", "Without a connection the main one says that by itself.", "ReconnectCard"),
        new("Button", "The main one is last, where the thumb is.", "Dialog"),
        new("IconButton", "the picture takes a moment to draw", "Panel", "ShareButton", "ChartRow"),
        new("IconButton", "Secondary has a line around it", "TextField"),
        new("IconButton", "Press a bookmark.", "ChartCard"),
        new("IconButton", "See how far each one reaches", "Sizes"),
        new("IconButton", "On a picture", "ChartVideo"),
        new("IconButton", "Protect and Veto only exist in a draw.", "ChartName")
    ];

    private readonly Dictionary<string, string> _pages = new();

    [Fact]
    public void NothingWaitsForAComponentThatIsThere()
    {
        Assert.Empty(List.Select(Problem).Where(problem => problem != null));
    }

    [Fact]
    public void WhatWaitsIsFoundOnceItsComponentIsThereOrItIsOnThePage()
    {
        Assert.StartsWith("Button waits with “Nowhere on the page” for Icon, and that's there now",
            Problem(new Waiting("Button", "Nowhere on the page", "Icon")));
        Assert.StartsWith("Button shows “One solid button on a screen”",
            Problem(new Waiting("Button", "One solid button on a screen", "Dialog")));
        Assert.Null(Problem(new Waiting("Button", "Nowhere on the page", "Icon", "Dialog")));
    }

    private string? Problem(Waiting waiting)
    {
        if (!_pages.TryGetValue(waiting.Page, out var text))
            _pages[waiting.Page] = text = WordsOf(Open(waiting.Page).Find("main").TextContent);
        if (text.Contains(waiting.Words, StringComparison.Ordinal))
            return $"{waiting.Page} shows “{waiting.Words}”: take its line off this list";
        return waiting.For.All(name => Stories.Find(name) != null)
            ? $"{waiting.Page} waits with “{waiting.Words}” for {string.Join(", ", waiting.For)}, and that's there now: bring it to the page as the mock has it, and take its line off this list"
            : null;
    }

    private sealed record Waiting(string Page, string Words, params string[] For);
}
