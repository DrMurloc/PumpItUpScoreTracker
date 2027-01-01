using System.Net;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Tests.E2E.Support;

namespace ScoreTracker.Tests.E2E.Http;

[Collection("E2E")]
public sealed class SongPageTests(E2EAppFixture fixture) : IAsyncLifetime
{
    private const string GoodNight = "/Songs/good-night";

    private HttpClient _visitor = null!;
    private HttpClient _player = null!;
    private Guid[] _charts = [];

    public async Task InitializeAsync()
    {
        await fixture.ResetDatabaseAsync();
        await TurnItAsync(FeatureState.Live);
        _charts = await fixture.Seed.SeedSongAsync("Good Night", "Dreamcatcher", (MixEnum.Phoenix2, 20, "Single"), (MixEnum.Phoenix, 8, "Double"), (MixEnum.XX, 3, "DoublePerformance"));
        await fixture.Seed.SeedChartOnAnotherMixAsync(_charts[0], MixEnum.XX, 19);
        await fixture.Seed.SeedSongAsync("Step", "KARA", (MixEnum.Phoenix2, 7, "Single"), (MixEnum.Phoenix2, 9, "Double"));
        await fixture.Seed.SeedSongAsync("STEP", "SID-Sound", (MixEnum.XX, 12, "Single"));
        var nightjar = await fixture.Seed.SeedUserAsync("NIGHTJAR");
        await fixture.Seed.SeedPhoenix2ScoresAsync([(nightjar, _charts[0], 971_204, false)]);
        (_visitor, _player) = (fixture.NewVisitor(MixEnum.Phoenix2), fixture.NewVisitor(MixEnum.Phoenix2));
        await _player.SignInAsync(nightjar);
    }

    public Task DisposeAsync()
    {
        _visitor.Dispose();
        _player.Dispose();
        return Task.CompletedTask;
    }

    private Task TurnItAsync(FeatureState state) => fixture.Seed.SeedToggleAsync(nameof(FeatureToggle.EveryMix), state.ToString());

    private static string Words(string html) => Regex.Replace(Regex.Replace(html, "<(script|style)[^>]*>.*?</\\1>|<[^>]+>", " ", RegexOptions.Singleline), "\\s+", " ");

    [Fact]
    [Trait("Verifies", "SONGPAGE-009")]
    [Trait("Verifies", "SEO-020")]
    public async Task TheFirstAnswerIsTheWholePageAndAsksNothingAboutAnybody()
    {
        await _visitor.GetStringAsync(GoodNight);

        var html = "";
        var statements = await fixture.Statements.During(async () => html = await _visitor.ReadAsync(GoodNight));

        Assert.Contains("<title>Good Night by Dreamcatcher: 3 charts | PIU Scores</title>", html, StringComparison.Ordinal);
        Assert.Matches("<link rel=\"canonical\" href=\"[^\"]+/Songs/good-night\"", html);
        Assert.Matches("\"@type\": ?\"MusicRecording\"", html);
        Assert.Equal(3, Regex.Matches(html, "<link rel=\"preload\" href=\"/fonts/barlow-condensed-[567]00\\.woff2\" as=\"font\"").Count);
        Assert.Equal(3, Regex.Matches(html, "<a class=\"hit\" href=\"/Charts/[^\"]+\"").Count);
        Assert.Contains("href=\"/Charts/xx/good-night/dp3\"", html, StringComparison.Ordinal);
        Assert.Contains("What happened to it XX Arrives with S19 DP3 Phoenix", Words(html), StringComparison.Ordinal);
        Assert.Contains("This is the only song by Dreamcatcher in the catalog.", Words(html), StringComparison.Ordinal);
        Assert.Contains("Do you play it? These gaps are for your scores", Words(html), StringComparison.Ordinal);
        Assert.Empty(statements);
    }

    [Fact]
    [Trait("Verifies", "SEO-018")]
    [Trait("Verifies", "SONGPAGE-001")]
    [Trait("Verifies", "SONGPAGE-009")]
    public async Task TheListOfSongsIsInTheFirstAnswerToo()
    {
        await _visitor.GetStringAsync("/Songs");

        var html = "";
        var statements = await fixture.Statements.During(async () => html = await _visitor.ReadAsync("/Songs"));
        var all = await _visitor.ReadAsync("/Songs?Mixes=All&Text=sid&Filter=%3Cimg%20src%3Dx%20onerror%3Dalert(1)%3E&Sort=%3Cimg%20src%3Dx%3E");

        Assert.Contains("<title>Phoenix 2 song list | PIU Scores</title>", html, StringComparison.Ordinal);
        Assert.Matches("<h1>Songs</h1>", html);
        Assert.Equal(["/Songs/good-night", "/Songs/step-kara"], Regex.Matches(html, "class=\"name\" href=\"(/Songs/[^\"]+)\"").Select(song => song.Groups[1].Value).Distinct());
        Assert.Contains("href=\"/Charts/phoenix-2/step/s7\"", html, StringComparison.Ordinal);
        Assert.DoesNotContain(statements, statement => statement.Contains("PhoenixRecord", StringComparison.Ordinal) || statement.Contains("[ChartMix]", StringComparison.Ordinal));
        Assert.DoesNotContain("<img src=x", await _visitor.GetStringAsync("/Songs?Text=%3Cimg%20src%3Dx%3E&Filter=%3Cimg%20src%3Dx%3E"), StringComparison.Ordinal);
        Assert.NotEmpty(all);
    }

    [Fact]
    [Trait("Verifies", "SONGPAGE-004")]
    [Trait("Verifies", "SONGPAGE-009")]
    public async Task APlayersOwnBestsStandInItAsItArrivesAndInNobodyElses()
    {
        var theirs = await _player.ReadAsync(GoodNight);
        var statements = await fixture.Statements.During(async () => await _player.GetStringAsync(GoodNight));
        using var answer = await _visitor.GetAsync(GoodNight);
        var visitors = await answer.Content.ReadAsStringAsync();

        Assert.Contains("971,204", Words(theirs), StringComparison.Ordinal);
        Assert.DoesNotContain("Do you play it?", theirs, StringComparison.Ordinal);
        Assert.DoesNotContain(statements, statement => statement.Contains("[ChartMix]", StringComparison.Ordinal));
        Assert.DoesNotContain("971,204", visitors, StringComparison.Ordinal);
        Assert.NotEqual(true, answer.Headers.CacheControl?.Public);
    }

    [Theory]
    [Trait("Verifies", "SONGPAGE-002")]
    [InlineData("/Songs/step-kara", "Step by KARA")]
    [InlineData("/Songs/step-sid-sound", "STEP by SID-Sound")]
    [InlineData("/Songs/step", "Step, two songs")]
    [InlineData("/Songs/Good-NIGHT", "Good Night by Dreamcatcher")]
    public async Task EachOfTwoSongsOfOneNameHasItsAddressAndTheOneTheyShareLeadsToBoth(string address, string title)
    {
        var html = await _visitor.ReadAsync(address);

        Assert.Contains($"<title>{title}", html, StringComparison.Ordinal);
        if (address == "/Songs/step") Assert.All(new[] { "/Songs/step-kara", "/Songs/step-sid-sound" }, each => Assert.Contains($"href=\"{each}\"", html, StringComparison.Ordinal));
    }

    [Theory]
    [Trait("Verifies", "PAGE-012")]
    [Trait("Verifies", "SONGPAGE-002")]
    [InlineData("no-such-song")]
    [InlineData("good-night-2")]
    [InlineData("-2")]
    [InlineData("%3Cimg%20src%3Dx%20onerror%3Dalert(1)%3E")]
    [InlineData("%EC%8A%A4%ED%8A%B8-%D8%AD%D8%A8-%E5%A4%9C-%F0%9F%8C%99")]
    [InlineData("%0A'--%3B")]
    [InlineData("")]
    public async Task AnAddressNoSongHasSaysSoInItsOwnWordsAndIsNeverHtml(string written)
    {
        var address = $"/Songs/{(written == "" ? string.Concat(Enumerable.Repeat("night-", 340)) : written)}";

        using var answer = await _visitor.GetAsync(address);
        var html = await answer.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.NotFound, answer.StatusCode);
        Assert.Contains("Nothing at this address", html, StringComparison.Ordinal);
        Assert.Contains("href=\"/Songs?Mixes=All\"", html, StringComparison.Ordinal);
        Assert.Contains("<title>PIU Scores</title>", html, StringComparison.Ordinal);
        Assert.DoesNotContain("<img src=x", html, StringComparison.Ordinal);
    }

    [Fact]
    [Trait("Verifies", "CPAGE-009")]
    [Trait("Verifies", "SEO-014")]
    [Trait("Verifies", "TOGGLE-003")]
    public async Task OnlyOnceItsLiveDoAChartsPageAndTheSitemapLeadToIt()
    {
        const string chart = "/Charts/phoenix-2/good-night/s20";
        var (live, listed) = (await _visitor.ReadAsync(chart), await _visitor.GetStringAsync("/sitemap.xml"));
        await using (var database = await fixture.DbContextFactory.CreateDbContextAsync()) await database.Database.ExecuteSqlAsync($"UPDATE [scores].[FeatureToggle] SET [State] = {nameof(FeatureState.SemiDark)}");
        fixture.ForgetWhatTheSiteKeeps();

        Assert.Equal((true, true), (live.Contains($"href=\"{GoodNight}\"", StringComparison.Ordinal), listed.Contains($"{GoodNight}</loc>", StringComparison.Ordinal)));
        Assert.DoesNotContain("href=\"/Songs", await _visitor.ReadAsync(chart), StringComparison.Ordinal);
        Assert.DoesNotContain("/Songs", await _visitor.GetStringAsync("/sitemap.xml"), StringComparison.Ordinal);
    }
}
