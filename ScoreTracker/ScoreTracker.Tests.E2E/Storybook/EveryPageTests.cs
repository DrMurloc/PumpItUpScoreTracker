using ScoreTracker.Storybook;

namespace ScoreTracker.Tests.E2E.Storybook;

[TestCaseOrderer("ScoreTracker.Tests.E2E.Storybook.SelectedVisits", "ScoreTracker.Tests.E2E")]
public sealed class EveryPageTests(EveryPage pages) : IClassFixture<EveryPage>
{
    public static TheoryData<string, int, Engine> Openings()
    {
        var all = new TheoryData<string, int, Engine>();
        foreach (var story in Stories.All)
        foreach (var width in new[] { 1280, 390 })
        foreach (var engine in Enum.GetValues<Engine>())
            all.Add(story.Name.Length > 0 ? story.Name : story.Title, width, engine);
        return all;
    }

    public static TheoryData<string, string, string, int, Engine> WhatOpens()
    {
        var all = new TheoryData<string, string, string, int, Engine>();
        foreach (var (box, page, button) in new[]
                 {
                     ("a dialog", "Dialog", "[commandfor=leave][command=show-modal]"),
                     ("a dialog that only its button closes", "Dialog", "[data-opens=broke] >> nth=0"),
                     ("a dialog with one thing to do", "Dialog", "[data-opens=recap]"),
                     ("a dialog with a number", "Dialog", "[data-opens=going]"),
                     ("a dialog with a key", "Dialog", "main:has(.live:not([inert]) > #key) [data-opens=key]"),
                     ("a dialog with a field", "Dialog", "[commandfor=rename][command=show-modal]"),
                     ("a dialog with a box to write in", "Dialog", "[commandfor=mute][command=show-modal]"),
                     ("a dialog with columns", "Dialog", "[commandfor=draw][command=show-modal]"),
                     ("a dialog in two columns", "Dialog", "[commandfor=whole-chart][command=show-modal]"),
                     ("saved sets", "Dialog", ".live:not([inert]) [commandfor=setups][command=show-modal]"),
                     ("saved sets and a name for one", "Toast", ".live:not([inert]) [commandfor=sets][command=show-modal]"),
                     ("a comment and the connection", "ReconnectCard", ".live:not([inert]) [commandfor=comment][command=show-modal]"),
                     ("a dialog with a comment", "Dialog", ".live:not([inert]) [commandfor=half-a-comment][command=show-modal]"),
                     ("a dialog with a form", "Dialog", ".live:not([inert]) [commandfor=try][command=show-modal]"),
                     ("a board in a dialog", "Dialog", "[commandfor=everyone][command=show-modal]"),
                     ("a chart with its score", "Dialog", ".live:not([inert]) [commandfor=odin][command=show-modal]"),
                     ("a score form", "Popover", "main:has(.live:not([inert]) > #record) [commandfor=record][command=show-modal]"),
                     ("a score form over the dock", "Dock", ".live:not([inert]) [commandfor=record][command=show-modal]"),
                     ("a dialog with boxes to tick", "SettingRow", ".live:not([inert]) [commandfor=pick-peers][command=show-modal]"),
                     ("every mix", "MixPicker", ".live:not([inert]) .piu-mix > .open:visible >> nth=0"),
                     ("what a login asks", "TextField", ".live:not([inert]) .piu-login input[type=checkbox]"),
                     ("the login that connects PIUGAME", "SignInChoices", "main:has(.live:not([inert]) #connect-piugame) .piu-signin > [commandfor=connect-piugame]"),
                     ("filters beside a list", "Dialog", "[commandfor=filters][command=show-modal]"),
                     ("a dialog with a filter to write", "FilterField", ".live:not([inert]) [commandfor=pg-guide][command=show-modal]"),
                     ("a list's filters", "ListBar", ".live:not([inert]) .piu-listbar > .piu-btn:visible >> nth=0"),
                     ("a list's orders", "ListBar", ".live:not([inert]) .order:visible >> nth=0"),
                     ("a list's orders from the dock", "ListBar", "main:has(.pg-panel details[open]) .piu-dock .order:visible >> nth=0"),
                     ("a menu", "Popover", "[popovertarget][aria-label^=More]"),
                     ("a menu with one row picked", "Icon", ".pg-places [popovertarget]"),
                     ("what a play earned", "PlayMarks", ".ex button.piu-earned:visible >> nth=0"),
                     ("your place among your peers", "OwnScore", ".live:not([inert]) .piu-chart button.piu-score:visible >> nth=0"),
                     ("your place on the song with the longest name", "ChartCard", "#tight-places .live:not([inert]) .piu-chart button.piu-score:visible >> nth=0"),
                     ("every folder", "FolderPicker", ".live:not([inert]) .now:visible >> nth=0"),
                     ("a title and who has it", "TitleLadder", ".live:not([inert]) .step:visible >> nth=1"),
                     ("how to read a graph", "GraphCard", "#reading-a-point [data-how]:visible >> nth=0")
                 })
        foreach (var width in new[] { 1280, 390 })
        foreach (var engine in Enum.GetValues<Engine>())
            all.Add(box, page, button, width, engine);
        return all;
    }

    [Theory]
    [Trait("Verifies", "LIB-003")]
    [MemberData(nameof(Openings))]
    public async Task NothingIsWrongWithAPage(string page, int width, Engine engine)
    {
        var opening = new Opening(page, width, engine);

        AssertNothing(opening.ToString(), (await pages.FindingsOfAsync(new Visit(opening))).Wrong);
    }

    [Theory]
    [InlineData("the hard cases", "Button", "#hard-btn", 1280, Engine.Chrome)]
    [InlineData("the hard cases", "Button", "#hard-btn", 390, Engine.Safari)]
    [InlineData("the search", "Button", "#find-btn", 1280, Engine.Chrome)]
    [InlineData("the search", "Button", "#find-btn", 390, Engine.Safari)]
    [InlineData("a help box", "HelpTip", ".pg-two figure:last-child .piu-term", 1280, Engine.Chrome)]
    [InlineData("a help box", "HelpTip", ".pg-two figure:last-child .piu-term", 390, Engine.Safari)]
    [InlineData("the columns", "ChartList", ".live:not([inert]) .piu-columnpicker button:visible >> nth=0", 1280, Engine.Chrome)]
    [InlineData("the columns", "ChartList", ".live:not([inert]) .piu-columnpicker button:visible >> nth=0", 1280, Engine.Safari)]
    [MemberData(nameof(WhatOpens))]
    public async Task NothingIsWrongWithABoxOnceItIsOpen(string box, string page, string button, int width, Engine engine)
    {
        var opening = new Opening(page, width, engine);

        AssertNothing($"{box} on {opening}", (await pages.FindingsOfAsync(new Visit(opening, button))).Wrong);
    }

    private static void AssertNothing(string about, IReadOnlyList<string> wrong)
    {
        Assert.True(wrong.Count == 0, $"{about}:{string.Concat(wrong.Select(each => $"\n  - {each}"))}");
    }
}
