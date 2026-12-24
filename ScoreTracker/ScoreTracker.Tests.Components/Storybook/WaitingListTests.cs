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
        new("Layout", "A player’s page and every gap it sets.", "Switch", "Segmented", "PageHead", "PlayerFace", "StatTiles", "SectionHead",
            "ChartCard", "Board"),
        new("Layout", "the tail stays at the far end", "Segmented", "ChartName", "Score", "ValueTag"),
        new("Layout", "A picture beside a paragraph", "Jacket", "PlayerFace"),
        new("Layout", "24 says it by itself.", "SectionHead", "ListRow"),
        new("Layout", "The cells share the width", "Segmented", "ChartTile", "ChartCard", "NextStep"),
        new("Layout", "the side goes under the main part", "Segmented", "SectionHead", "ChartRow", "StackBar", "FactRows"),
        new("Layout", "BRACKETS", "PageHead", "Monogram", "Board"),
        new("Panel", "19 more", "Board", "Segmented"),
        new("Panel", "The first scores land here when the first week closes.", "EmptyState"),
        new("Panel", "A panel has no color of its own.", "Notice", "DangerForm"),
        new("Panel", "Pick a date and the warning goes.", "TextField", "Segmented", "Notice"),
        new("Panel", "No rivals yet", "EmptyState"),
        new("Panel", "In a dialog, and in another panel", "Segmented", "Dialog"),
        new("Text", "The row opens the chart, so the name may stop at one line.", "ChartRow"),
        new("Text", "Luzia", "PlayerName"),
        new("Text", "It reads the same on every song.", "Jacket"),
        new("TextLink", "The line at the top is the page’s address.", "ChartRow", "ChartTile", "PageHead"),
        new("TextLink", "A link on its own can be hit over 44 px.", "Switch"),
        new("TextLink", "didn’t accept your saved password", "Notice"),
        new("TextLink", "The least important one shouts.", "Table"),
        new("Icon", "Press one to copy its name.", "TextField", "EmptyState", "CopyButton"),
        new("Icon", "After them: it opens", "Menu"),
        new("Icon", "In a box", "TextField"),
        new("Icon", "Five pages, five pictures.", "Menu"),
        new("Icon", "These keep their own colors.", "SignInChoices"),
        new("HelpTip", "What each is worth comes from its level", "HeroNumber", "DifficultyBubble", "GameArt"),
        new("HelpTip", "Each is written once and says the same on every page.", "DifficultyBubble", "GameArt"),
        new("HelpTip", "The word sorts, the mark explains.", "Table", "ChartName"),
        new("HelpTip", "On the name of a field.", "RangeSlider"),
        new("HelpTip", "The mark is 18 pixels wide", "Table", "PageHead", "ChartCard", "Dialog", "ChoiceChips"),
        new("HelpTip", "One mark explains every number below it.", "SectionHead", "ChartTile"),
        new("Button", "One small thing is asked in place", "ConfirmButton"),
        new("Button", "The main one is last, where the thumb is.", "Dialog"),
        new("IconButton", "#2 in your top 50", "ChartName"),
        new("IconButton", "the picture takes a moment to draw", "Panel", "ShareButton", "ChartRow"),
        new("IconButton", "Secondary has a line around it", "TextField"),
        new("IconButton", "Press a bookmark.", "ChartCard"),
        new("IconButton", "See how far each one reaches", "Phones and desktops"),
        new("IconButton", "On a picture", "ChartVideo"),
        new("IconButton", "Protect and Veto only exist in a draw.", "ChartName"),
        new("Loading", "Pick how long the server takes.", "Segmented", "ChartCard", "PatienceCard"),
        new("Loading", "See Patience card.", "PatienceCard"),
        new("Loading", "Show the real thing", "Switch", "ChartCard", "ChartTile", "ChartRow", "Board", "StatTiles"),
        new("Loading", "A filter never empties the page.", "Segmented", "ChartRow")
    ];

    private readonly Dictionary<string, string> _pages = new();

    [Fact]
    public void NothingWaitsForAComponentThatIsThere()
    {
        Problems.None(List.Select(Problem));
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
