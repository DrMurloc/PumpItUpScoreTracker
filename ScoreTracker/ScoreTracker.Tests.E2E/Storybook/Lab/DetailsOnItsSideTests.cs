using Microsoft.Playwright;

namespace ScoreTracker.Tests.E2E.Storybook.Lab;

public sealed class DetailsOnItsSideTests(StorybookFixture storybook) : LabTest(storybook)
{
    private const int TheTitleBarEndsAt = 60;

    [Theory]
    [Trait("Verifies", "DETAILS-003")]
    [InlineData(Engine.Chrome, 844, 340)]
    [InlineData(Engine.Chrome, 667, 320)]
    [InlineData(Engine.Safari, 844, 340)]
    [InlineData(Engine.Safari, 667, 320)]
    public async Task TheVideoAndItsLineStayInSightWhileTheRestScrollsAndSaveStandsAtTheTop(Engine engine, int width, int height)
    {
        await OpenAsync("DetailsOnItsSide", engine, phone: true);
        await Page.SetViewportSizeAsync(width, height);
        await OpenDialogAsync("chart");
        await StillAsync(Box("chart"));
        Assert.Equal((0, 0, width, height), await PlaceOfAsync("#chart"));
        var (film, line) = (await PlaceOfAsync(".cd-film .screen"), await PlaceOfAsync(".cd-song"));
        Assert.Equal((0, film.Width), (film.Left, line.Width));
        Assert.InRange(line.Top, film.Top + film.Height - 1, height - line.Height);

        await Page.GetByRole(AriaRole.Tab, new PageGetByRoleOptions { Name = "Stats" }).ClickAsync();
        await Page.EvaluateAsync("() => { const body = document.querySelector('#chart > .body'); body.scrollTop = body.scrollHeight; }");
        Assert.True(await Page.EvaluateAsync<double>("document.querySelector('#chart > .body').scrollTop") > 500);
        Assert.Equal((film, line), (await PlaceOfAsync(".cd-film .screen"), await PlaceOfAsync(".cd-song")));

        await Page.EvaluateAsync("chart.dataset.doing = 'form'");
        var save = await PlaceOfAsync("[data-saves]");
        Assert.InRange(save.Top + save.Height, 1, TheTitleBarEndsAt);
        Assert.False(await Page.Locator(".cd-film").IsVisibleAsync());
    }

    private async Task<(int Left, int Top, int Width, int Height)> PlaceOfAsync(string what)
    {
        var box = await Page.Locator(what).BoundingBoxAsync() ?? throw new InvalidOperationException($"{what} isn't drawn");
        return ((int)Math.Round(box.X), (int)Math.Round(box.Y), (int)Math.Round(box.Width), (int)Math.Round(box.Height));
    }
}
