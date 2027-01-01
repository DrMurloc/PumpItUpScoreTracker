using System.Text.RegularExpressions;
using ScoreTracker.Data.Persistence;
using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Tests.E2E.Support;

namespace ScoreTracker.Tests.E2E.Http;

[Collection("E2E")]
public sealed class ChartListFirstResponseTests(E2EAppFixture fixture) : IAsyncLifetime
{
    private const int OfS22 = 30;
    private const string AskedFor = "/Charts?Filter=level%20%3D%20S22";

    private static readonly Regex ToAChart = new("href=\"(/Charts/phoenix-2/[^\"]+)\"", RegexOptions.CultureInvariant);

    private HttpClient _visitor = null!;
    private HttpClient _player = null!;
    private Guid _nightjar;

    public async Task InitializeAsync()
    {
        await fixture.ResetDatabaseAsync();
        var charts = new List<Guid>();
        for (var at = 1; at <= OfS22; at++) charts.Add(await fixture.Seed.SeedPhoenix2ChartAsync($"Song {at:00}", 22, "Single"));
        await fixture.Seed.SeedPhoenix2ChartAsync("Gargoyle", 21, "Double");
        _nightjar = await fixture.Seed.SeedUserAsync("NIGHTJAR");
        await fixture.Seed.SeedPhoenix2ScoresAsync([(_nightjar, charts[0], 971_204, false)]);
        (_visitor, _player) = (fixture.NewVisitor(MixEnum.Phoenix2), fixture.NewVisitor(MixEnum.Phoenix2));
        await _player.SignInAsync(_nightjar);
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
    [Trait("Verifies", "CHLIST-009")]
    public async Task ItIsTheListItsAddressAsksForWithALinkToEachChart()
    {
        await TurnItAsync(FeatureState.Live);

        var html = await _visitor.ReadAsync(AskedFor);

        Assert.Contains("<title>Charts on Phoenix 2", html, StringComparison.Ordinal);
        Assert.Matches("<h1[^>]*>[^<]*Charts</h1>", html);
        Assert.Contains("30 charts with", Words(html), StringComparison.Ordinal);
        Assert.Equal(24, ToAChart.Matches(html).Select(link => link.Groups[1].Value).Distinct().Count());
        Assert.DoesNotContain("Gargoyle", html, StringComparison.Ordinal);
        Assert.DoesNotContain("Not played", html, StringComparison.Ordinal);
    }

    [Fact]
    [Trait("Verifies", "CHLIST-005")]
    [Trait("Verifies", "CHLIST-013")]
    public async Task SignedInItHasThePlayersScoresAndAfterTheFirstAnswerNobodyWaitsForTheChartsAgain()
    {
        await TurnItAsync(FeatureState.Live);
        await _player.GetStringAsync(AskedFor);

        var visitors = await fixture.Statements.During(async () => await _visitor.GetStringAsync(AskedFor));
        string html = "";
        var players = await fixture.Statements.During(async () => html = await _player.ReadAsync(AskedFor));

        Assert.Contains("971,204", Words(html), StringComparison.Ordinal);
        Assert.DoesNotContain(visitors.Concat(players), statement => statement.Contains("[ChartMix]", StringComparison.Ordinal) || statement.Contains("[ChartSkillMetric]", StringComparison.Ordinal) || statement.Contains("[TierListEntry]", StringComparison.Ordinal));
        Assert.DoesNotContain(visitors, statement => statement.Contains("PhoenixRecord", StringComparison.Ordinal));
    }

    [Fact]
    [Trait("Verifies", "CHLIST-009")]
    [Trait("Verifies", "CHLIST-019")]
    [Trait("Verifies", "CHLIST-020")]
    public async Task OverAllMixesEachChartLinksToTheMixItsReadOnAndTheMixInViewAloneAsksNothingAboutTheOthers()
    {
        await TurnItAsync(FeatureState.Live);
        await fixture.Seed.SeedXXChartAsync("PICK ME", 17, "Single");

        var home = "";
        var statements = await fixture.Statements.During(async () => home = await _visitor.ReadAsync("/Charts"));
        var all = await _visitor.ReadAsync("/Charts?Mixes=All&Text=pick");

        Assert.Equal((true, false), (home.Contains("mx-which", StringComparison.Ordinal), home.Contains("piu-mixbar", StringComparison.Ordinal)));
        Assert.DoesNotContain(statements, statement => statement.Contains(MixIds.XX.ToString(), StringComparison.OrdinalIgnoreCase));
        Assert.Contains("<title>Charts on Phoenix 2", all, StringComparison.Ordinal);
        Assert.Contains("href=\"/Charts/xx/pick-me/s17\"", all, StringComparison.Ordinal);
        Assert.Matches("data-stop=\"XX\"[^>]*>.*?<b class=\"n\">1</b>", all);
        Assert.DoesNotContain("Gargoyle", all, StringComparison.Ordinal);
    }

    [Fact]
    public async Task WhatSomebodyWroteIntoTheAddressIsNeverHtml()
    {
        await TurnItAsync(FeatureState.Live);

        foreach (var address in new[] { "/Charts?Text=%3Cimg%20src%3Dx%20onerror%3Dalert(1)%3E", "/Charts?Filter=%3Cimg%20src%3Dx%20onerror%3Dalert(1)%3E", "/Charts?Sort=%3Cimg%20src%3Dx%20onerror%3Dalert(1)%3E&Page=%3Cimg%20src%3Dx%3E", $"/Charts?{string.Join('&', Enumerable.Repeat("Badges=%3Cimg%20src%3Dx%3E", 300))}" })
        {
            using var answer = await _visitor.GetAsync(address);

            Assert.True(answer.IsSuccessStatusCode, $"{address} answered {answer.StatusCode}");
            Assert.DoesNotContain("<img src=x", await answer.Content.ReadAsStringAsync(), StringComparison.Ordinal);
        }
    }

    [Theory]
    [InlineData(FeatureState.Dark)]
    [InlineData(FeatureState.SemiDark)]
    public async Task UntilItsLiveEverybodyButTheOwnerGetsTodaysListFromTheSameStatements(FeatureState state)
    {
        await TurnItAsync(state);
        using var owner = fixture.NewVisitor(MixEnum.Phoenix2);
        await owner.SignInAsync(await fixture.Seed.SeedOwnerAsync());
        await _player.GetStringAsync("/Charts");

        var html = "";
        var statements = await fixture.Statements.During(async () => html = await _player.ReadAsync("/Charts"));

        Assert.Contains("data-plain-list", html, StringComparison.Ordinal);
        Assert.Contains("<title>Song List and Charts", html, StringComparison.Ordinal);
        Assert.DoesNotContain("data-cl-first", html, StringComparison.Ordinal);
        Assert.DoesNotContain("src=\"js/chart-list", html, StringComparison.Ordinal);
        Assert.DoesNotContain(statements, statement => statement.Contains("SavedChart", StringComparison.Ordinal) || statement.Contains("PhoenixRecord", StringComparison.Ordinal));
        Assert.Equal(state == FeatureState.SemiDark, (await owner.ReadAsync("/Charts")).Contains("data-cl-first", StringComparison.Ordinal));
    }
}
