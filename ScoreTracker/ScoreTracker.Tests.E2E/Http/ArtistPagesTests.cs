using System.Net;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Tests.E2E.Support;

namespace ScoreTracker.Tests.E2E.Http;

[Collection("E2E")]
public sealed class ArtistPagesTests(E2EAppFixture fixture) : IAsyncLifetime
{
    private const string Max = "/Artists/max";
    private const string Nimgo = "/StepArtists/nimgo";

    private HttpClient _visitor = null!;
    private HttpClient _player = null!;

    public async Task InitializeAsync()
    {
        await fixture.ResetDatabaseAsync();
        await TurnItAsync(FeatureState.Live);
        var paradoxx = await fixture.Seed.SeedSongAsync("Paradoxx", "SLAM & Nato", (MixEnum.Phoenix2, 26, "Single"), (MixEnum.XX, 24, "Double"));
        var nineteenFifty = await fixture.Seed.SeedSongAsync("1950", "SLAM", (MixEnum.Phoenix2, 19, "Single"));
        var fourNT = await fixture.Seed.SeedSongAsync("4NT", "PODA", (MixEnum.Phoenix2, 21, "Single"));
        await fixture.Seed.CreditStepsAsync("EXC & NIMGO", paradoxx);
        await fixture.Seed.CreditStepsAsync("NIMGO", nineteenFifty);
        await fixture.Seed.CreditStepsAsync("MANWOL", fourNT);
        await fixture.Seed.SeedSongAsync("Trap", "</script><img src=x onerror=alert(1)>\"'", (MixEnum.Phoenix2, 5, "Single"));
        await fixture.Seed.SeedSongAsync("Trap Again", "</script><img src=x onerror=alert(1)>\"'", (MixEnum.Phoenix2, 6, "Single"));
        var nightjar = await fixture.Seed.SeedUserAsync("NIGHTJAR");
        await fixture.Seed.SeedPhoenix2ScoresAsync([(nightjar, nineteenFifty[0], 971_204, false)]);
        (_visitor, _player) = (fixture.NewVisitor(MixEnum.Phoenix2), fixture.NewVisitor(MixEnum.Phoenix2));
        await _player.SignInAsync(nightjar);
    }

    public Task DisposeAsync()
    {
        _visitor.Dispose();
        _player.Dispose();
        return Task.CompletedTask;
    }

    private async Task TurnItAsync(FeatureState state)
    {
        await using (var database = await fixture.DbContextFactory.CreateDbContextAsync()) await database.Database.ExecuteSqlAsync($"DELETE FROM [scores].[FeatureToggle]");
        await fixture.Seed.SeedToggleAsync(nameof(FeatureToggle.EveryMix), state.ToString());
        fixture.ForgetWhatTheSiteKeeps();
    }

    private static string Words(string html) => Regex.Replace(Regex.Replace(html, "<(script|style)[^>]*>.*?</\\1>|<[^>]+>", " ", RegexOptions.Singleline), "\\s+", " ");

    private static string[] LinksTo(string root, string html) => [.. Regex.Matches(html, $"href=\"({root}/[^\"?]+)").Select(link => link.Groups[1].Value).Distinct()];

    [Theory]
    [Trait("Verifies", "ARTIST-009")]
    [Trait("Verifies", "SEO-021")]
    [InlineData(Max, "MAX: 2 songs and every chart", "MusicGroup", "MAX Also as SLAM, SLAM & Nato Nobody has more songs in the catalog.", "/Songs/paradoxx /Songs/1950")]
    [InlineData(Nimgo, "NIMGO, step artist: 3 charts", "Person", "NIMGO Nobody has more charts.", "/Charts/phoenix-2/1950/s19 /Charts/phoenix-2/paradoxx/s26")]
    public async Task APageIsWholeInTheFirstAnswerAndOnceOpenedAsksNothingAboutAnybody(string address, string title, string kind, string says, string leadsTo)
    {
        await _visitor.GetStringAsync(address);

        var html = "";
        var statements = await fixture.Statements.During(async () => html = await _visitor.ReadAsync(address));

        Assert.Contains($"<title>{title} | PIU Scores</title>", html, StringComparison.Ordinal);
        Assert.Matches($"<link rel=\"canonical\" href=\"[^\"]+{address}\"", html);
        Assert.Matches($"\"@type\": ?\"{kind}\"", html);
        Assert.Contains(says, Words(html), StringComparison.Ordinal);
        Assert.All(leadsTo.Split(' '), each => Assert.Contains($"href=\"{each}\"", html, StringComparison.Ordinal));
        Assert.Equal(3, Regex.Matches(html, "<link rel=\"preload\" href=\"/fonts/barlow-condensed-[567]00\\.woff2\" as=\"font\"").Count);
        Assert.Empty(statements);
    }

    [Theory]
    [Trait("Verifies", "ARTIST-001")]
    [Trait("Verifies", "ARTIST-009")]
    [Trait("Verifies", "SEO-018")]
    [InlineData("/Artists", "Song Artists on Phoenix 2", "Song Artists", "/Artists/max")]
    [InlineData("/StepArtists?", "Step Artists on Phoenix 2", "Step Artists", "/StepArtists/nimgo")]
    public async Task AListIsInTheFirstAnswerToo(string address, string title, string heading, string first)
    {
        await _visitor.GetStringAsync(address);

        var html = "";
        var statements = await fixture.Statements.During(async () => html = await _visitor.ReadAsync(address));

        Assert.Contains($"<title>{title} | PIU Scores</title>", html, StringComparison.Ordinal);
        Assert.Matches($"<h1>[^<]*{heading}</h1>", html);
        Assert.Contains(first, LinksTo(first[..first.LastIndexOf('/')], html));
        Assert.Contains("/Songs/4nt", LinksTo("/Songs", html));
        Assert.DoesNotContain(statements, statement => statement.Contains("PhoenixRecord", StringComparison.Ordinal) || statement.Contains("[ChartMix]", StringComparison.Ordinal));
    }

    [Fact]
    [Trait("Verifies", "ARTIST-006")]
    [Trait("Verifies", "ARTIST-007")]
    [Trait("Verifies", "ARTIST-009")]
    public async Task APlayersOwnNumbersStandInItAsItArrivesAndInNobodyElses()
    {
        var (theirs, songs) = (await _player.ReadAsync(Nimgo), await _player.ReadAsync(Max));
        using var answer = await _visitor.GetAsync(Nimgo);
        var visitors = WebUtility.HtmlDecode(await answer.Content.ReadAsStringAsync());

        Assert.Contains("You’ve passed 1 of 2 on Phoenix 2.", Words(theirs), StringComparison.Ordinal);
        Assert.Contains("You’ve passed 1 of 2 on Phoenix 2.", Words(songs), StringComparison.Ordinal);
        Assert.Contains("97", Words(theirs[theirs.IndexOf("Most played", StringComparison.Ordinal)..]), StringComparison.Ordinal);
        Assert.Contains("Sign in to see how many of the 2 charts on Phoenix 2 you’ve passed.", Words(visitors), StringComparison.Ordinal);
        Assert.DoesNotContain("data-state=\"passed\"", visitors, StringComparison.Ordinal);
        Assert.NotEqual(true, answer.Headers.CacheControl?.Public);
    }

    [Theory]
    [Trait("Verifies", "ARTIST-003")]
    [InlineData("/Artists/poda", "/Songs/4nt")]
    [InlineData("/Artists/PODA?Mixes=All", "/Songs/4nt")]
    [InlineData("/StepArtists/manwol", "/Songs/4nt")]
    public async Task SomebodyWithOneLeadsToItsSong(string address, string song)
    {
        using var answer = await _visitor.GetAsync(address);

        Assert.Equal((HttpStatusCode.Redirect, song), (answer.StatusCode, answer.Headers.Location?.OriginalString));
    }

    [Theory]
    [Trait("Verifies", "ARTIST-003")]
    [Trait("Verifies", "PAGE-012")]
    [InlineData("nobody")]
    [InlineData("max-2")]
    [InlineData("-2")]
    [InlineData("slam-nato")]
    [InlineData("SLAM%20%26%20Nato")]
    [InlineData("%3Cimg%20src%3Dx%20onerror%3Dalert(1)%3E")]
    [InlineData("%EC%8A%A4%ED%8A%B8-%D8%AD%D8%A8-%E5%A4%9C-%F0%9F%8C%99")]
    [InlineData("%0A'--%3B")]
    [InlineData("")]
    public async Task ANameNobodyHasSaysSoAndIsNeverHtml(string written)
    {
        foreach (var root in new[] { "/Artists", "/StepArtists" })
        {
            using var answer = await _visitor.GetAsync($"{root}/{(written == "" ? string.Concat(Enumerable.Repeat("name-", 400)) : written)}");
            var html = await answer.Content.ReadAsStringAsync();

            Assert.Equal(HttpStatusCode.NotFound, answer.StatusCode);
            Assert.Contains("Nothing at this address", html, StringComparison.Ordinal);
            Assert.Contains("<title>PIU Scores</title>", html, StringComparison.Ordinal);
            Assert.DoesNotContain("<img src=x", html, StringComparison.Ordinal);
        }
    }

    [Theory]
    [Trait("Verifies", "ARTIST-004")]
    [InlineData("?Mixes=%3Cimg%20src%3Dx%3E&Filter=%3Cimg%20src%3Dx%3E&Show=%3Cimg%20src%3Dx%3E&Sort=%3Cimg%20src%3Dx%3E")]
    [InlineData("?Show=99&Show=All&Mixes=All&Filter=level%20%3D%20%22")]
    public async Task WhateverIsWrittenBehindItThePageOpensAndANameWithATagInItIsText(string query)
    {
        foreach (var address in new[] { Max, Nimgo, "/Artists/scriptimg-srcx-onerroralert1" })
        {
            using var answer = await _visitor.GetAsync($"{address}{query}");
            var html = await answer.Content.ReadAsStringAsync();

            Assert.True(answer.IsSuccessStatusCode, $"{address}{query} answered {answer.StatusCode}");
            Assert.DoesNotContain("<img src=x", html, StringComparison.Ordinal);
        }

        Assert.DoesNotContain("<img src=x", await _visitor.GetStringAsync($"/Artists{query}"), StringComparison.Ordinal);
    }

    [Theory]
    [Trait("Verifies", "ARTIST-001")]
    [Trait("Verifies", "CHLIST-008")]
    [Trait("Verifies", "TOGGLE-002")]
    [InlineData(FeatureState.Dark, false, false)]
    [InlineData(FeatureState.SemiDark, false, true)]
    [InlineData(FeatureState.Live, true, true)]
    public async Task TheOldAddressOfTheStepArtistsLeadsToTheChartListForWhomeverTheListIsHidden(FeatureState state, bool isOpen, bool isOpenForTheOwner)
    {
        await TurnItAsync(state);
        using var owner = fixture.NewVisitor(MixEnum.Phoenix2);
        await owner.SignInAsync(await fixture.Seed.SeedOwnerAsync());

        foreach (var (who, opens) in new[] { (_visitor, isOpen), (_player, isOpen), (owner, isOpenForTheOwner) })
        {
            using var answer = await who.GetAsync("/stepartists?Page=2");

            Assert.Equal(opens ? (HttpStatusCode.OK, null) : (HttpStatusCode.Redirect, "/Charts"), (answer.StatusCode, answer.Headers.Location?.OriginalString));
        }
    }

    [Fact]
    [Trait("Verifies", "ARTIST-008")]
    [Trait("Verifies", "CPAGE-009")]
    [Trait("Verifies", "SEO-014")]
    [Trait("Verifies", "TOGGLE-003")]
    public async Task OnlyOnceItsLiveDoASongAChartTheListsAndTheSitemapLeadToThem()
    {
        const string chart = "/Charts/phoenix-2/paradoxx/s26";
        var (song, page, list, sitemap) = (await _visitor.ReadAsync("/Songs/paradoxx"), await _visitor.ReadAsync(chart), await _visitor.ReadAsync("/Charts"), await _visitor.GetStringAsync("/sitemap.xml"));
        await TurnItAsync(FeatureState.SemiDark);

        Assert.Equal([Max], LinksTo("/Artists", song));
        Assert.Equal([Max], LinksTo("/Artists", page));
        Assert.Equal(["/StepArtists/exc", Nimgo], LinksTo("/StepArtists", page));
        Assert.All(new[] { "href=\"/Artists\"", "href=\"/StepArtists?\"" }, tab => Assert.Contains(tab, list, StringComparison.Ordinal));
        Assert.Equal(["/Artists/max", "/Artists/scriptimg-srcx-onerroralert1", "/StepArtists/exc", "/StepArtists/nimgo", "/Artists", "/StepArtists"], Regex.Matches(sitemap, "<loc>https?://[^/]+(/(?:Step)?Artists[^<]*)</loc>").Select(line => line.Groups[1].Value));
        foreach (var address in new[] { chart, "/Charts", "/sitemap.xml" }) Assert.DoesNotContain("Artists", Regex.Replace(await _visitor.ReadAsync(address), "<(script|style)[^>]*>.*?</\\1>", "", RegexOptions.Singleline), StringComparison.Ordinal);
    }
}
