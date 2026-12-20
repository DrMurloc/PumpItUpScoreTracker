using Microsoft.Playwright;
using ScoreTracker.Tests.E2E.Support;

namespace ScoreTracker.Tests.E2E;

[Collection("E2E")]
public sealed class QualifiersTests : IAsyncLifetime
{
    private const string PhotoUrl = "https://piu.test/qualifiers/secret-shot.png";

    private readonly E2EAppFixture _fixture;
    private IBrowserContext _browser = null!;
    private IPage _page = null!;
    private Guid _tournamentId;

    public QualifiersTests(E2EAppFixture fixture)
    {
        _fixture = fixture;
    }

    public async Task InitializeAsync()
    {
        await _fixture.ResetDatabaseAsync();

        var hardChart = await _fixture.Seed.SeedPhoenixChartAsync("Napalm", 22, "Double");
        var easyChart = await _fixture.Seed.SeedPhoenixChartAsync("Bad Apple", 19, "Single");
        _tournamentId = await _fixture.Seed.SeedTournamentAsync("E2E Qualifier Cup");
        await _fixture.Seed.SeedQualifiersConfigurationAsync(_tournamentId, new[] { hardChart, easyChart });

        await _fixture.Seed.SeedQualifierEntryAsync(_tournamentId, "E2ELEADER", hardChart, 990_000,
            photoUrl: PhotoUrl);
        await _fixture.Seed.SeedQualifierEntryAsync(_tournamentId, "E2ERIVAL", easyChart, 950_000);

        _browser = await _fixture.NewBrowserContextAsync();
        _page = await _browser.NewPageAsync();
    }

    public async Task DisposeAsync()
    {
        await _browser.DisposeAsync();
    }

    [Fact]
    [Trait("Verifies", "QUAL-023")]
    public async Task TheRetiredSubmitRouteMovesPermanentlyToTheOnePage()
    {
        var response = await _page.APIRequest.GetAsync(
            $"{_fixture.BaseUrl}/Tournament/{_tournamentId}/Qualifiers/Submit",
            new APIRequestContextOptions { MaxRedirects = 0 });

        Assert.Equal(301, response.Status);
        Assert.Equal($"/Tournament/{_tournamentId}/Qualifiers", response.Headers["location"]);
    }

    [Fact]
    [Trait("Verifies", "QUAL-023")]
    public async Task TheLongDeadTournamentAdminLinkNowLandsOnTheQualifiersAdmin()
    {
        var response = await _page.APIRequest.GetAsync(
            $"{_fixture.BaseUrl}/Tournament/{_tournamentId}/Admin",
            new APIRequestContextOptions { MaxRedirects = 0 });

        Assert.Equal(301, response.Status);
        Assert.Equal($"/Tournament/{_tournamentId}/Qualifiers/Admin", response.Headers["location"]);
    }

    [Fact]
    [Trait("Verifies", "QUAL-002")]
    public async Task AnAnonymousVisitorGetsTheBoardAndTheWholeChartPool()
    {
        await _page.GotoAsync($"{_fixture.BaseUrl}/Tournament/{_tournamentId}/Qualifiers");
        await _page.WaitForSelectorAsync(".qual-card");

        Assert.Equal(2, await _page.Locator(".qual-card").CountAsync());
        await Assertions.Expect(_page.Locator(".qual-pool")).ToContainTextAsync("Napalm");
        await Assertions.Expect(_page.Locator(".qual-pool")).ToContainTextAsync("Bad Apple");

        Assert.Equal(2, await _page.Locator(".olb-rank-card").CountAsync());
        Assert.Equal(2, await _page.Locator(".qual-chip").CountAsync());
        await Assertions.Expect(_page.Locator("body")).ToContainTextAsync("E2ELEADER");
    }

    [Fact]
    [Trait("Verifies", "QUAL-013")]
    public async Task APlayersResponseNeverCarriesAnotherPlayersPhoto()
    {
        await _page.GotoAsync($"{_fixture.BaseUrl}/Tournament/{_tournamentId}/Qualifiers");
        await _page.WaitForSelectorAsync(".qual-card");

        var html = await _page.ContentAsync();
        Assert.DoesNotContain(PhotoUrl, html);
        Assert.DoesNotContain("secret-shot", html);
    }

    [Fact]
    [Trait("Verifies", "QUAL-019")]
    public async Task TheQualifiersAdminRefusesAVisitorWhoRunsNoTournament()
    {
        await _page.GotoAsync($"{_fixture.BaseUrl}/Tournament/{_tournamentId}/Qualifiers/Admin");
        await _page.WaitForSelectorAsync(".mud-alert");

        Assert.Equal(0, await _page.Locator(".qual-entry").CountAsync());
        var html = await _page.ContentAsync();
        Assert.DoesNotContain(PhotoUrl, html);
    }
}
