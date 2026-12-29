using Microsoft.Extensions.DependencyInjection;
using ScoreTracker.Tests.E2E.Support;
using ScoreTracker.Web.Services;

namespace ScoreTracker.Tests.E2E.Http;

[Collection("E2E")]
public sealed class SignOutTests(E2EAppFixture fixture) : IAsyncLifetime
{
    private const string NobodySignedIn = "\"viewer\":null";

    private HttpClient _browser = null!;
    private Guid _player;

    public async Task InitializeAsync()
    {
        await fixture.ResetDatabaseAsync();
        await fixture.Seed.SeedPhoenixChartAsync("Conflict", 20, "Single");
        _player = await fixture.Seed.SeedUserAsync("PLAYERONE");
        _browser = fixture.NewVisitor();
        await _browser.SignInAsync(_player);
    }

    public Task DisposeAsync()
    {
        _browser.Dispose();
        return Task.CompletedTask;
    }

    [Fact]
    [Trait("Verifies", "RECENT-011")]
    [Trait("Verifies", "SIGNIN-011")]
    public async Task LogoutEndsTheSignInOverAPageThatForgetsTheAccountsLists()
    {
        Assert.DoesNotContain(NobodySignedIn, await _browser.ReadAsync("/Titles"));

        Assert.Contains($"localStorage.removeItem('recent-pages:{_player}');", await _browser.ReadAsync("/Logout"));

        Assert.Contains(NobodySignedIn, await _browser.ReadAsync("/Titles"));
    }

    [Fact]
    [Trait("Verifies", "MERGE-012")]
    public async Task WhoKeptTheirOtherAccountIsSignedOutAndToldWhichOneOnce()
    {
        fixture.Site.GetRequiredService<LeftForThePlayer>().Leave(_player, new AccountKeptInstead("2027-01-01"));

        await _browser.GetStringAsync("/Logout/Merged");

        var told = await _browser.ReadAsync("/Login");
        Assert.Contains("class=\"kept\"", told);
        Assert.Contains("2027-01-01", told);
        Assert.DoesNotContain("class=\"kept\"", await _browser.ReadAsync("/Login"));
        Assert.Contains(NobodySignedIn, await _browser.ReadAsync("/Account"));
    }

    [Theory]
    [Trait("Verifies", "DELDATA-013")]
    [Trait("Verifies", "MERGE-012")]
    [InlineData("/Logout")]
    [InlineData("/Logout/Leaving")]
    [InlineData("/Logout?AccountDeletedOn=2030-01-01")]
    [InlineData("/Logout/Merged")]
    [InlineData("/Logout?AccountKept=Somebody")]
    public async Task WhoAskedForNeitherReadsNothingOfItWhateverTheAddressSays(string wayOut)
    {
        await _browser.GetStringAsync(wayOut);
        using var answer = await _browser.GetAsync("/Login?AccountDeletedOn=2030-01-01&lastDay=2030-01-01&AccountKept=Somebody&kept=Somebody");

        var page = await answer.Content.ReadAsStringAsync();
        Assert.Contains("Sign in</h2>", page);
        Assert.All(["class=\"leaving\"", "class=\"kept\"", "2030", "Somebody"], words => Assert.DoesNotContain(words, page));
        Assert.DoesNotContain(answer.Headers, header => header.Value.Any(value => value.Contains("TempData", StringComparison.Ordinal)));
    }
}
