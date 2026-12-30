using Microsoft.Playwright;
using ScoreTracker.Tests.E2E.Storybook.Lab;
using static Microsoft.Playwright.Assertions;

namespace ScoreTracker.Tests.E2E.Storybook.Site;

public sealed class DashboardTests(StorybookFixture storybook) : LabTest(storybook)
{
    [Theory]
    [Trait("Verifies", "HOME-011")]
    [InlineData(Engine.Chrome)]
    public async Task AWidgetDraggedOntoAnotherTakesItsPlaceAndOneDroppedBesideThemGoesToTheEnd(Engine engine)
    {
        await OpenAsync("LiveDashboard", engine);
        var widgets = Page.Locator(".dash-cell b");
        var rivals = (await Page.Locator(".dash-cell").Nth(2).BoundingBoxAsync())!;

        await DragTheFirstToAsync(rivals.X + rivals.Width / 2, rivals.Y + rivals.Height / 2);
        await Expect(widgets).ToHaveTextAsync(["Rivals", "PUMBILITY", "Weekly Charts"]);

        await DragTheFirstToAsync(rivals.X + rivals.Width + 60, rivals.Y + rivals.Height / 2);
        await Expect(widgets).ToHaveTextAsync(["PUMBILITY", "Weekly Charts", "Rivals"]);
        await Expect(Page.Locator(".dash-dragging, .dash-swap-target, .dash-endzone, body > .dash-cell")).ToHaveCountAsync(0);

        async Task DragTheFirstToAsync(float x, float y)
        {
            var handle = (await Page.Locator(".dash-drag-handle").First.BoundingBoxAsync())!;
            await Page.Mouse.MoveAsync(handle.X + handle.Width / 2, handle.Y + handle.Height / 2);
            await Page.Mouse.DownAsync();
            await Page.Mouse.MoveAsync(x, y, new MouseMoveOptions { Steps = 12 });
            await Page.Mouse.UpAsync();
        }
    }
}
