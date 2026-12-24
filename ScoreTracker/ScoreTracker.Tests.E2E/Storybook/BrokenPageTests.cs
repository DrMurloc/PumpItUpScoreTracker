using Microsoft.Playwright;

namespace ScoreTracker.Tests.E2E.Storybook;

[Collection("Storybook")]
public sealed class BrokenPageTests(EveryPage pages) : IClassFixture<EveryPage>
{
    private static readonly Break[] Breaks =
    [
        new("console.warn('Half a page')", "the console says: Half a page"),
        new("setTimeout(() => { throw new Error('Tripped'); })", "a script failed: ", "Tripped"),
        new("fetch('/nothing.json')", "/nothing.json answered 404"),
        new("fetch('https://example.com/scores').catch(() => { })", "asks the internet for https://example.com/scores"),
        Beside("""<hr style="width: 5000px">""", """sticks out of the window: <hr style="width: 5000px">"""),
        Inside("""<p style="flex: none; width: 600px">Wide</p>""", """sticks out of its example: <p style="flex: none; width: 600px"> “Wide”, under “Sizes”""") with { Only = opening => opening.OnAPhone },
        Inside("""<p style="flex: none; width: 600px">Wide</p>""", """sticks out of its example when it is as wide as a phone: <p style="flex: none; width: 600px"> “Wide”, under “Sizes”""") with { Only = opening => opening.IsWhole },
        Inside("""<img alt="Odin" src="data:image/png;base64,AAAA">""", """a picture is missing: <img alt="Odin" src="data:image/png;base64,AAAA">, under “Sizes”"""),
        Inside("""<i id="nav">Twice</i>""", """its id “nav” is on something else too: <i id="nav"> “Twice”, under “Sizes”"""),
        Inside("""<i style="font-size: 8px">Tiny</i>""", """its words are 8 pixels high, and 11 is the least: <i style="font-size: 8px"> “Tiny”, under “Sizes”"""),
        Inside("""<button style="width: 20px; height: 30px">x</button>""", """a finger has only 20 by 30 pixels: <button style="width: 20px; height: 30px"> “x”, under “Sizes”""") with { Only = opening => opening.OnAPhone },
        Inside("""<i style="cursor: pointer">Press</i>""", """can be pressed, and the keyboard never gets to it: <i style="cursor: pointer"> “Press”, under “Sizes”"""),
        Inside("""<button tabindex="-1">Skipped</button>""", """the Tab key skips it: <button tabindex="-1"> “Skipped”, under “Sizes”"""),
        Inside("""<button class="shy" onfocus="this.blur()">Shy</button>""", """the Tab key goes past it: <button class="shy" onfocus="this.blur()"> “Shy”, under “Sizes”""") with { Only = opening => opening.PressesTab },
        Inside("""<button class="mute" style="padding: 24px"></button>""", """a screen reader has no name for it: <button class="mute" style="padding: 24px">, under “Sizes”"""),
        Inside("""<button class="mute" style="padding: 24px"></button>""", """Buttons must have discernible text: <button class="mute" style="padding: 24px">, under “Sizes”""") with { Only = opening => opening.IsWhole },
        Inside("""<select style="height: 48px"><option>Singles</option></select>""", """a screen reader has no name for it: <select style="height: 48px"> “Singles”, under “Sizes”"""),
        Inside("""<select style="height: 48px"><option>Singles</option></select>""", """Select element must have an accessible name: <select style="height: 48px"> “Singles”, under “Sizes”""") with { Only = opening => opening.IsWhole },
        Inside("""<i role="slider" tabindex="0" aria-label="Speed">Fast</i>""", """Required ARIA attributes must be provided: <i role="slider" tabindex="0" aria-label="Speed"> “Fast”, under “Sizes”""") with { Only = opening => opening.IsWhole },
        Inside("""<i style="color: var(--mix-bg)">Faint</i>""", "its words have a contrast of ", " in phoenix2", " in rise ", " in rise-arcade", " in phoenix ", " in xx", """, and need 4.5: <i style="color: var(--mix-bg)"> “Faint”, under “Sizes”""") with { Only = opening => opening.ReadsWords }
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
            foreach (var script in breaks.Select(each => each.Script).Distinct()) await page.EvaluateAsync($"() => {{ {script}; }}");
        });

        var unsaid = breaks.Where(each => wrong.Count(each.IsSaidBy) != 1).Select(each => string.Join(" … ", each.Says));
        var unasked = wrong.Where(said => !breaks.Any(each => each.IsSaidBy(said)));
        AssertEmpty(string.Join('\n', unsaid.Select(each => $"Not said once: {each}").Concat(unasked.Select(said => $"Nobody broke this: {said}"))));
    }

    [Fact]
    public async Task ALiveExampleThatNeverComesUpIsNamed()
    {
        var wrong = await pages.LookAtAsync(new Opening("Icon", 1280, Engine.Safari),
            page => page.EvaluateAsync("document.querySelector('main').insertAdjacentHTML('beforeend', '<p class=\"live\" aria-busy=\"true\">Late</p>')"), 1_000);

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
    public async Task APageWithNothingOnItIsWrong()
    {
        var wrong = await pages.LookAtAsync(new Opening("Button", 1280, Engine.Chrome),
            page => page.EvaluateAsync("document.body.innerHTML = '<main><div class=\"page-body\"></div></main>'"));

        Assert.Equal(["nothing on it can be pressed", "no words were found on it", "nothing of the library is on it"], wrong);
    }

    [Fact]
    public async Task APictureIsAnsweredWithoutTheInternet()
    {
        string? size = null;
        await pages.LookAtAsync(new Opening("Button", 1280, Engine.Safari), async page =>
            size = await page.EvaluateAsync<string>("""
                                                    async () => {
                                                      const picture = Object.assign(new Image(), { src: 'https://piuimages.example/songs/odin.png' });
                                                      await picture.decode();
                                                      return `${picture.naturalWidth} by ${picture.naturalHeight}`;
                                                    }
                                                    """));

        Assert.Equal("320 by 180", size);
    }

    private static void AssertEmpty(string said) => Assert.True(said.Length == 0, said);

    private static Break Inside(string html, params string[] says) => Put("#sizes .ex-stage", html, says);

    private static Break Beside(string html, params string[] says) => Put("main", html, says);

    private static Break Put(string where, string html, string[] says) => new($"document.querySelector('{where}').insertAdjacentHTML('beforeend', `{html}`)", says);

    private sealed record Break(string Script, params string[] Says)
    {
        public Func<Opening, bool> Only { get; init; } = _ => true;

        public bool IsSaidBy(string wrong) => Says.All(wrong.Contains);
    }
}
