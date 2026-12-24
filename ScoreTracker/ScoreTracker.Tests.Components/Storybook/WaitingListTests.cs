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
        new("", "Rename this page", "TextField"),
        new("", "In your PUMBILITY top 50", "PlayMarks"),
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
        new("Panel", "In a dialog, and in another panel", "Segmented"),
        new("Text", "The row opens the chart, so the name may stop at one line.", "ChartRow"),
        new("Text", "Luzia", "PlayerName"),
        new("Text", "It reads the same on every song.", "Jacket"),
        new("TextLink", "The line at the top is the page’s address.", "ChartRow", "ChartTile", "PageHead"),
        new("TextLink", "A link on its own can be hit over 44 px.", "Switch"),
        new("TextLink", "didn’t accept your saved password", "Notice"),
        new("TextLink", "The least important one shouts.", "Table"),
        new("Icon", "Press one to copy its name.", "TextField", "EmptyState", "CopyButton"),
        new("Icon", "In a box", "TextField"),
        new("Icon", "These keep their own colors.", "SignInChoices"),
        new("HelpTip", "What each is worth comes from its level", "HeroNumber", "DifficultyBubble", "GameArt"),
        new("HelpTip", "Each is written once and says the same on every page.", "DifficultyBubble", "GameArt"),
        new("HelpTip", "The word sorts, the mark explains.", "Table", "ChartName"),
        new("HelpTip", "On the name of a field.", "RangeSlider"),
        new("HelpTip", "The mark is 18 pixels wide", "Table", "PageHead", "ChartCard", "ChoiceChips"),
        new("HelpTip", "One mark explains every number below it.", "SectionHead", "ChartTile"),
        new("Button", "One small thing is asked in place", "ConfirmButton"),
        new("IconButton", "#2 in your top 50", "ChartName"),
        new("IconButton", "the picture takes a moment to draw", "Panel", "ShareButton", "ChartRow"),
        new("IconButton", "Secondary has a line around it", "TextField"),
        new("IconButton", "Press a bookmark.", "ChartCard"),
        new("IconButton", "See how far each one reaches", "Phones and desktops"),
        new("IconButton", "On a picture", "ChartVideo"),
        new("IconButton", "Protect and Veto only exist in a draw.", "ChartName"),
        new("Dialog", "Anyone can look, and join with one press.", "TextField", "ChoiceCards", "TierSection", "ChartTile"),
        new("Dialog", "Rename this page", "TextField"),
        new("Dialog", "They stay in Bay Area Pump", "TextField"),
        new("Dialog", "The same chart can come twice", "NumberField", "RangeSlider", "ChoiceChips", "Switch"),
        new("Dialog", "The list stays readable beside it", "FilterPanel", "ChoiceChips", "RangeSlider", "ChartTile"),
        new("Dialog", "Every dialog comes up from the bottom, where the thumb is.", "FilterPanel", "PageHead", "ChartCard", "CommentBox"),
        new("Dialog", "Only the body scrolls.", "DifficultyBubble", "Board", "ScoreForm"),
        new("Dialog", "Typed words aren’t lost to a stray press.", "DifficultyBubble", "CommentBox"),
        new("Dialog", "The first dialog makes way and waits", "DifficultyBubble", "Jacket", "Score", "FactRows", "ChartRow", "ScoreForm"),
        new("Dialog", "It opens at once, with its title, and fills in.", "DifficultyBubble"),
        new("Dialog", "A corner message can still be pressed", "ListRow", "Toast", "ChartTile", "TextField"),
        new("Dialog", "A key for Combo Counter", "CodeBlock"),
        new("Dialog", "This account is scheduled for deletion", "HeroNumber"),
        new("Dialog", "Not a dialog to ask yes or no", "ConfirmButton"),
        new("Dialog", "News waits its turn", "Notice"),
        new("Popover", "Your score on Odin, pressed.", "OwnScore", "ChartCard"),
        new("Popover", "Pressed at the right edge.", "RangeSlider", "ChartRow", "PlayMarks"),
        new("Popover", "Press a row’s marks, then scroll.", "ChartRow", "PlayMarks"),
        new("Popover", "There’s nothing to save.", "RangeSlider"),
        new("Popover", "982,276", "OwnScore"),
        new("Popover", "Record a score", "ScoreForm"),
        new("Popover", "A press beside it loses nothing.", "RangeSlider", "TextField"),
        new("Menu", "What you rarely do, out of the way.", "Comment", "ConfirmButton"),
        new("Menu", "Pick the same order again and it turns round.", "ListBar", "ChartRow"),
        new("Menu", "In the top bar every row is a link", "AppBar"),
        new("Menu", "A short menu stays small, beside the finger.", "Comment", "ChartHead", "PageHead", "ChartCard", "ListBar"),
        new("Menu", "Two to pick from: show both", "Segmented"),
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
        Assert.Null(Problem(new Waiting("Button", "Nowhere on the page", "Icon", "NotThereYet")));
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
