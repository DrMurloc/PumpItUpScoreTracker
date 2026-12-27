using Microsoft.Playwright;

namespace ScoreTracker.Tests.E2E.Storybook.Lab;

internal sealed class Hand : IAsyncDisposable
{
    private readonly IPage _page;
    private readonly ICDPSession? _finger;

    private Hand(IPage page, ICDPSession? finger) => (_page, _finger) = (page, finger);

    public static async Task<Hand> OfAsync(IPage page, Engine engine, bool phone) => new(page, phone && engine == Engine.Chrome ? await page.Context.NewCDPSessionAsync(page) : null);

    public async Task DownAsync(float x, float y)
    {
        if (_finger != null)
        {
            await TouchAsync("touchStart", (x, y));
            return;
        }

        await _page.Mouse.MoveAsync(x, y);
        await _page.Mouse.DownAsync();
    }

    public Task MoveAsync(float x, float y) => _finger == null ? _page.Mouse.MoveAsync(x, y) : TouchAsync("touchMove", (x, y));

    public Task UpAsync() => _finger == null ? _page.Mouse.UpAsync() : TouchAsync("touchEnd", null);

    public async ValueTask DisposeAsync()
    {
        if (_finger != null) await _finger.DetachAsync();
    }

    private Task TouchAsync(string type, (float X, float Y)? at) => _finger!.SendAsync("Input.dispatchTouchEvent", new Dictionary<string, object>
    {
        ["type"] = type, ["touchPoints"] = at is { } point ? [new Dictionary<string, object> { ["x"] = point.X, ["y"] = point.Y }] : Array.Empty<object>()
    });
}
