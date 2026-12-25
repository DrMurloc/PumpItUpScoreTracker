using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E.Storybook.Lab;

public sealed class PatienceTests(StorybookFixture storybook) : LabTest(storybook)
{
    private const int Lines = 12;

    [Theory]
    [Trait("Verifies", "LIB-015")]
    [InlineData(Engine.Chrome)]
    [InlineData(Engine.Safari)]
    public async Task WithNothingToCountTwelveLinesTakeTurnsAndARedrawStartsNoneOver(Engine engine)
    {
        await OpenAsync("LiveAnswers", engine, before: page => page.Clock.InstallAsync());
        await Page.Clock.PauseAtAsync(DateTime.UtcNow.AddSeconds(2));
        var line = Box("wait").Locator("[data-lines]");
        var said = new List<string>();

        for (var turn = 0; turn < Lines; turn++)
        {
            said.Add(await line.InnerTextAsync());
            var ticks = await Box("ticks").InnerTextAsync();
            await Page.Clock.RunForAsync(5_000);
            await Expect(Box("ticks")).Not.ToHaveTextAsync(ticks);
        }

        Assert.Equal(Lines, said.Distinct().Count());
        await Expect(line).ToHaveTextAsync(said[0]);
        await Expect(Box("wait").Locator("h2")).ToHaveTextAsync("Working out your peers");
    }
}
