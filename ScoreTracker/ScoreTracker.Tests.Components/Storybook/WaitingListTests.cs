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
        new("Layout", "the side goes under the main part", "Segmented", "SectionHead", "ChartRow", "StackBar", "FactRows"),
        new("Panel", "A panel has no color of its own.", "Notice", "DangerForm"),
        new("Fold", "Console script and CSV", "NumberField", "CopyButton"),
        new("Fold", "5 imports", "Table"),
        new("Fold", "What’s inside is asked for once, at the first press.", "Table"),
        new("SectionHead", "Filters are under it", "ListBar"),
        new("TextLink", "The least important one shouts.", "Table"),
        new("Icon", "These keep their own colors.", "SignInChoices"),
        new("HelpTip", "The word sorts, the mark explains.", "Table", "ChartName"),
        new("HelpTip", "The mark is 18 pixels wide", "Table", "PageHead", "ChartCard", "ChoiceChips"),
        new("IconButton", "See how far each one reaches", "Phones and desktops"),
        new("IconButton", "On a picture", "ChartVideo"),
        new("Dialog", "The same chart can come twice", "NumberField", "RangeSlider", "ChoiceChips", "Switch"),
        new("Dialog", "The list stays readable beside it", "FilterPanel", "ChoiceChips", "RangeSlider", "ChartTile"),
        new("Dialog", "Every dialog comes up from the bottom, where the thumb is.", "FilterPanel", "PageHead", "ChartCard", "CommentBox"),
        new("Dialog", "Only the body scrolls.", "DifficultyBubble", "Board", "ScoreForm"),
        new("Dialog", "Typed words aren’t lost to a stray press.", "DifficultyBubble", "CommentBox"),
        new("Dialog", "The first dialog makes way and waits", "DifficultyBubble", "Jacket", "Score", "FactRows", "ChartRow", "ScoreForm"),
        new("Popover", "Record a score", "ScoreForm"),
        new("Menu", "What you rarely do, out of the way.", "Comment", "ConfirmButton"),
        new("Menu", "Pick the same order again and it turns round.", "ListBar", "ChartRow"),
        new("Menu", "A short menu stays small, beside the finger.", "Comment", "ChartHead", "PageHead", "ChartCard", "ListBar"),
        new("ConfirmButton", "The other buttons step aside while it asks.", "DrawBoard"),
        new("ConfirmButton", "Open the three dots and press Delete.", "Comment"),
        new("Gate", "Signed out, someone opens a link to /Pumbility.", "SignInChoices"),
        new("Gate", "Haneul sent you this link.", "SignInChoices"),
        new("PatienceCard", "so one row is enough.", "Widget", "WidgetGrid"),
        new("Dock", "What a press on a chart does", "DrawBoard"),
        new("EmptyState", "The list knows which filter is in the way.", "ChartCard", "ListBar"),
        new("Tag", "The same words three times.", "ChoiceChips", "ListBar"),
        new("Score", "On a tile the grade is enough.", "ChartTile", "Table"),
        new("Score", "Press the row: it opens what each of them cost.", "ScoreCost"),
        new("Score", "Small, under a play’s name: first letters for the words.", "ChartRow", "ScoreCost"),
        new("DifficultyBubble", "Named after the place it’s in, so a list never has to pick a number.", "ChartRow", "ChartTile", "ChartCard", "ChartHead"),
        new("ChartName", "For a table about something else", "Table"),
        new("ChartName", "What a search finds.", "SearchPicker"),
        new("SkillTag", "Each opens the charts that have it too.", "ChartHead"),
        new("Field", "press the ?", "NumberField"),
        new("Field", "A sentence with a number in it, and a button.", "NumberField"),
        new("Field", "As wide as its cell.", "Select", "NumberField"),
        new("Checkbox", "The whole form is on Danger form.", "DangerForm"),
        new("Segmented", "Which one to use", "Tabs or segments"),
        new("Tabs", "Bar or no bar for this one?", "CommentThread"),
        new("Tabs", "has the whole answer.", "Tabs or segments"),
        new("ChoiceChips", "Four that look alike", "ListBar"),
        new("ChoiceCards", "see which of your scores glow", "NumberField"),
        new("SettingRow", "These wait for one Save", "SaveBar"),
        new("Select", "No box, and its name in front.", "ListBar"),
        new("RangeSlider", "Let them type it: NumberField", "NumberField"),
        new("MixPicker", "Change the name, then pick another mix.", "SaveBar"),
        new("OwnScore", "A line in it opens that board.", "ChartDetails"),
        new("OwnScore", "Press another one, and these six scores take it.", "PicturePick"),
        new("ChartList", "Change the look or the order", "ListBar", "DensitySwitch"),
        new("ChartList", "8 charts", "ListBar", "DensitySwitch"),
        new("ChartList", "6 charts", "ListBar", "DensitySwitch"),
        new("ChartList", "90 charts", "ListBar"),
        new("ChartList", "Clear all is in the bar above it.", "ListBar"),
        new("FolderPicker", "give it a weight", "NumberField"),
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
