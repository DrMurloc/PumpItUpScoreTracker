using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using ScoreTracker.Tests.E2E.Support;

namespace ScoreTracker.Tests.E2E;

[Collection("E2E")]
public sealed class SiteSearchAddressTests(E2EAppFixture fixture) : IAsyncLifetime
{
    private HttpClient _client = null!;

    public async Task InitializeAsync()
    {
        await fixture.ResetDatabaseAsync();
        await fixture.Seed.SeedPhoenixChartAsync("Conflict", 20, "Single");
        _client = new HttpClient { BaseAddress = new Uri(fixture.BaseUrl) };
        _client.DefaultRequestHeaders.Add("Origin", fixture.BaseUrl);
    }

    public Task DisposeAsync()
    {
        _client.Dispose();
        return Task.CompletedTask;
    }

    [Fact]
    [Trait("Verifies", "SEARCH-012")]
    public async Task AVisitorReadsNothingOfAPrivatePlayerOrTheirPrivateCommunity()
    {
        var hidden = await fixture.Seed.SeedUserAsync("PlayerOne", false);
        var seen = await fixture.Seed.SeedUserAsync("PlayerOneFan");
        await fixture.Seed.SeedCommunityAsync("Example Crew", "Private", hidden);
        await fixture.Seed.SeedCommunityAsync("Sample Club", "PublicWithCode", seen);

        var songs = await _client.GetStringAsync("/Search/Songs/phoenix/old");
        var destinations = await _client.GetStringAsync("/Search/Destinations/phoenix/en-US/old");
        var people = await Named("PlayerOne");

        Assert.Contains("/Charts/phoenix/conflict", songs);
        Assert.Contains("Sample Club", destinations);
        Assert.All(new[] { songs, destinations }, body => Assert.DoesNotMatch(
            new Regex("PlayerOne|Example Crew", RegexOptions.IgnoreCase, TimeSpan.FromSeconds(1)), body));
        Assert.Equal($"/Player/{seen}", Assert.Single(people.EnumerateArray()).GetProperty("to").GetString());
    }

    [Fact]
    public async Task ABoardPlayerIsFoundAndNothingSaysTheyAreAPrivatePlayerOfTheSite()
    {
        var chart = await fixture.Seed.SeedPhoenixChartAsync("Gargoyle", 21, "Single");
        await fixture.Seed.SeedOfficialSnapshotAsync(chart, "Gargoyle S21", DateTimeOffset.UtcNow);
        var champion = (await Named("champ")).GetRawText();
        await fixture.Seed.LinkBoardPlayersAsync(await fixture.Seed.SeedUserAsync("Somebody", false));

        Assert.Contains("/OfficialLeaderboards/Players?player=", champion);
        Assert.Equal(champion, (await Named("champ")).GetRawText());
    }

    private async Task<JsonElement> Named(string name)
    {
        var response = await _client.PostAsync("/Search/People/phoenix",
            new FormUrlEncodedContent(new Dictionary<string, string> { ["name"] = name }));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }
}
