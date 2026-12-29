using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using ScoreTracker.Data.Persistence.Entities;
using ScoreTracker.Tests.E2E.Support;

namespace ScoreTracker.Tests.E2E.Http;

[Collection("E2E")]
public sealed class TokenSignInAndHealthTests(E2EAppFixture fixture) : IAsyncLifetime
{
    private readonly Guid _token = Guid.NewGuid();
    private HttpClient _browser = null!;

    public async Task InitializeAsync()
    {
        await fixture.ResetDatabaseAsync();
        await fixture.Seed.SeedPhoenixChartAsync("Conflict", 20, "Single");
        _browser = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false }) { BaseAddress = new Uri(fixture.BaseUrl) };
    }

    public Task DisposeAsync()
    {
        _browser.Dispose();
        return Task.CompletedTask;
    }

    [Fact]
    [Trait("Verifies", "SIGNIN-013")]
    public async Task AMarkedAccountsTokenOpensItsOwnPages()
    {
        await SeedAsync(isMarked: true);

        var answer = await SignInAsync(_token.ToString());

        Assert.Equal(HttpStatusCode.NoContent, answer.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await _browser.GetAsync("/")).StatusCode);
    }

    [Theory]
    [Trait("Verifies", "SIGNIN-013")]
    [InlineData("of an account without the mark")]
    [InlineData("nobody holds")]
    [InlineData("that is no token")]
    [InlineData(null)]
    public async Task AnyOtherTokenIsAnsweredLikeAnAddressNobodyHas(string? token)
    {
        await SeedAsync(isMarked: false);

        var answer = await SignInAsync(token switch
        {
            "of an account without the mark" => _token.ToString(), "nobody holds" => Guid.NewGuid().ToString(), _ => token
        });

        Assert.Equal(HttpStatusCode.NotFound, answer.StatusCode);
        Assert.False(answer.Headers.Contains("Set-Cookie"));
        Assert.Equal("/Welcome", (await _browser.GetAsync("/")).Headers.Location?.ToString());
    }

    [Fact]
    [Trait("Verifies", "PAGE-019")]
    public async Task AnybodyMayAskWhetherTheSiteIsUpAndWhichBuildRuns()
    {
        var answer = await _browser.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, answer.StatusCode);
        var said = JsonDocument.Parse(await answer.Content.ReadAsStringAsync()).RootElement;
        Assert.Equal(["status", "commit"], said.EnumerateObject().Select(each => each.Name));
        Assert.Equal("Healthy", said.GetProperty("status").GetString());
    }

    private async Task SeedAsync(bool isMarked)
    {
        var player = await fixture.Seed.SeedUserAsync("PLAYERONE");
        await using var database = await fixture.DbContextFactory.CreateDbContextAsync();
        database.UserApiToken.Add(new UserApiTokenEntity { Id = Guid.NewGuid(), UserId = player, Token = _token });
        await database.SaveChangesAsync();
        await database.User.Where(user => user.Id == player).ExecuteUpdateAsync(user => user.SetProperty(u => u.SignsInWithToken, isMarked));
    }

    private Task<HttpResponseMessage> SignInAsync(string? token)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/Login/Token");
        if (token != null)
            request.Headers.Authorization = new AuthenticationHeaderValue("Basic", Convert.ToBase64String(Encoding.Latin1.GetBytes($"check:{token}")));
        return _browser.SendAsync(request);
    }
}
