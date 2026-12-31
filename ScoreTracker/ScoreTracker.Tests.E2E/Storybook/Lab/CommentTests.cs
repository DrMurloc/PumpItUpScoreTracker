using Microsoft.Playwright;
using ScoreTracker.Storybook;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E.Storybook.Lab;

public sealed class CommentTests(StorybookFixture storybook) : LabTest(storybook)
{
    private const string ASentence = "Stand a little further back than feels right and keep your knees soft. ";
    private const string Question = "#chart > .foot > .ask";

    private static readonly LocatorAssertionsToBeInViewportOptions Whole = new() { Ratio = 1 };

    private ILocator Words => Page.Locator(".room textarea");

    private ILocator Send => Page.Locator(".room [data-send]");

    private ILocator Count => Page.Locator(".room .count");

    private ILocator FirstLine => Page.Locator(".room > button.piu-commentbox");

    private ILocator Leave => Page.Locator(".leave:visible");

    [Theory]
    [InlineData(Engine.Chrome)]
    [Trait("Verifies", "CHARTKIT-006")]
    public async Task ACommentThatIsRefusedKeepsItsWordsAndOnceItIsSentTheyStayGone(Engine engine)
    {
        await OpenAsync("LiveTalks", engine);
        await OpenDialogAsync("chart");
        var words = $"{string.Concat(Enumerable.Repeat(ASentence, 6))[..399]}.";
        await Words.ClickAsync();
        await Page.Keyboard.InsertTextAsync(words);

        await Send.ClickAsync();

        await Expect(Page.Locator(".room .error")).ToHaveTextAsync(SampleComments.Refused);
        await RedrawAsync();
        await Expect(Words).ToHaveValueAsync(words);
        await Words.PressAsync("End");
        await Page.Keyboard.TypeAsync(" Go.");
        await Expect(Page.Locator(".room .error")).ToHaveCountAsync(0);
        await Expect(Send).ToBeVisibleAsync();
        Server.Waits();
        await Page.Keyboard.PressAsync("Control+Enter");
        await Server.IsAskedAsync();
        Line.Hold(onlyWhatIsSent: true);
        await Words.BlurAsync();
        Server.Answers();
        await Expect(Page.Locator(".piu-comment[data-new]")).ToBeFocusedAsync();
        await Expect(Page.Locator(".piu-comment[data-new] .cut")).ToHaveTextAsync($"{words} Go.");
        await Expect(Words).ToHaveValueAsync("");
        Line.LetGo();
        await RedrawAsync();
        await Expect(Words).ToHaveValueAsync("");
        await Expect(Send).ToBeHiddenAsync();
        await Expect(Box("acts")).ToHaveTextAsync("Post 400. Post 404.");
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [Trait("Verifies", "CHARTKIT-006")]
    public async Task OneThatIsTooLongStaysWholeAndCanNotBeSentBeforeTheServerHearsOfIt(Engine engine)
    {
        await OpenAsync("LiveTalks", engine);
        await OpenDialogAsync("chart");
        await Words.ClickAsync();
        await Expect(Send).ToHaveAttributeAsync("aria-disabled", "true");
        Line.Hold();
        await Page.Keyboard.InsertTextAsync(new string('a', 520));

        await Expect(Count).ToHaveTextAsync("20 over");
        await Page.Keyboard.PressAsync("Control+Enter");
        await Expect(Send).ToHaveAttributeAsync("aria-disabled", "true");
        for (var i = 0; i < 20; i++) await Page.Keyboard.PressAsync("Backspace");
        await Expect(Count).ToHaveTextAsync("0 left");
        await Expect(Send).Not.ToHaveAttributeAsync("aria-disabled", "true");
        Line.LetGo();

        await Send.ClickAsync();
        await Expect(Box("acts")).ToHaveTextAsync("Post 500.");
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    [Trait("Verifies", "CHARTKIT-006")]
    public async Task TheRulesStandInTheThreadAndLeaveWhatWasWritten(Engine engine)
    {
        await OpenAsync("LiveFirstWords", engine);
        await OpenDialogAsync("chart");
        await FirstLine.ClickAsync();
        await Expect(Page.Locator(".piu-commentrules > .title")).ToBeFocusedAsync();
        await Expect(Page.Locator("dialog:modal")).ToHaveCountAsync(1);

        await Page.Locator(".piu-commentrules").GetByText("Cancel").ClickAsync();
        await Expect(FirstLine).ToBeFocusedAsync();
        await Page.Keyboard.PressAsync("Enter");
        await Expect(Button("Continue")).ToBeDisabledAsync();
        await Page.Locator(".piu-commentrules input").Nth(0).CheckAsync();
        await Page.Locator(".piu-commentrules input").Nth(1).CheckAsync();
        await Button("Continue").ClickAsync();

        await Expect(Words).ToBeFocusedAsync();
        await Expect(Page.Locator(".room .whom")).ToHaveTextAsync("Posting to Public as NIGHTJAR");
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    [Trait("Verifies", "CHARTKIT-006")]
    public async Task TheRulesAReplyAsksForLeadToItsBoxAndEveryCancelBackToReply(Engine engine)
    {
        await OpenAsync("LiveFirstWords", engine);
        await OpenDialogAsync("chart");
        var reply = Page.Locator("[data-reply]").First;
        await reply.ClickAsync();
        await Expect(Page.Locator(".piu-comment > .piu-commentrules > .title")).ToBeFocusedAsync();
        Assert.True(await Page.Locator(".piu-comment > .piu-commentrules").EvaluateAsync<bool>("rules => rules.getBoundingClientRect().left === rules.parentElement.querySelector(':scope > .say').getBoundingClientRect().left"));
        await Page.Locator(".piu-commentrules").GetByText("Cancel").ClickAsync();
        await Expect(reply).ToBeFocusedAsync();

        await Page.Keyboard.PressAsync("Enter");
        foreach (var tick in new[] { 0, 1 }) await Page.Locator(".piu-commentrules input").Nth(tick).CheckAsync();
        await Button("Continue").ClickAsync();
        await Expect(Page.Locator(".piu-comment > form textarea")).ToBeFocusedAsync();
        await Page.Locator(".piu-comment > form [data-cancel]").ClickAsync();
        await Expect(reply).ToBeFocusedAsync();
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    [Trait("Verifies", "CHARTKIT-006")]
    [Trait("Verifies", "LIB-007")]
    public async Task WordsAskBeforeTheyAreLostWhateverStandsInTheBoxsPlace(Engine engine)
    {
        await OpenAsync("LiveFirstWords", engine);
        await OpenDialogAsync("chart");
        await PickAudienceAsync("Notes");
        await Expect(Words).ToBeVisibleAsync();
        await Words.ClickAsync();
        await Page.Keyboard.TypeAsync("Left foot fi");

        await PickAudienceAsync("Public");
        await Expect(FirstLine).ToContainTextAsync("Left foot fi");
        await ExpectItAsksAsync();
        await FirstLine.ClickAsync();
        await Expect(Page.Locator(".piu-commentrules > .title")).ToBeFocusedAsync();
        await ExpectItAsksAsync();
        foreach (var tick in await Page.Locator(".piu-commentrules input").AllAsync()) await tick.CheckAsync();
        await Button("Continue").ClickAsync();
        await Expect(Words).ToBeFocusedAsync();
        await Expect(Words).ToHaveValueAsync("Left foot fi");
        await ExpectItAsksAsync();

        await PickAudienceAsync("Friday Bracket");
        await Expect(Page.Locator(".room [data-shut]")).ToBeVisibleAsync();
        await Expect(Words).ToBeHiddenAsync();
        await ExpectItAsksAsync();
        await PickAudienceAsync("Public");
        await Expect(Words).ToHaveValueAsync("Left foot fi");
        await Expect(Send).ToBeVisibleAsync();
        await ExpectItAsksAsync();

        await Page.Keyboard.PressAsync("Escape");
        await Button("Discard").ClickAsync();
        await ExpectClosedAsync("chart");
        await OpenDialogAsync("chart");
        await Expect(Words).ToHaveValueAsync("");
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task ALinkNobodyCheckedAsksInTheCommentHoweverItIsPressed(Engine engine)
    {
        await OpenAsync("LiveTalks", engine);
        var opened = new List<string>();
        Page.Context.Page += (_, page) => opened.Add(page.Url);
        await OpenDialogAsync("chart");
        var link = Page.Locator("a[data-unchecked]").First;
        Line.Hold();

        foreach (var button in new[] { MouseButton.Middle, MouseButton.Left })
        {
            await link.ClickAsync(new LocatorClickOptions { Button = button });
            await Expect(Leave.Locator(".to")).ToHaveTextAsync("stepnotes.example.com");
            await Expect(Leave.Locator("[data-stay]")).ToBeFocusedAsync();
            await Page.Keyboard.PressAsync("Escape");
            await Expect(Leave).ToHaveCountAsync(0);
            await Expect(link).ToBeFocusedAsync();
            await ExpectOpenAsync("chart");
        }

        await Page.Keyboard.PressAsync("Enter");
        await Expect(Leave).ToHaveCountAsync(1);
        await Page.Locator("a[data-unchecked]").Nth(1).ClickAsync();
        await Expect(Leave.Locator(".to")).ToHaveTextAsync("other.example.org");
        Assert.Empty(opened);

        var other = await Page.RunAndWaitForPopupAsync(() => Leave.Locator("[data-go]").ClickAsync());
        await Expect(other).ToHaveURLAsync("http://other.example.org/x");
        await Expect(Leave).ToHaveCountAsync(0);
        await other.CloseAsync();
        Line.LetGo();
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task WhatOpensInACommentTakesTheFocusAndGivesItBack(Engine engine)
    {
        await OpenAsync("LiveTalks", engine);
        await OpenDialogAsync("chart");
        var theirs = Page.Locator(".piu-comment", new PageLocatorOptions { HasText = "I drew my feet" });
        var mine = Page.Locator(".piu-comment", new PageLocatorOptions { HasText = "ten perfects" });

        await theirs.Locator("[data-reply]").ClickAsync();
        await Expect(theirs.Locator("textarea")).ToBeFocusedAsync();
        await theirs.Locator("[data-cancel]").ClickAsync();
        await Expect(theirs.Locator("[data-reply]")).ToBeFocusedAsync();

        await PickAsync(theirs, "Report");
        await Expect(theirs.Locator("input[type=radio]").First).ToBeFocusedAsync();
        await theirs.GetByText("Off topic").ClickAsync();
        await theirs.Locator("[type=submit]").ClickAsync();
        await Expect(theirs.Locator(".thanks")).ToBeFocusedAsync();
        await Expect(Box("acts")).ToHaveTextAsync("Report 0.");

        await PickAsync(mine, "Edit");
        var box = Page.Locator(".say textarea");
        await Expect(box).ToBeFocusedAsync();
        await Expect(box).ToHaveValueAsync("Shoes. Always. Barefoot costs me ten perfects a run.");
        await Page.Locator(".say [data-cancel]").ClickAsync();
        await Expect(mine.Locator("[popovertarget]")).ToBeFocusedAsync();
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [Trait("Verifies", "LIB-007")]
    [Trait("Verifies", "CHARTKIT-006")]
    public async Task OnlyWordsThatWerentSentAskBeforeTheDialogCloses(Engine engine)
    {
        await OpenAsync("LiveTalks", engine);
        await OpenDialogAsync("chart");
        await Page.Locator(".who label").Nth(1).ClickAsync();
        await Page.Locator(".who label").Nth(0).ClickAsync();
        await Page.Locator(".how .piu-seg label").Nth(0).ClickAsync();
        await Expect(Page.Locator(".piu-comments > .piu-comment").First).ToContainTextAsync("My first 26");
        await Page.Keyboard.PressAsync("Escape");
        await ExpectClosedAsync("chart");

        await OpenDialogAsync("chart");
        await Page.Locator("[data-reply]").First.ClickAsync();
        await Expect(Page.Locator(".piu-comment textarea")).ToBeFocusedAsync();
        await Page.Keyboard.TypeAsync("Half a sen");
        await Page.Keyboard.PressAsync("Escape");
        await Expect(Page.Locator(Question)).ToContainTextAsync("Discard this comment?");
        await Button("Keep editing").ClickAsync();
        await Expect(Page.Locator(".piu-comment textarea")).ToHaveValueAsync("Half a sen");
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task TheCommentYouCameForIsInViewAndALongOneOpens(Engine engine)
    {
        await OpenAsync("LiveReport", engine, phone: true);
        await OpenDialogAsync("chart");
        await Expect(Page.Locator("[data-came]")).ToBeInViewportAsync(Whole);
        await Expect(Page.Locator("[data-came] .cut")).ToHaveTextAsync("Selling two hard pads, barely used. Write to me.");
        await Expect(Page.Locator("[data-all]:visible")).ToHaveCountAsync(0);

        await Page.Locator("#chart > .body").EvaluateAsync("body => { body.scrollTop = 0; }");
        await Expect(Page.Locator("[data-came]")).Not.ToBeInViewportAsync(Whole);
        await Page.Keyboard.PressAsync("Escape");
        await ExpectClosedAsync("chart");
        await Button("Move on").ClickAsync();
        await Button("Come for it").ClickAsync();
        await Expect(Button("Move on")).ToBeVisibleAsync();
        await OpenDialogAsync("chart");
        await Expect(Page.Locator("[data-came]")).ToBeInViewportAsync(Whole);

        await Page.Locator(".who select").SelectOptionAsync(new SelectOptionValue { Label = "Public" });
        var all = Page.Locator("[data-all]:visible");
        await Expect(all).ToHaveCountAsync(1);
        var cut = Page.Locator(".words", new PageLocatorOptions { HasText = "in the order I learned it" }).Locator(".cut");
        Assert.True(await IsCutAsync());
        await all.ClickAsync();
        await Expect(all).ToHaveCountAsync(0);
        Assert.False(await IsCutAsync());

        Task<bool> IsCutAsync() => cut.EvaluateAsync<bool>("cut => cut.scrollHeight > cut.clientHeight + 1");
    }

    [Theory]
    [InlineData(Engine.Chrome)]
    public async Task ShowingMoreGoesOnFromTheFirstNewOne(Engine engine)
    {
        await OpenAsync("LiveTalks", engine);
        await OpenDialogAsync("chart");
        await Button("Show more comments").FocusAsync();
        await Page.Keyboard.PressAsync("Enter");

        await Expect(Page.Locator(".piu-comments > .piu-comment").Nth(6).Locator("a[href], button").First).ToBeFocusedAsync();
    }

    private Task PickAudienceAsync(string name) => Page.Locator(".who label", new PageLocatorOptions { HasText = name }).ClickAsync();

    private async Task ExpectItAsksAsync()
    {
        await Page.Keyboard.PressAsync("Escape");
        await Expect(Page.Locator(Question)).ToContainTextAsync("Discard this comment?");
        await Button("Keep editing").ClickAsync();
        await Expect(Button("Keep editing")).ToBeHiddenAsync();
    }

    private async Task PickAsync(ILocator comment, string row)
    {
        await comment.Locator("[popovertarget]").ClickAsync();
        await Page.Locator(".piu-menu:popover-open").GetByText(row).ClickAsync();
    }
}
