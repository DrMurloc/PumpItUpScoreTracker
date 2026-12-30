using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E.Storybook.Lab;

public sealed class PatienceTests(StorybookFixture storybook) : LabTest(storybook)
{
    private const int ATurn = 5_000;

    [Theory]
    [Trait("Verifies", "LIB-015")]
    [InlineData(Engine.Chrome)]
    public async Task WithNothingToCountItsLinesTakeTurnsAndARedrawStartsNoneOver(Engine engine)
    {
        await OpenAsync("LiveAnswers", engine, before: page => page.Clock.InstallAsync());
        await StopTheClockAsync();
        var line = Box("wait").Locator("[data-lines]");
        var first = await line.InnerTextAsync();

        await Page.Clock.RunForAsync(ATurn);
        await Expect(line).Not.ToHaveTextAsync(first);
        var second = await line.InnerTextAsync();
        await RedrawAsync();
        await Expect(line).ToHaveTextAsync(second);
        await Page.Clock.RunForAsync(ATurn);

        await Expect(line).Not.ToHaveTextAsync(second);
        await Expect(line).Not.ToHaveTextAsync(first);
        await Expect(Box("wait").Locator("h2")).ToHaveTextAsync("Working out your peers");
    }
}
