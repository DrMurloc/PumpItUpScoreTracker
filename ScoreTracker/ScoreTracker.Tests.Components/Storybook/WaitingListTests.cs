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
        new("Layout", "A player’s page and every gap it sets.", "Switch", "Segmented", "PageHead", "PlayerFace", "StatTiles", "SectionHead",
            "ChartCard", "Board"),
        new("Layout", "the tail stays at the far end", "Segmented", "ChartName", "Score", "ValueTag"),
        new("Layout", "The cells share the width", "Segmented", "ChartTile", "ChartCard", "NextStep"),
        new("Layout", "the side goes under the main part", "Segmented", "SectionHead", "ChartRow", "StackBar", "FactRows"),
        new("Panel", "19 more", "Board", "Segmented"),
        new("Panel", "A panel has no color of its own.", "Notice", "DangerForm"),
        new("Panel", "Pick a date and the warning goes.", "TextField", "Segmented", "Notice"),
        new("Panel", "In a dialog, and in another panel", "Segmented"),
        new("Fold", "Console script and CSV", "NumberField", "CopyButton"),
        new("Fold", "5 imports", "Table"),
        new("Fold", "What’s inside is asked for once, at the first press.", "Table"),
        new("PageHead", "The crumbs become one step back.", "Segmented", "ChartCard", "PlayerFace", "ChartRow"),
        new("SectionHead", "The page keeps 24 px between its sections.", "Board", "ChartRow", "DensitySwitch", "ChartTile", "ChartCard"),
        new("SectionHead", "Filters are under it", "ListBar"),
        new("TextLink", "A link on its own can be hit over 44 px.", "Switch"),
        new("TextLink", "The least important one shouts.", "Table"),
        new("Icon", "Press one to copy its name.", "TextField", "EmptyState", "CopyButton"),
        new("Icon", "These keep their own colors.", "SignInChoices"),
        new("Time", "Drag it back in time, or ahead.", "RangeSlider"),
        new("HelpTip", "The word sorts, the mark explains.", "Table", "ChartName"),
        new("HelpTip", "On the name of a field.", "RangeSlider"),
        new("HelpTip", "The mark is 18 pixels wide", "Table", "PageHead", "ChartCard", "ChoiceChips"),
        new("IconButton", "See how far each one reaches", "Phones and desktops"),
        new("IconButton", "On a picture", "ChartVideo"),
        new("Dialog", "Anyone can look, and join with one press.", "TextField", "ChoiceCards", "TierSection", "ChartTile"),
        new("Dialog", "The same chart can come twice", "NumberField", "RangeSlider", "ChoiceChips", "Switch"),
        new("Dialog", "The list stays readable beside it", "FilterPanel", "ChoiceChips", "RangeSlider", "ChartTile"),
        new("Dialog", "Every dialog comes up from the bottom, where the thumb is.", "FilterPanel", "PageHead", "ChartCard", "CommentBox"),
        new("Dialog", "Only the body scrolls.", "DifficultyBubble", "Board", "ScoreForm"),
        new("Dialog", "Typed words aren’t lost to a stray press.", "DifficultyBubble", "CommentBox"),
        new("Dialog", "The first dialog makes way and waits", "DifficultyBubble", "Jacket", "Score", "FactRows", "ChartRow", "ScoreForm"),
        new("Dialog", "A corner message can still be pressed", "ListRow", "Toast", "ChartTile", "TextField"),
        new("Popover", "Pressed at the right edge.", "RangeSlider", "ChartRow", "PlayMarks"),
        new("Popover", "There’s nothing to save.", "RangeSlider"),
        new("Popover", "Record a score", "ScoreForm"),
        new("Popover", "A press beside it loses nothing.", "RangeSlider", "TextField"),
        new("Menu", "What you rarely do, out of the way.", "Comment", "ConfirmButton"),
        new("Menu", "Pick the same order again and it turns round.", "ListBar", "ChartRow"),
        new("Menu", "A short menu stays small, beside the finger.", "Comment", "ChartHead", "PageHead", "ChartCard", "ListBar"),
        new("Menu", "Two to pick from: show both", "Segmented"),
        new("ConfirmButton", "The other buttons step aside while it asks.", "DrawBoard"),
        new("ConfirmButton", "Open the three dots and press Delete.", "Comment"),
        new("Toast", "Name this set", "TextField"),
        new("Gate", "Signed out, someone opens a link to /Pumbility.", "SignInChoices"),
        new("Gate", "Haneul sent you this link.", "SignInChoices"),
        new("PatienceCard", "An import counts its pages", "Switch", "SessionResult"),
        new("PatienceCard", "so one row is enough.", "Widget", "WidgetGrid"),
        new("ReconnectCard", "Open it, write something, and drop the connection from in there.", "TextField"),
        new("Dock", "What a press on a chart does", "DrawBoard"),
        new("EmptyState", "The list knows which filter is in the way.", "ChartCard", "ListBar"),
        new("EmptyState", "A side panel with nothing in it isn’t drawn", "Segmented", "Board"),
        new("Loading", "Pick how long the server takes.", "Segmented", "ChartCard", "PatienceCard"),
        new("Loading", "Show the real thing", "Switch", "ChartCard", "ChartTile", "ChartRow", "Board", "StatTiles"),
        new("Loading", "A filter never empties the page.", "Segmented", "ChartRow"),
        new("ListRow", "Everything else is this one.", "Board", "ChartRow", "SettingRow"),
        new("FactRows", "A number to be proud of or to compare", "SettingRow"),
        new("Tag", "The same words three times.", "ChoiceChips", "ListBar"),
        new("CodeBlock", "Pick a language.", "Segmented"),
        new("Score", "On a tile the grade is enough.", "ChartTile", "Table"),
        new("Score", "Press the row: it opens what each of them cost.", "ScoreCost"),
        new("Score", "Small, under a play’s name: first letters for the words.", "ChartRow", "ScoreCost"),
        new("DifficultyBubble", "Named after the place it’s in, so a list never has to pick a number.", "ChartRow", "ChartTile", "ChartCard", "ChartHead"),
        new("ChartName", "For a table about something else", "Table"),
        new("ChartName", "What a search finds.", "SearchPicker"),
        new("SkillTag", "Each opens the charts that have it too.", "ChartHead"),
        new("SkillTag", "A chip with a dot of the same color.", "ChoiceChips"),
        new("Field", "The first form a new player fills in.", "Select", "MixPicker"),
        new("Field", "press the ?", "NumberField"),
        new("Field", "grey, and still easy to read", "Select"),
        new("Field", "A sentence with a number in it, and a button.", "NumberField"),
        new("Field", "As wide as its cell.", "Select", "NumberField"),
        new("Field", "46 letters in Portuguese.", "Select"),
        new("Field", "An error of two lines moves the rest down.", "Segmented"),
        new("Checkbox", "The whole form is on Danger form.", "DangerForm"),
        new("Checkbox", "The form waits for Import scores.", "TextField", "Switch", "SettingRow"),
        new("Checkbox", "Yes, no or either are two chips", "ChoiceChips"),
        new("OwnScore", "A line in it opens that board.", "ChartDetails"),
        new("OwnScore", "Press another one, and these six scores take it.", "PicturePick"),
        new("ChartList", "Change the look or the order", "ListBar", "DensitySwitch"),
        new("ChartList", "8 charts", "ListBar", "DensitySwitch"),
        new("ChartList", "6 charts", "ListBar", "DensitySwitch"),
        new("ChartList", "The chart at the top stays where it was.", "ListBar", "DensitySwitch"),
        new("ChartList", "Clear all is in the bar above it.", "ListBar"),
        new("ChartList", "then change the look", "DensitySwitch"),
        new("FolderPicker", "give it a weight", "NumberField"),
        new("FolderPicker", "With none picked, the ones around your level.", "SettingRow"),
        new("FolderPicker", "A span is a slider", "RangeSlider"),
        new("Board", "Relevant players leaves out who is far from the chart’s level.", "Switch"),
        new("TitleLadder", "What you look for stays bright", "ListBar", "TextField", "Segmented")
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
