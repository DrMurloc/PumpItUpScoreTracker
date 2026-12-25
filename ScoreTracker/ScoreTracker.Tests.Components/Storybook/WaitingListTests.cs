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
        new("Usage", "First: shapes", "ChartCard"),
        new("Usage", "Passed on another mix", "BorderLegend"),
        new("Usage", "NEONPAD", "Board"),
        new("Layout", "A player’s page and every gap it sets.", "Switch", "Segmented", "PageHead", "PlayerFace", "StatTiles", "SectionHead",
            "ChartCard", "Board"),
        new("Layout", "the tail stays at the far end", "Segmented", "ChartName", "Score", "ValueTag"),
        new("Layout", "The cells share the width", "Segmented", "ChartTile", "ChartCard", "NextStep"),
        new("Layout", "the side goes under the main part", "Segmented", "SectionHead", "ChartRow", "StackBar", "FactRows"),
        new("Layout", "BRACKETS", "PageHead", "Monogram", "Board"),
        new("Panel", "19 more", "Board", "Segmented"),
        new("Panel", "A panel has no color of its own.", "Notice", "DangerForm"),
        new("Panel", "Pick a date and the warning goes.", "TextField", "Segmented", "Notice"),
        new("Panel", "In a dialog, and in another panel", "Segmented"),
        new("Fold", "Console script and CSV", "NumberField", "CopyButton"),
        new("Fold", "5 imports", "Table"),
        new("Fold", "Boxed looks like a panel.", "Checkbox"),
        new("Fold", "What’s inside is asked for once, at the first press.", "Table"),
        new("Fold", "In a list the arrow is at the end of the row.", "Board", "ChartTile"),
        new("Text", "The row opens the chart, so the name may stop at one line.", "ChartRow"),
        new("PageHead", "The crumbs become one step back.", "Segmented", "ChartCard", "PlayerFace", "ChartRow"),
        new("SectionHead", "15,041 to S+", "ChartRow"),
        new("SectionHead", "The page keeps 24 px between its sections.", "Board", "ChartRow", "DensitySwitch", "ChartTile", "ChartCard"),
        new("SectionHead", "It looks the same. HeadingLevel makes it an h3", "DifficultyBubble", "Score", "Board"),
        new("SectionHead", "Filters are under it", "ListBar"),
        new("TextLink", "The line at the top is the page’s address.", "ChartRow", "ChartTile", "PageHead"),
        new("TextLink", "A link on its own can be hit over 44 px.", "Switch"),
        new("TextLink", "The least important one shouts.", "Table"),
        new("Icon", "Press one to copy its name.", "TextField", "EmptyState", "CopyButton"),
        new("Icon", "In a box", "TextField"),
        new("Icon", "These keep their own colors.", "SignInChoices"),
        new("Time", "Drag it back in time, or ahead.", "RangeSlider"),
        new("HelpTip", "The word sorts, the mark explains.", "Table", "ChartName"),
        new("HelpTip", "On the name of a field.", "RangeSlider"),
        new("HelpTip", "The mark is 18 pixels wide", "Table", "PageHead", "ChartCard", "ChoiceChips"),
        new("HelpTip", "One mark explains every number below it.", "SectionHead", "ChartTile"),
        new("Button", "One small thing is asked in place", "ConfirmButton"),
        new("IconButton", "the picture takes a moment to draw", "Panel", "ShareButton", "ChartRow"),
        new("IconButton", "Secondary has a line around it", "TextField"),
        new("IconButton", "Press a bookmark.", "ChartCard"),
        new("IconButton", "See how far each one reaches", "Phones and desktops"),
        new("IconButton", "On a picture", "ChartVideo"),
        new("Dialog", "Anyone can look, and join with one press.", "TextField", "ChoiceCards", "TierSection", "ChartTile"),
        new("Dialog", "Rename this page", "TextField"),
        new("Dialog", "They stay in Bay Area Pump", "TextField"),
        new("Dialog", "The same chart can come twice", "NumberField", "RangeSlider", "ChoiceChips", "Switch"),
        new("Dialog", "The list stays readable beside it", "FilterPanel", "ChoiceChips", "RangeSlider", "ChartTile"),
        new("Dialog", "Every dialog comes up from the bottom, where the thumb is.", "FilterPanel", "PageHead", "ChartCard", "CommentBox"),
        new("Dialog", "Only the body scrolls.", "DifficultyBubble", "Board", "ScoreForm"),
        new("Dialog", "Typed words aren’t lost to a stray press.", "DifficultyBubble", "CommentBox"),
        new("Dialog", "The first dialog makes way and waits", "DifficultyBubble", "Jacket", "Score", "FactRows", "ChartRow", "ScoreForm"),
        new("Dialog", "A corner message can still be pressed", "ListRow", "Toast", "ChartTile", "TextField"),
        new("Dialog", "Not a dialog to ask yes or no", "ConfirmButton"),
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
        new("Notice", "A warning is right above its button.", "Checkbox"),
        new("Notice", "3 charts", "ChartRow"),
        new("Notice", "Say it at the field", "TextField"),
        new("EmptyState", "The list knows which filter is in the way.", "ChartCard", "ListBar"),
        new("EmptyState", "Weekly Charts", "ChartRow"),
        new("EmptyState", "A side panel with nothing in it isn’t drawn", "Segmented", "Board"),
        new("Loading", "Pick how long the server takes.", "Segmented", "ChartCard", "PatienceCard"),
        new("Loading", "See Patience card.", "PatienceCard"),
        new("Loading", "Show the real thing", "Switch", "ChartCard", "ChartTile", "ChartRow", "Board", "StatTiles"),
        new("Loading", "A filter never empties the page.", "Segmented", "ChartRow"),
        new("ListRow", "Press Remove.", "PlayerFace", "ConfirmButton"),
        new("ListRow", "Two icons at most.", "ConfirmButton"),
        new("ListRow", "Everything else is this one.", "Board", "ChartRow", "SettingRow"),
        new("FactRows", "A number to be proud of or to compare", "SettingRow"),
        new("StatTiles", "All 36 singles", "ChartTile"),
        new("HeroNumber", "62.45 to go", "Change", "NextStep"),
        new("Tag", "Weekly chart", "ChartCard"),
        new("Tag", "On a jacket the ground is dark.", "ChartCard", "ChartTile"),
        new("Tag", "The same words three times.", "ChoiceChips", "ListBar"),
        new("Tag", "These two scores aren’t on piugame.com.", "Board"),
        new("CodeBlock", "Go round: save this key", "ConfirmButton"),
        new("CodeBlock", "Pick a language.", "Segmented"),
        new("CodeBlock", "In a field, for all to see", "TextField"),
        new("Score", "Your own, as a link to its page", "OwnScore"),
        new("Score", "On a tile the grade is enough.", "ChartTile", "Table"),
        new("Score", "Press the row: it opens what each of them cost.", "ScoreCost"),
        new("Score", "Small, under a play’s name: first letters for the words.", "ChartRow", "ScoreCost"),
        new("PlayMarks", "A night’s plays.", "ChartRow"),
        new("PlayMarks", "A card has room for the first one.", "ChartCard"),
        new("Change", "A board row draws its own", "Board"),
        new("ValueTag", "The same box on a card, a tile and a row.", "ChartCard", "ChartTile", "ChartRow"),
        new("ValueTag", "A full box counts in your top 50.", "ChartRow"),
        new("ValueTag", "With a plus, it’s what a chart could add.", "ChartCard", "ChartTile", "ChartRow"),
        new("ValueTag", "On Phoenix it has four digits.", "ChartCard", "ChartRow"),
        new("ValueTag", "At the end of the score’s line", "ChartCard"),
        new("DifficultyBubble", "Named after the place it’s in, so a list never has to pick a number.", "ChartRow", "ChartTile", "ChartCard", "ChartHead"),
        new("DifficultyBubble", "On a card, a tile and a row.", "ChartCard", "ChartTile", "ChartRow"),
        new("DifficultyBubble", "One song’s three charts.", "ChartCard", "ChartRow"),
        new("ChartName", "For a table about something else", "Table"),
        new("ChartName", "What a search finds.", "SearchPicker"),
        new("SkillTag", "A card has all of them, core ones first.", "ChartCard"),
        new("SkillTag", "Each opens the charts that have it too.", "ChartHead"),
        new("SkillTag", "A chip with a dot of the same color.", "ChoiceChips"),
        new("SkillTag", "The longest one in Spanish and in French", "ChartCard"),
        new("PlayerName", "The name gives way.", "Board"),
        new("PlaystyleTag", "Ines has played eight charts.", "Board"),
        new("PlaystyleTag", "The column is as wide as its widest word", "Board"),
        new("TitleBadge", "Under a player’s name.", "Board"),
        new("ProgressBar", "Add the charts one by one.", "ChartRow")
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
