namespace ScoreTracker.Tests.E2E.Storybook;

public sealed class SongTrailsTests(StorybookFixture storybook) : IClassFixture<StorybookFixture>
{
    [Theory]
    [Trait("Verifies", "MIXKIT-002")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task OnAPhoneTheMixesNamesStayOverTheLastOfTwentySixChartsAndAllOfItsRowIsOnePress(Engine engine)
    {
        var page = await storybook.OpenAsync("/Components/SongTrails", 390, engine);
        var song = page.Locator(".piu-songtrails", new() { HasText = "Only on Fiesta 2" });
        var row = song.Locator(".chart").Nth(9);

        await row.EvaluateAsync("row => scrollTo({ top: row.getBoundingClientRect().bottom + scrollY - innerHeight, behavior: 'instant' })");

        Assert.True(await song.EvaluateAsync<double>("song => song.getBoundingClientRect().top") < 0);
        Assert.Equal(["Fiesta 2", "Prime", "Prime 2", "XX", "Phoenix", "Phoenix 2", "Rise", "Rise Arcade"], await song.Locator(".heads b").EvaluateAllAsync<string[]>("""
            names => names.filter(name => { const { left, top, width, height } = name.getBoundingClientRect(); return [.1, .5, .9].every(y => document.elementFromPoint(left + width / 2, top + height * y) === name); }).map(name => name.textContent)
            """));
        Assert.Equal(["A"], await row.EvaluateAsync<string[]>("""
            row => { const { left, top, width, height } = row.getBoundingClientRect(), at = [.02, .2, .5, .8, .98];
              return [...new Set(at.flatMap(x => at.map(y => document.elementFromPoint(left + width * x, top + height * y))))].map(pressed => pressed.tagName); }
            """));
    }
}
