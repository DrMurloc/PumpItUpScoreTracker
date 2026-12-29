using System.Net;
using ScoreTracker.Tests.E2E.Support;

namespace ScoreTracker.Tests.E2E.Http;

[Collection("E2E")]
public sealed class SignInTests(E2EAppFixture fixture) : IAsyncLifetime
{
    private const string ToTheirDraw = "/Mix/Set?mix=Phoenix2&redirectUrl=%2fChartRandomizer#b=4~~level%20between%20S19-S21";

    private HttpClient _visitor = null!;

    public async Task InitializeAsync()
    {
        await fixture.ResetDatabaseAsync();
        await fixture.Seed.SeedPhoenixChartAsync("Conflict", 20, "Single");
        _visitor = fixture.NewVisitor();
    }

    public Task DisposeAsync()
    {
        _visitor.Dispose();
        return Task.CompletedTask;
    }

    [Fact]
    [Trait("Verifies", "SETUP-009")]
    [Trait("Verifies", "SIGNIN-008")]
    [Trait("Verifies", "WELCOME-004")]
    public async Task PiugameLeadsBackToThePageOverSetupTheFirstTimeAndStraightTheNext()
    {
        Assert.Contains("href=\"/PiuGameLogin?returnUrl=%2FCommunityTools\"", await _visitor.ReadAsync("/Login?returnUrl=%2FCommunityTools"));

        Assert.Equal("/Setup?from=PiuGame&returnUrl=%2FCommunityTools", await SignInWithPiugameAsync(_visitor, "/CommunityTools"));

        using var again = fixture.NewVisitor();
        Assert.Equal("/Account", await SignInWithPiugameAsync(again, "/Account"));
        Assert.DoesNotContain("\"viewer\":null", await again.ReadAsync("/Account"));
    }

    [Fact]
    [Trait("Verifies", "PRESET-001")]
    [Trait("Verifies", "SIGNIN-008")]
    public async Task ADrawBehindTheAddressIsKeptOnTheWayBackOverTheMix()
    {
        await SignInWithPiugameAsync(_visitor, "/");

        Assert.Equal(ToTheirDraw, await SignInWithPiugameAsync(_visitor, ToTheirDraw));
        using var answer = await _visitor.GetAsync(ToTheirDraw);

        Assert.Equal((HttpStatusCode.Redirect, "/ChartRandomizer"), (answer.StatusCode, answer.Headers.Location?.OriginalString));
    }

    [Fact]
    [Trait("Verifies", "SIGNIN-008")]
    public async Task YourOwnPageIsFoundAfterSigningIn()
    {
        var player = await fixture.Seed.SeedUserAsync("PLAYERONE");
        await _visitor.SignInAsync(player);

        using var answer = await _visitor.GetAsync("/Player/Me/Sessions");

        Assert.Equal((HttpStatusCode.Redirect, $"/Player/{player}/Sessions"), (answer.StatusCode, answer.Headers.Location?.OriginalString));
    }

    private async Task<string?> SignInWithPiugameAsync(HttpClient visitor, string returnUrl)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/Login/PiuGame")
        {
            Content = new FormUrlEncodedContent([new("username", PiuGameLoginFlow.Username), new("password", PiuGameLoginFlow.Password), new("returnUrl", returnUrl)])
        };
        request.Headers.Add("Origin", fixture.BaseUrl);
        using var answer = await visitor.SendAsync(request);
        Assert.Equal(HttpStatusCode.Redirect, answer.StatusCode);
        return answer.Headers.Location?.OriginalString;
    }
}
