using System.Net;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Tests.E2E.Support;

namespace ScoreTracker.Tests.E2E.Http;

[Collection("E2E")]
public sealed class MixPageTests(E2EAppFixture fixture) : IAsyncLifetime
{
    private const string Phoenix2 = "/Mixes/phoenix-2";

    private HttpClient _visitor = null!;
    private Guid _nightjar;

    public async Task InitializeAsync()
    {
        await fixture.ResetDatabaseAsync();
        await fixture.Seed.SeedToggleAsync(nameof(FeatureToggle.EveryMix), nameof(FeatureState.Live));
        var iolite = await fixture.Seed.SeedSongAsync("Iolite Sky", "Somebody", (MixEnum.Phoenix, 20, "Double"));
        var nxde = await fixture.Seed.SeedSongAsync("Nxde", "(G)I-DLE", (MixEnum.Phoenix, 17, "Single"), (MixEnum.Phoenix, 20, "Double"));
        var bamboo = await fixture.Seed.SeedSongAsync("Bamboo", "Somebody", (MixEnum.Phoenix2, 19, "Single"), (MixEnum.Phoenix2, 25, "Double"));
        await fixture.Seed.SeedChartOnAnotherMixAsync(iolite[0], MixEnum.Phoenix2, 21);
        await fixture.Seed.SeedUpdateAsync(MixEnum.Phoenix, "1.00.0", new DateOnly(2023, 7, 4), 10, [iolite[0], .. nxde]);
        await fixture.Seed.SeedUpdateAsync(MixEnum.Phoenix2, "1.00.0", new DateOnly(2026, 7, 9), 10, iolite[0]);
        await fixture.Seed.SeedUpdateAsync(MixEnum.Phoenix2, "1.03.0", new DateOnly(2026, 11, 24), 20, bamboo);
        _nightjar = await fixture.Seed.SeedUserAsync("NIGHTJAR");
        await fixture.Seed.SeedPhoenix2ScoresAsync([(_nightjar, iolite[0], 971_204, false)]);
        _visitor = fixture.NewVisitor(MixEnum.Phoenix2);
    }

    public Task DisposeAsync()
    {
        _visitor.Dispose();
        return Task.CompletedTask;
    }

    private static string Words(string html) => Regex.Replace(Regex.Replace(html, "<(script|style)[^>]*>.*?</\\1>|<[^>]+>", " ", RegexOptions.Singleline), "\\s+", " ");

    private async Task TurnItAsync(FeatureState state)
    {
        await using (var database = await fixture.DbContextFactory.CreateDbContextAsync()) await database.Database.ExecuteSqlAsync($"UPDATE [scores].[FeatureToggle] SET [State] = {state.ToString()}");
        fixture.ForgetWhatTheSiteKeeps();
    }

    [Fact]
    [Trait("Verifies", "MIXPAGE-010")]
    [Trait("Verifies", "SEO-010")]
    [Trait("Verifies", "SEO-022")]
    public async Task TheFirstAnswerOfAMixIsTheWholePageAndAsksNothingAboutAnybody()
    {
        await _visitor.GetStringAsync(Phoenix2);

        string uprated = "", left = "";
        var statements = await fixture.Statements.During(async () => (uprated, left) = (await _visitor.ReadAsync(Phoenix2), await _visitor.ReadAsync($"{Phoenix2}?Show=left")));

        Assert.Contains("<title>Phoenix 2 song list, and what changed | PIU Scores</title>", uprated, StringComparison.Ordinal);
        Assert.Matches("<link rel=\"canonical\" href=\"[^\"]+/Mixes/phoenix-2\"", left);
        Assert.Matches("\"@type\": ?\"Dataset\".*\"Uprated\",\"value\":1.*\"Left\",\"value\":2.*Pump It Up Phoenix\".*Pump It Up Phoenix 2\"", uprated);
        Assert.Equal(3, Regex.Matches(uprated, "<link rel=\"preload\" href=\"/fonts/barlow-condensed-[567]00\\.woff2\" as=\"font\"").Count);
        Assert.Contains("1 Uprated 0 Downrated 1 New songs 0 New charts 0 Came back 2 ", Words(uprated), StringComparison.Ordinal);
        Assert.All(new[] { "/Mixes/phoenix-2?Show=songs", "/Mixes/phoenix-2?Show=left", "/Songs/iolite-sky", "/Songs/bamboo", "/Mixes/phoenix-2/1.03.0", "/Mixes/phoenix" }, each => Assert.Contains($"href=\"{each}\"", uprated, StringComparison.Ordinal));
        Assert.All(new[] { "/Songs/nxde", "/Charts/phoenix/nxde/s17", "/Songs/iolite-sky", "/Songs/bamboo" }, each => Assert.Contains($"href=\"{each}\"", left, StringComparison.Ordinal));
        Assert.Empty(statements);
    }

    [Fact]
    [Trait("Verifies", "MIXPAGE-010")]
    [Trait("Verifies", "SEO-010")]
    [Trait("Verifies", "SEO-018")]
    public async Task SoAreTheListsAndAnUpdates()
    {
        await _visitor.GetStringAsync("/Mixes");

        string list = "", update = "";
        var statements = await fixture.Statements.During(async () => (list, update) = (await _visitor.ReadAsync("/Mixes"), await _visitor.ReadAsync($"{Phoenix2}/1.03.0")));

        Assert.Contains("<title>Mixes since 1999 | PIU Scores</title>", list, StringComparison.Ordinal);
        Assert.Equal(33, Regex.Matches(list, "<li[^>]*><a href=\"/Mixes/[^\"/]+\"><span class=\"y\">").Count);
        Assert.Contains("2026 Phoenix 2 2 songs, 3 charts", Words(list), StringComparison.Ordinal);
        Assert.Contains("<title>Phoenix 2 v1.03.0: 1 song, 2 charts | PIU Scores</title>", update, StringComparison.Ordinal);
        Assert.Matches("\"@type\": ?\"VideoGame\".*\"softwareVersion\":\"1.03.0\".*\"datePublished\":\"2026-11-24\"", update);
        Assert.Contains("1 new song. The hardest is Bamboo D25", Words(update), StringComparison.Ordinal);
        Assert.Empty(statements);
    }

    [Fact]
    [Trait("Verifies", "MIXPAGE-003")]
    [Trait("Verifies", "MIXPAGE-010")]
    public async Task APlayersOwnNumberStandsInItAsItArrivesAndInNobodyElses()
    {
        using var player = fixture.NewVisitor(MixEnum.Phoenix2);
        await player.SignInAsync(_nightjar);

        var theirs = await player.ReadAsync(Phoenix2);
        using var answer = await _visitor.GetAsync(Phoenix2);

        Assert.Contains("You’ve passed 1 of 3 .", Words(theirs), StringComparison.Ordinal);
        Assert.DoesNotContain("You’ve passed", await answer.Content.ReadAsStringAsync(), StringComparison.Ordinal);
        Assert.NotEqual(true, answer.Headers.CacheControl?.Public);
    }

    [Theory]
    [Trait("Verifies", "MIXPAGE-002")]
    [Trait("Verifies", "PAGE-012")]
    [InlineData("/Mixes/no-such-mix")]
    [InlineData("/Mixes/phoenix-2/2.12.0")]
    [InlineData("/Mixes/phoenix-2/release")]
    [InlineData("/Mixes/%3Cimg%20src%3Dx%20onerror%3Dalert(1)%3E")]
    [InlineData("/Mixes/phoenix-2/%22%3E%3Cimg%20src%3Dx%3E")]
    [InlineData("/Mixes/%ED%94%BC%EB%8B%89%EC%8A%A4-%D8%AD%D8%A8-%E5%A4%9C-%F0%9F%8C%99")]
    [InlineData("/Mixes/long")]
    public async Task AnAddressNoMixHasSaysSoInItsOwnWordsAndIsNeverHtml(string address)
    {
        if (address == "/Mixes/long") address += string.Concat(Enumerable.Repeat("-and-longer", 180));

        using var answer = await _visitor.GetAsync(address);
        var html = await answer.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.NotFound, answer.StatusCode);
        Assert.Contains("Nothing at this address", html, StringComparison.Ordinal);
        Assert.Contains("<title>PIU Scores</title>", html, StringComparison.Ordinal);
        Assert.DoesNotContain("<img src=x", html, StringComparison.Ordinal);
    }

    [Theory]
    [Trait("Verifies", "MIXPAGE-002")]
    [InlineData("/Mixes/phoenix-2/1.00.0", "/Mixes/phoenix-2")]
    [InlineData("/mixes/PHOENIX/1.00.0", "/Mixes/phoenix")]
    public async Task WhatAMixCameOutWithLeadsToTheMix(string address, string leadsTo)
    {
        using var answer = await _visitor.GetAsync(address);

        Assert.Equal((HttpStatusCode.Found, leadsTo), (answer.StatusCode, answer.Headers.Location?.OriginalString));
    }

    [Theory]
    [Trait("Verifies", "MIXPAGE-004")]
    [InlineData("?From=phoenix-2&Show=%3Cimg%20src%3Dx%3E")]
    [InlineData("?From=pro&Show=back")]
    [InlineData("?From=%22%3E%3Cimg%20src%3Dx%3E&Show=UP")]
    [InlineData("?From=&Show=&Show=left&From=xx")]
    public async Task WhatCantBeReadIsLeftOutOfTheAddress(string query)
    {
        var html = await _visitor.ReadAsync($"{Phoenix2}{query}");

        Assert.Contains("href=\"/Mixes/phoenix-2?Show=up\" data-kind=\"Uprated\" aria-current=\"true\"", html, StringComparison.Ordinal);
        Assert.DoesNotContain("<img src=x", await _visitor.GetStringAsync($"{Phoenix2}{query}"), StringComparison.Ordinal);
    }

    [Fact]
    [Trait("Verifies", "MIXPAGE-009")]
    [Trait("Verifies", "SEO-014")]
    [Trait("Verifies", "TOGGLE-003")]
    public async Task OnlyOnceItsLiveDoTheAddressesOfMixChangesTheMenuAndTheSitemapLeadToIt()
    {
        using var oldest = await _visitor.GetAsync("/ChartCompare");
        using var old = await _visitor.GetAsync("/MixChanges/xx/phoenix-2");
        var (menu, listed) = (await _visitor.GetStringAsync("/Charts"), await _visitor.GetStringAsync("/sitemap.xml"));

        Assert.Equal((HttpStatusCode.MovedPermanently, "/MixChanges"), (oldest.StatusCode, oldest.Headers.Location?.OriginalString));
        Assert.Equal((HttpStatusCode.Found, "/Mixes/phoenix-2?From=xx&Show=up", true), (old.StatusCode, old.Headers.Location?.OriginalString, old.Headers.CacheControl?.NoStore));
        Assert.Equal((false, true, true, false), (menu.Contains("\"/MixChanges\"", StringComparison.Ordinal), listed.Contains("/Mixes/phoenix-2/1.03.0</loc>", StringComparison.Ordinal), listed.Contains("/Mixes</loc>", StringComparison.Ordinal), listed.Contains("/MixChanges", StringComparison.Ordinal)));

        await TurnItAsync(FeatureState.SemiDark);
        using var stillThere = await _visitor.GetAsync("/MixChanges/xx/phoenix-2");
        var before = await stillThere.Content.ReadAsStringAsync();
        listed = await _visitor.GetStringAsync("/sitemap.xml");
        Assert.Equal((HttpStatusCode.OK, null), (stillThere.StatusCode, stillThere.Headers.CacheControl?.NoStore is true ? "no-store" : null));
        Assert.Contains("<title>Mix Changes: XX to Phoenix 2 | PIU Scores</title>", before, StringComparison.Ordinal);
        Assert.Contains("\"/MixChanges\"", before, StringComparison.Ordinal);
        Assert.DoesNotContain("/Mixes", before, StringComparison.Ordinal);
        Assert.Equal((true, false), (listed.Contains("/MixChanges/phoenix/phoenix-2</loc>", StringComparison.Ordinal), listed.Contains("/Mixes", StringComparison.Ordinal)));
    }
}
