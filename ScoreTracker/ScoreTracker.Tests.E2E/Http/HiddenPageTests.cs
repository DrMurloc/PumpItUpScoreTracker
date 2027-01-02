using System.Net;
using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Tests.E2E.Support;

namespace ScoreTracker.Tests.E2E.Http;

[Collection("E2E")]
public sealed class HiddenPageTests(E2EAppFixture fixture) : IAsyncLifetime
{
    private HttpClient _visitor = null!;
    private Guid _player;

    public async Task InitializeAsync()
    {
        await fixture.ResetDatabaseAsync();
        await fixture.Seed.SeedPhoenixChartAsync("Conflict", 20, "Single");
        await fixture.Seed.SeedSongAsync("Slam", "Novasonic", (MixEnum.Phoenix, 5, "Single"));
        await fixture.Seed.SeedSongAsync("Another Truth", "Novasonic", (MixEnum.Phoenix, 7, "Single"));
        _player = await fixture.Seed.SeedUserAsync("PLAYERONE");
        await fixture.Seed.SeedRecapAsync(_player, """{ "facts": [] }""");
        _visitor = fixture.NewVisitor();
    }

    public Task DisposeAsync()
    {
        _visitor.Dispose();
        return Task.CompletedTask;
    }

    [Theory]
    [Trait("Verifies", "DECK-013")]
    [Trait("Verifies", "TOGGLE-002")]
    [Trait("Verifies", "TOGGLE-003")]
    [InlineData("/Leaderboards/Numbers", nameof(FeatureToggle.Leaderboards))]
    [InlineData("/Player/{0}/Recap/2026", nameof(FeatureToggle.Recap2026))]
    [InlineData("/Songs", nameof(FeatureToggle.EveryMix))]
    [InlineData("/Songs/conflict", nameof(FeatureToggle.EveryMix))]
    [InlineData("/Artists", nameof(FeatureToggle.EveryMix))]
    [InlineData("/Artists/novasonic", nameof(FeatureToggle.EveryMix))]
    [InlineData("/Mixes", nameof(FeatureToggle.EveryMix))]
    [InlineData("/Mixes/phoenix", nameof(FeatureToggle.EveryMix))]
    public async Task ItsAddressAnswersLikeOneNoPageHasButForTheOwner(string page, string toggle)
    {
        await fixture.Seed.SeedToggleAsync(toggle, nameof(FeatureState.SemiDark));
        var address = string.Format(page, _player);

        await MeetsTheMissPageAsync();
        await _visitor.SignInAsync(_player);
        await MeetsTheMissPageAsync();
        await _visitor.SignInAsync(await fixture.Seed.SeedOwnerAsync());
        using var forTheOwner = await _visitor.GetAsync(address);
        Assert.Equal(HttpStatusCode.OK, forTheOwner.StatusCode);

        async Task MeetsTheMissPageAsync()
        {
            using var answer = await _visitor.GetAsync(address);
            var miss = await answer.Content.ReadAsStringAsync();
            Assert.Equal(HttpStatusCode.NotFound, answer.StatusCode);
            Assert.Contains("nf-miss", miss);
            Assert.Contains("<title>PIU Scores</title>", miss);
            Assert.Contains($"redirectUrl={WebUtility.UrlEncode(address).Replace("%2F", "%2f")}", miss);
        }
    }
}
