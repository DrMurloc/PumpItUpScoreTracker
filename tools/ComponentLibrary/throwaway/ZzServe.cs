using ScoreTracker.Tests.E2E.Storybook;

namespace ScoreTracker.Tests.E2E;

public sealed class ZzServe
{
    [Fact]
    public async Task Serve()
    {
        var to = Environment.GetEnvironmentVariable("SERVE_URL_TO");
        if (to == null) return;
        await using var app = StorybookHost.Create();
        await app.StartAsync();
        await File.WriteAllTextAsync(to, app.Urls.First());
        while (File.Exists(to)) await Task.Delay(500);
    }
}
