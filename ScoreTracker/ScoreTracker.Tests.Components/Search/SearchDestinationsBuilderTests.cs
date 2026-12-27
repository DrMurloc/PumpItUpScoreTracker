using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Web;
using ScoreTracker.Web.Services.Navigation;
using ScoreTracker.Web.Services.Search;
using Xunit;

namespace ScoreTracker.Tests.Components.Search;

public sealed class SearchDestinationsBuilderTests
{
    internal static readonly IStringLocalizer<App> Texts = new StringLocalizer<App>(
        new ResourceManagerStringLocalizerFactory(
            Options.Create(new LocalizationOptions { ResourcesPath = "Resources" }), NullLoggerFactory.Instance));

    private static SearchDestinations Build(string language, MixEnum mix = MixEnum.Phoenix2, bool isSignedIn = true,
        params Chart[] charts)
    {
        return Build(language, true, mix, isSignedIn, charts);
    }

    private static SearchDestinations Build(string language, bool isAccountPageOn, MixEnum mix = MixEnum.Phoenix2,
        bool isSignedIn = true, params Chart[] charts)
    {
        var viewer = new DestinationViewer(isSignedIn, isSignedIn,
            toggle => isAccountPageOn || toggle != FeatureToggle.AccountPage);
        return new SearchDestinationsBuilder(Texts, mix, language).Build(
            Destinations.Offered(mix, viewer).Select(d => d.WhereItIsFor(viewer)), isSignedIn, charts,
            new[] { "World", "Example Crew", "Brazil" });
    }

    private static Chart Chart(MixEnum mix, ChartType type, int level)
    {
        return ChartSlugsTests.BuildChart(mix: mix, type: type, level: level);
    }

    private static SearchPage Page(SearchDestinations file, string id)
    {
        return file.Pages.Single(p => p.Id == id);
    }

    [Fact]
    public void APageHasItsNameInTheLanguageAskedForAndInEnglishBesideIt()
    {
        var english = Page(Build("en-US"), "tier-lists");
        var portuguese = Page(Build("pt-BR"), "tier-lists");

        Assert.Equal(("Tier Lists", "See which charts in a folder are easy or hard"), (english.Name, english.Line));
        Assert.Contains("difficulty", english.Words);
        Assert.Null(english.English);
        Assert.Equal("Faixas de dificuldade", portuguese.Name);
        Assert.Equal(("Tier Lists", english.Line), (portuguese.English!.Name, portuguese.English.Line));
        Assert.Equal(english.Words, portuguese.English.Words);
        Assert.NotEqual(english.Words, portuguese.Words);
        Assert.True(portuguese.InMenu);
    }

    [Theory]
    [Trait("Verifies", "SEARCH-017")]
    [InlineData("account-language", "Language", "Language")]
    [InlineData("account-site-theme", "Site Theme", "Site colors")]
    [InlineData("account-public-profile", "Public profile", "Who can see you")]
    [InlineData("account-choose-an-avatar", "Choose an avatar", "Your name and picture")]
    [InlineData("account-download-scores", "Download Scores", "Your data")]
    [InlineData("account-rise-linked", "RISE linked", "RISE songs")]
    [InlineData("account-sign-in-methods", "Sign-In Methods", "Ways to sign in")]
    [InlineData("account-api", "API", "For your own programs")]
    [InlineData("account-peers-score-colors", "Peers & score colors", "Your peers")]
    [InlineData("account-merge-accounts", "Merge Accounts", "Merge another account")]
    [InlineData("your-data-undo", "Undo", "Undo an import")]
    [InlineData("your-data-delete", "Delete", "Delete scores and other data")]
    [InlineData("account-score-colors", null, "Score colors and glow")]
    [InlineData("account-community-tools", null, "Community tools")]
    [InlineData("account-hardmode", null, "Hardmode")]
    public void WhereTheNewAccountPageIsOnASettingHasItsNewNameAndTheOldOneFindsItInEveryLanguage(string id, string? before, string now)
    {
        foreach (var language in SupportedCultures.Codes())
        {
            var was = Build(language, isAccountPageOn: false).Pages.SingleOrDefault(p => p.Id == id);
            var page = Page(Build(language), id);

            Assert.Equal(before, was?.English?.Name ?? was?.Name);
            Assert.Equal(now, page.English?.Name ?? page.Name);
            Assert.Null(was?.OldNames);
            if (was == null || was.Name == page.Name) continue;
            Assert.Equal(was.Words, page.Words);
            Assert.Equal(was.English?.Words, page.English?.Words);
            Assert.Equal(new[] { was.Name, was.English?.Name }.OfType<string>().Distinct(), page.OldNames);
        }
    }

    [Theory]
    [InlineData("charts", "Songs & Charts", null)]
    [InlineData("pumbility", "My Progress", null)]
    [InlineData("discord", "Community", null)]
    [InlineData("account", "Account", null)]
    [InlineData("about", null, null)]
    [InlineData("charts-to-do", "Charts", "Charts")]
    [InlineData("rankings-completion", "Rankings", "Rankings")]
    [InlineData("piu-scores-leaderboards-rankings", "PIU Scores", "PIU Scores Leaderboards")]
    [InlineData("official-leaderboards-rankings", "Official", "Official Leaderboards")]
    [InlineData("your-data-delete", "Your Data", "Your Data")]
    public void APageSaysWhereItLives(string id, string? where, string? under)
    {
        var page = Page(Build("en-US"), id);

        Assert.Equal((where, under), (page.Where, page.Under));
    }

    [Fact]
    public void WhereAPageLivesIsInTheLanguageAskedForAndWhatItBelongsToStaysEnglishForTheMatching()
    {
        var page = Page(Build("ko-KR"), "official-leaderboards-players");

        Assert.Equal(("공식", "Official Leaderboards"), (page.Where, page.Under));
    }

    [Fact]
    public void WhatNeedsAnAccountIsMarkedForAVisitorAlone()
    {
        Assert.True(Page(Build("en-US", isSignedIn: false), "import-scores").SignIn);
        Assert.False(Page(Build("en-US", isSignedIn: false), "charts").SignIn);
        Assert.DoesNotContain(Build("en-US").Pages, p => p.SignIn);
    }

    [Fact]
    public void WhatDependsOnThePersonStaysOpen()
    {
        var file = Build("en-US", MixEnum.Phoenix);

        Assert.Equal("/Player/{me}/Sessions", Page(file, "my-sessions").To);
        Assert.Equal("/TierLists/{type}/{level}/Breakdown", Page(file, "tier-lists-personalized-breakdown").To);
        Assert.Equal("/Player/{me}/Recap/2026", Page(file, "my-2026-recap").To);
    }

    [Fact]
    public void TheFoldersAreTheOnesTheMixHasChartsIn()
    {
        var folders = Build("ko-KR", MixEnum.Phoenix2, true, Chart(MixEnum.Phoenix2, ChartType.Double, 22),
            Chart(MixEnum.Phoenix2, ChartType.CoOp, 3), Chart(MixEnum.Phoenix2, ChartType.Double, 4),
            Chart(MixEnum.Phoenix2, ChartType.Double, 22), Chart(MixEnum.Phoenix2, ChartType.Single, 1)).Folders;

        Assert.Equal(new[] { "s 1 /TierLists/Single/{0}", "d 4 22 /TierLists/Double/{0}", "c 3 /TierLists/CoOp/{0}" },
            folders.Select(f => $"{f.Side} {string.Join(' ', f.Levels)} {f.To}"));
        Assert.Equal(("더블 {0}", "Doubles {0}"), (folders[1].Name, folders[1].English.Name));
        Assert.Contains("더블", folders[1].Words);
        Assert.Equal(new[] { "double" }, folders[1].English.Words);
    }

    [Fact]
    public void AMixWithItsOwnNameForASideUsesItAndIsStillFoundByTheUsualOne()
    {
        var doubles = Assert.Single(Build("es-MX", MixEnum.Rise, true, Chart(MixEnum.Rise, ChartType.HalfDouble, 22))
            .Folders);

        Assert.Equal(("d", "H. DOUBLE {0}", "/TierLists/Double/{0}"), (doubles.Side, doubles.Name, doubles.To));
        Assert.Contains("Dobles", doubles.Words);
        Assert.Equal("Doubles {0}", doubles.English.Name);
    }

    [Fact]
    public void AMixWhoseTierListsHaveNoAddressHasNoFolders()
    {
        Assert.Empty(Build("en-US", MixEnum.XX, true, Chart(MixEnum.XX, ChartType.Double, 22)).Folders);
    }

    [Fact]
    public void TheOtherMixesAreTheOnesTheMixPillLeadsWithAndNeverTheOneInView()
    {
        var mixes = Build("ko-KR").Mixes;

        Assert.Equal(new[] { "Rise", "RiseArcade", "Phoenix", "XX" }, mixes.Select(m => m.Id));
        Assert.Equal(("Rise Arcade", "arcade 라이즈 아케이드"),
            (mixes[1].Name, string.Join(' ', mixes[1].Words)));
        Assert.Equal(5, Build("en-US", MixEnum.Fiesta).Mixes.Count);
    }

    [Theory]
    [InlineData("en-US")]
    [InlineData("en-ZW")]
    [InlineData("ja-JP")]
    public void TheWordsForATierListAreEnglishAndTheLanguagesOwn(string language)
    {
        var words = Build(language).TierListWords;

        Assert.Equal(new[] { "tier", "tiers", "tier list" }, words.Take(3));
        Assert.Equal(language == "ja-JP", words.Contains("難易度表"));
    }

    [Fact]
    public void TheSameListAlwaysMakesTheSameFile()
    {
        var file = Build("fr-FR");

        Assert.Equal(new[] { "Brazil", "Example Crew", "World" }, file.Communities);
        Assert.Equal("fr-FR", file.Language);
        Assert.Equal(SearchFile.Holding(file).Hash, SearchFile.Holding(Build("fr-FR")).Hash);
        Assert.NotEqual(SearchFile.Holding(file).Hash,
            SearchFile.Holding(file with { Communities = new[] { "Brazil" } }).Hash);
    }
}
