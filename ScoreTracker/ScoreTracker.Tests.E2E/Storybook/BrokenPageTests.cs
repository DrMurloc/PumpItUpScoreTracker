using Microsoft.Playwright;

namespace ScoreTracker.Tests.E2E.Storybook;

public sealed class BrokenPageTests(EveryPage pages) : IClassFixture<EveryPage>
{
    private const string Line = "A line of words that is longer than any example is wide, so that it runs out of the one it stands in on a phone, on a laptop and on the widest screen there is";

    private static readonly string Tints = """<style>[data-tint="6"] { color: var(--mix-bg) }</style>""" + string.Concat(Enumerable.Range(0, 7).Select(tint => $"""<b data-tint="{tint}">Tint {tint}</b> """));

    private static readonly string[] Fine =
    [
        """<p style="width: 90px; white-space: nowrap; overflow: hidden; text-overflow: ellipsis">Ends in dots, as it should</p>""",
        """<p style="width: 90px; white-space: nowrap; overflow: hidden; mask-image: linear-gradient(90deg, #000, transparent)">Fades out, as it should</p>""",
        """<div style="width: 100%"><p style="position: relative; width: 60px; height: 24px; border: 1px solid"><b style="position: absolute; left: 40px; white-space: nowrap">Placed there</b></p></div>""",
        """<label style="padding: 12px"><input type="checkbox"><img alt="Perfect Game" src="https://piuimages.example/plates/pg.png"></label>""",
        """<button style="padding: 8px"><svg width="16" height="16"><title>Save</title></svg></button>""",
        """<p style="cursor: pointer"><a href="#sizes">NIGHTJAR</a></p>""",
        """<span role="group" aria-label="Levels" onkeydown="if (event.key === 'ArrowRight') event.target.nextElementSibling.focus()"><button style="padding: 8px">S20</button><button tabindex="-1" style="padding: 8px">S21</button></span>""",
        """<span><input aria-label="Level" value="23" style="height: 32px"><button type="button" tabindex="-1" aria-label="More" style="padding: 8px" onclick="this.previousElementSibling.value = 24">+</button></span>""",
        """
        <span>
          <input role="combobox" aria-label="Song" aria-expanded="true" aria-controls="songs" aria-activedescendant="odin" style="height: 32px" onkeydown="if (event.key === 'ArrowDown') this.setAttribute('aria-activedescendant', 'altale')">
          <span role="listbox" id="songs" aria-label="Songs"><i role="option" id="odin" aria-selected="true" style="cursor: pointer">Odin</i> <i role="option" id="altale" aria-selected="false" style="cursor: pointer">Altale</i></span>
        </span>
        """,
        """
        <span>
          <input role="combobox" aria-label="Chart" aria-expanded="true" aria-controls="charts" aria-activedescendant="stager" value="s" style="height: 32px" onkeydown="if (event.key === 'ArrowDown') this.setAttribute('aria-activedescendant', 'see')">
          <button type="button" class="clear" tabindex="-1" aria-label="Clear" style="padding: 8px" onclick="this.previousElementSibling.value = ''; requestAnimationFrame(() => requestAnimationFrame(() => document.getElementById('charts').replaceChildren()))">x</button>
          <span role="listbox" id="charts" aria-label="Charts"><b role="option" id="stager" aria-selected="true" style="cursor: pointer">Stager</b> <b role="option" id="see" aria-selected="false" style="cursor: pointer">See</b></span>
        </span>
        """,
        """<span aria-hidden="true"><button type="button" tabindex="-1" style="padding: 8px">7</button></span>""",
        """<span class="live"><button data-ask style="padding: 8px">Unban</button></span>"""
    ];

    private static readonly Break[] Breaks =
    [
        new("console.warn('Half a page')", "the console says: Half a page"),
        new("setTimeout(() => { throw new Error('Tripped'); })", "a script failed: ", "Tripped"),
        new("fetch('/nothing.json')", "/nothing.json answered 404"),
        new("fetch('https://example.com/scores').catch(() => { })", "asks the internet for https://example.com/scores"),
        Beside("""<hr style="width: 5000px">""", """sticks out of the window: <hr style="width: 5000px">"""),
        Inside("""<p style="flex: none; width: 600px">Wide</p>""", """sticks out of its example: <p style="flex: none; width: 600px"> “Wide”, under “Sizes”""") with { Only = opening => opening.OnAPhone },
        Inside("""<p style="flex: none; width: 600px">Wide</p>""", """sticks out of its example when it is as wide as a phone: <p style="flex: none; width: 600px"> “Wide”, under “Sizes”""") with { Only = opening => opening.IsWhole },
        Put("#three-kinds .ex-stage", $"""<p style="width: 90px; white-space: nowrap">{Line}</p>""", """sticks out of its example: <p style="width: 90px; white-space: nowrap"> “A line of words that is longer than any …”, under “Three kinds”"""),
        Inside("""<p style="width: 40px; white-space: nowrap; border: 1px solid">Too long</p>""", """its words run out of their box: <p style="width: 40px; white-space: nowrap; border: 1px solid"> “Too long”, under “Sizes”"""),
        Inside("""<p style="width: 90px; white-space: nowrap; overflow: hidden">Cut off before it ends</p>""", """its words are cut off: <p style="width: 90px; white-space: nowrap; overflow: hidden"> “Cut off before it ends”, under “Sizes”"""),
        new("document.querySelector('#icons-and-counts .ex-stage').replaceChildren()", """an example shows nothing: <div class="ex-stage ex-row" lang="en">, under “Icons and counts”"""),
        Inside("""<img alt="Odin" src="data:image/png;base64,AAAA">""", """a picture is missing: <img alt="Odin" src="data:image/png;base64,AAAA">, under “Sizes”"""),
        Inside("""<i id="nav">Twice</i>""", """its id “nav” is on something else too: <i id="nav"> “Twice”, under “Sizes”"""),
        Inside("""<i style="font-size: 8px">Tiny</i>""", """its words are 8 pixels high, and 11 is the least: <i style="font-size: 8px"> “Tiny”, under “Sizes”"""),
        Inside("""<button style="width: 20px; height: 30px">x</button>""", """a finger has only 20 by 30 pixels: <button style="width: 20px; height: 30px"> “x”, under “Sizes”""") with { Only = opening => opening.OnAPhone },
        Inside("""<i style="cursor: pointer">Press</i>""", """can be pressed, and the keyboard never gets to it: <i style="cursor: pointer"> “Press”, under “Sizes”"""),
        Inside("""<p tabindex="0" role="group" aria-label="Songs"><i style="cursor: pointer">Open</i></p>""", """can be pressed, and the keyboard never gets to it: <i style="cursor: pointer"> “Open”, under “Sizes”"""),
        Inside("""<i role="button" style="padding: 24px; cursor: pointer">Press me</i>""", """the Tab key skips it, and no arrow key gets to it: <i role="button" style="padding: 24px; cursor: pointer"> “Press me”, under “Sizes”""") with { Only = opening => opening.PressesKeys },
        Inside("""<button tabindex="-1">Skipped</button>""", """the Tab key skips it, and no arrow key gets to it: <button tabindex="-1"> “Skipped”, under “Sizes”""") with { Only = opening => opening.PressesKeys },
        Inside("""<button class="shy" onfocus="this.blur()">Shy</button>""", """the Tab key goes past it: <button class="shy" onfocus="this.blur()"> “Shy”, under “Sizes”""") with { Only = opening => opening.PressesKeys },
        Inside("""<button class="mute" style="padding: 24px"></button>""", """a screen reader has no name for it: <button class="mute" style="padding: 24px">, under “Sizes”"""),
        Inside("""<button class="mute" style="padding: 24px"></button>""", """Buttons must have discernible text: <button class="mute" style="padding: 24px">, under “Sizes”""") with { Only = opening => opening.IsWhole },
        Inside("""<button class="mute" style="padding: 24px"><span style="display: none">Save</span></button>""", """a screen reader has no name for it: <button class="mute" style="padding: 24px"> “Save”, under “Sizes”"""),
        Inside("""<button class="mute" style="padding: 24px"><span style="display: none">Save</span></button>""", """Buttons must have discernible text: <button class="mute" style="padding: 24px"> “Save”, under “Sizes”""") with { Only = opening => opening.IsWhole },
        Inside("""<select style="height: 48px"><option>Singles</option></select>""", """a screen reader has no name for it: <select style="height: 48px"> “Singles”, under “Sizes”"""),
        Inside("""<select style="height: 48px"><option>Singles</option></select>""", """Select element must have an accessible name: <select style="height: 48px"> “Singles”, under “Sizes”""") with { Only = opening => opening.IsWhole },
        Inside("""<button data-ask style="padding: 8px">Ban</button>""", """asks something, and nobody is there for the answer: <button data-ask="" style="padding: 8px"> “Ban”, under “Sizes”"""),
        Inside("""<i role="slider" tabindex="0" aria-label="Speed">Fast</i>""", """Required ARIA attributes must be provided: <i role="slider" tabindex="0" aria-label="Speed"> “Fast”, under “Sizes”""") with { Only = opening => opening.IsWhole },
        Inside("""<i style="color: var(--mix-bg)">Faint</i>""", "its words have a contrast of ", " in phoenix2", " in rise ", " in rise-arcade", " in phoenix ", " in xx", """, and need 4.5: <i style="color: var(--mix-bg)"> “Faint”, under “Sizes”""") with { Only = opening => opening.ReadsWords },
        Inside("""<select aria-label="Type" style="height: 48px; color: var(--mix-bg)"><option>Doubles</option></select>""", "its words have a contrast of ", """<select aria-label="Type" style="height: 48px; color: var(--mix-bg)"> “Doubles”, under “Sizes”""") with { Only = opening => opening.ReadsWords },
        Inside("""<div tabindex="0" role="group" aria-label="Charts" style="height: 40px; overflow-y: auto"><p style="height: 90px">Odin</p><p style="color: var(--mix-bg)">Out of sight</p></div>""", "its words have a contrast of ", """<p style="color: var(--mix-bg)"> “Out of sight”, under “Sizes”""") with { Only = opening => opening.ReadsWords },
        Inside(Tints, "its words have a contrast of ", """<b data-tint="6"> “Tint 6”, under “Sizes”""") with { Only = opening => opening.ReadsWords },
        Put("#long-words .ex-stage", """<p style="color: var(--mix-bg); content-visibility: auto">Far down</p>""", "its words have a contrast of ", """<p style="color: var(--mix-bg); content-visibility: auto"> “Far down”, under “Long words”""") with { Only = opening => opening.ReadsWords },
        Inside("""<i style="pointer-events: none !important">Ghost</i>""", """nobody can tell what its words stand on: <i style="pointer-events: none !important"> “Ghost”, under “Sizes”""") with { Only = opening => opening.ReadsWords }
    ];

    private static readonly Break[] BreaksInABox =
    [
        new("", """sticks out of the window: <dialog aria-label="Broken" style="width: 2000px; max-width: none" open="">"""),
        new("", """sticks out of the box that is open: <p style="width: 2100px"> “Wide”"""),
        new("", """its words are 8 pixels high, and 11 is the least: <i style="font-size: 8px"> “Tiny”"""),
        new("", """the Tab key goes past it: <button class="shy" style="padding: 8px" onfocus="this.blur()"> “Shy”""") { Only = opening => opening.PressesKeys },
        new("", "its words have a contrast of ", """<p style="color: var(--mix-bg)"> “Faint”""") { Only = opening => opening.ReadsWords }
    ];

    [Theory]
    [InlineData(1280, Engine.Chrome)]
    [InlineData(390, Engine.Chrome)]
    [InlineData(1280, Engine.Safari)]
    [InlineData(390, Engine.Safari)]
    public async Task EachRuleSaysWhatBreaksItAndNothingElseIsWrong(int width, Engine engine)
    {
        var opening = new Opening("Button", width, engine);
        var breaks = Breaks.Where(each => each.Only(opening)).ToArray();

        var wrong = await pages.LookAtAsync(opening, async page =>
        {
            foreach (var script in breaks.Concat(Fine.Select(html => Inside(html))).Select(each => each.Script).Distinct()) await page.EvaluateAsync($"() => {{ {script}; }}");
        });

        AssertSaid(breaks, wrong);
    }

    [Theory]
    [InlineData(1280, Engine.Chrome)]
    [InlineData(390, Engine.Safari)]
    public async Task ABoxThatIsOpenIsHeldToTheSameRules(int width, Engine engine)
    {
        var opening = new Opening("Button", width, engine);

        var wrong = await LookIntoAsync(opening, """
                                                 <dialog aria-label="Broken" style="width: 2000px; max-width: none">
                                                   <p style="width: 2100px">Wide</p>
                                                   <button class="shy" style="padding: 8px" onfocus="this.blur()">Shy</button>
                                                   <p style="color: var(--mix-bg)">Faint</p>
                                                   <i style="font-size: 8px">Tiny</i>
                                                   <button style="padding: 8px">Fine</button>
                                                 </dialog>
                                                 """, "document.querySelector('[aria-label=Broken]').showModal()");

        AssertSaid(BreaksInABox.Where(each => each.Only(opening)).ToArray(), wrong);
    }

    [Theory]
    [InlineData(1280, Engine.Chrome)]
    [InlineData(1280, Engine.Safari)]
    public async Task AGoodBoxIsNotHeldToTheExampleItWasOpenedFrom(int width, Engine engine)
    {
        var lines = string.Concat(Enumerable.Repeat("<p>NIGHTJAR</p>", 25));

        Assert.Empty(await LookIntoAsync(new Opening("Button", width, engine), $"""<dialog aria-label="At the side" style="margin: auto 0 auto auto; padding: 0; overflow: clip">{lines}<button style="padding: 8px">Close</button></dialog>""",
            "document.querySelector('#sizes .ex-stage').scrollIntoView({ block: 'center' }); document.querySelector('[aria-label^=At]').showModal()"));
    }

    [Theory]
    [InlineData(1280, Engine.Chrome)]
    [InlineData(390, Engine.Safari)]
    public async Task ABoxIsLookedAtOnceItStandsInItsPlace(int width, Engine engine)
    {
        const string late = "const late = document.querySelector('[aria-label=Late]'); late.showModal(); requestAnimationFrame(() => { late.style.translate = 'none'; late.animate([{ translate: '3000px' }, { translate: '0px' }], 400); })";

        Assert.Empty(await LookIntoAsync(new Opening("Button", width, engine), """<dialog aria-label="Late" style="translate: 3000px"><button style="padding: 8px">Close</button></dialog>""", late));
    }

    [Theory]
    [InlineData(1280, Engine.Chrome)]
    [InlineData(390, Engine.Safari)]
    public async Task AMenuIsWalkedByTheArrowKeysAndTabMayCloseIt(int width, Engine engine)
    {
        var opening = new Opening("Button", width, engine);

        Assert.Empty(await LookIntoAsync(opening, Menu("event.target.nextElementSibling?.focus()"), "document.querySelector('[popovertarget=menu]').click()"));
        Assert.Equal(["the Tab key skips it, and no arrow key gets to it: <button type=\"button\" role=\"menuitem\"> “Copy”, under “Sizes”"],
            await LookIntoAsync(opening, Menu("0"), "document.querySelector('[popovertarget=menu]').click()"));
    }

    [Fact]
    public async Task AKindThatWorkedOnOnePageIsTriedAgainOnTheNext()
    {
        await pages.LookAtAsync(new Opening("Button", 1280, Engine.Chrome), _ => Task.CompletedTask);

        var wrong = await pages.LookAtAsync(new Opening("Panel", 1280, Engine.Chrome),
            page => page.EvaluateAsync("document.addEventListener('focusin', e => { if (e.target.matches('.piu-btn')) e.target.blur(); })"));

        Assert.StartsWith("the Tab key goes past it: <button type=\"button\" class=\"piu-btn\"", Assert.Single(wrong));
    }

    [Theory]
    [InlineData(Engine.Safari)]
    public async Task ALiveExampleThatNeverComesUpIsNamed(Engine engine)
    {
        var wrong = await pages.LookAtAsync(new Opening("Text", 1280, engine),
            page => page.EvaluateAsync("document.querySelector('main').insertAdjacentHTML('beforeend', '<p class=\"live\" aria-busy=\"true\">Late</p>')"), 100);

        Assert.Equal(["a live example never came up: <p class=\"live\" aria-busy=\"true\"> “Late”"], wrong);
    }

    [Fact]
    public async Task WithoutTheLibrarysResetMudBlazorShowsThrough()
    {
        var wrong = await pages.LookAtAsync(new Opening("Button", 1280, Engine.Chrome),
            page => page.EvaluateAsync("document.querySelector('link[href*=\"reset\"]').remove()"));

        Assert.Contains(wrong, said => said.StartsWith("beside MudBlazor its appearance is button and not auto") && said.EndsWith("<button type=\"button\" class=\"piu-btn\" data-kind=\"quiet\"> “Cancel”, under “Three kinds”"));
    }

    [Fact]
    public async Task ADialogWhoseMarginChromeSaysIsZeroOnceOnlyItsInsideChangedIsNotWrong()
    {
        var wrong = await pages.LookAtAsync(new Opening("ListBar", 1280, Engine.Chrome), page => page.EvaluateAsync("""
            const first = document.head.firstChild;
            document.addEventListener('load', event => {
                if (!event.target.matches?.('link[data-beside]')) return;
                for (const sheet of document.styleSheets) if (first.compareDocumentPosition(sheet.ownerNode) & Node.DOCUMENT_POSITION_PRECEDING) sheet.disabled = true;
                const filters = document.querySelector('.live dialog[data-filters]'), margin = () => getComputedStyle(filters).marginLeft;
                filters.showModal();
                margin();
                filters.querySelector('.body').append('One more');
                margin();
            }, true);
            """));

        Assert.Empty(wrong);
    }

    [Fact]
    public async Task WhatThePageTakesAwayWhileMudBlazorLoadsIsNotWrong()
    {
        var wrong = await pages.LookAtAsync(new Opening("Button", 1280, Engine.Chrome), page => page.EvaluateAsync("""
            const late = document.createElement('p');
            late.className = 'piu-lede';
            late.textContent = 'On its way';
            document.querySelector('.page-body').append(late);
            new MutationObserver(() => { if (document.querySelector('head > link[data-beside]')) late.remove(); }).observe(document.head, { childList: true });
            """));

        Assert.Empty(wrong);
    }

    [Fact]
    public async Task APageWithNothingOnItIsWrong()
    {
        var wrong = await pages.LookAtAsync(new Opening("Button", 1280, Engine.Chrome),
            page => page.EvaluateAsync("document.body.innerHTML = '<main><div class=\"page-body\"></div></main>'"));

        Assert.Equal(["nothing on it can be pressed", "no words were found on it", "nothing of the library is on it"], wrong);
    }

    [Theory]
    [InlineData(Engine.Safari)]
    public async Task APictureIsAnsweredWithoutTheInternet(Engine engine)
    {
        string? size = null;
        await pages.LookAtAsync(new Opening("Button", 1280, engine), async page =>
            size = await page.EvaluateAsync<string>("""
                                                    async () => {
                                                      const picture = Object.assign(new Image(), { src: 'https://piuimages.example/songs/odin.png' });
                                                      await picture.decode();
                                                      return `${picture.naturalWidth} by ${picture.naturalHeight}`;
                                                    }
                                                    """).WaitAsync(StorybookFixture.LongerThanItEverTakes));

        Assert.Equal("320 by 180", size);
    }

    private Task<IReadOnlyList<string>> LookIntoAsync(Opening opening, string html, string open)
    {
        return pages.LookAtAsync(opening, page => page.EvaluateAsync($"() => {{ {Inside(html).Script}; {open}; }}"));
    }

    private static string Menu(string onArrowDown) => $"""
                                                       <button type="button" popovertarget="menu">More</button>
                                                       <div popover id="menu" role="menu" aria-label="More" onkeydown="if (event.key === 'Tab') this.hidePopover(); if (event.key === 'ArrowDown') {onArrowDown}">
                                                         <button type="button" role="menuitem">Edit</button><button type="button" role="menuitem">Copy</button>
                                                       </div>
                                                       """;

    private static void AssertSaid(IReadOnlyList<Break> breaks, IReadOnlyList<string> wrong)
    {
        var unsaid = breaks.Where(each => wrong.Count(each.IsSaidBy) != 1).Select(each => string.Join(" … ", each.Says));
        var unasked = wrong.Where(said => !breaks.Any(each => each.IsSaidBy(said)));
        var said = string.Join('\n', unsaid.Select(each => $"Not said once: {each}").Concat(unasked.Select(each => $"Nobody broke this: {each}")));
        Assert.True(said.Length == 0, said);
    }

    private static Break Inside(string html, params string[] says) => Put("#sizes .ex-stage", html, says);

    private static Break Beside(string html, params string[] says) => Put("main", html, says);

    private static Break Put(string where, string html, params string[] says) => new($"document.querySelector('{where}').insertAdjacentHTML('beforeend', `{html}`)", says);

    private sealed record Break(string Script, params string[] Says)
    {
        public Func<Opening, bool> Only { get; init; } = _ => true;

        public bool IsSaidBy(string wrong) => Says.All(wrong.Contains);
    }
}
