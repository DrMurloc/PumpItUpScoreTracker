using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Web;
using ScoreTracker.Web.Services.Navigation;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class DestinationsTests
{
    private const string Me = "11111111-1111-1111-1111-111111111111";

    private static readonly string[] IdsPeoplesDevicesKeep =
    {
        "tier-lists", "tier-lists-pass-difficulty", "tier-lists-score-difficulty", "tier-lists-pumbility-tier-list",
        "tier-lists-pg", "tier-lists-chabala", "tier-lists-personalized", "tier-lists-speed",
        "tier-lists-personalized-breakdown", "tier-lists-folder-stats", "songs", "song-artists", "step-artists", "mixes", "charts", "charts-to-do", "charts-favorites",
        "charts-export-csv", "official-leaderboards-popularity", "chart-randomizer",
        "chart-randomizer-saved-settings", "chart-randomizer-run-as-tournament", "chart-randomizer-presets",
        "chart-randomizer-tournaments", "mix-changes", "pumbility",
        "pumbility-pumbility-breakdown", "pumbility-hardmode", "hardmode-which-charts-qualify", "pumbility-phoenix-1",
        "import-scores", "upload-xx-scores", "import-scores-score-check", "import-scores-recent-imports",
        "import-scores-manual-import-console-script-csv", "import-scores-piu-scores-watcher", "my-sessions", "titles",
        "my-recap", "my-2026-recap", "your-page", "your-page-folder-completion", "your-page-in-numbers", "home",
        "home-suggested-charts", "home-quick-record", "weekly-charts", "weekly-charts-daily-step",
        "weekly-charts-monthly-leaderboard", "weekly-charts-your-daily-step-history",
        "weekly-charts-charts-not-yet-featured", "communities", "communities-create-community",
        "communities-the-piu-scores-bot", "rivals", "march-of-murlocs", "march-of-murlocs-planner",
        "march-of-murlocs-how-it-works", "march-of-murlocs-past-seasons", "march-of-murlocs-record-a-session",
        "piu-scores-leaderboards-overview", "piu-scores-leaderboards-rankings", "rankings-completion",
        "rankings-co-op", "rankings-hardmode", "rankings-chart-1s", "piu-scores-leaderboards-weekly-daily",
        "piu-scores-leaderboards-by-the-numbers", "by-the-numbers-arrows-pressed", "by-the-numbers-time-played",
        "by-the-numbers-plays", "by-the-numbers-days-played", "by-the-numbers-perfects",
        "by-the-numbers-longest-sss-streak", "by-the-numbers-perfect-games", "by-the-numbers-charts-passed",
        "by-the-numbers-full-combos", "by-the-numbers-bads", "by-the-numbers-misses", "by-the-numbers-rough-games",
        "by-the-numbers-stage-breaks", "by-the-numbers-most-tries", "piu-scores-leaderboards-how-it-s-counted",
        "official-leaderboards-this-week", "official-leaderboards-rankings", "official-leaderboards-players",
        "official-leaderboards-what-it-takes", "communities-world", "phoenix-score-calculator",
        "pumbility-calculator", "lifebar-calculator", "community-tools", "community-tools-who-can-read-your-scores",
        "community-tools-developers", "developers-api-docs", "discord", "about", "about-privacy-policy", "account",
        "account-language", "account-site-theme", "account-public-profile", "account-choose-an-avatar",
        "account-download-scores", "account-rise-linked", "account-sign-in-methods", "account-api",
        "account-peers-score-colors", "account-score-colors", "account-community-tools", "account-hardmode", "account-merge-accounts", "your-data-undo", "your-data-delete", "logout",
        "login"
    };

    private static readonly DestinationViewer Player = new(true, false, _ => true);
    private static readonly DestinationViewer Visitor = new(false, false, _ => true);

    private static readonly Dictionary<MixEnum, string> MenuOfASignedInPlayer = new()
    {
        [MixEnum.Phoenix2] =
            "tier-lists charts songs song-artists step-artists mixes official-leaderboards-popularity chart-randomizer phoenix-score-calculator " +
            "pumbility-calculator lifebar-calculator pumbility pumbility-pumbility-breakdown import-scores my-sessions " +
            "titles my-2026-recap weekly-charts communities march-of-murlocs rivals piu-scores-leaderboards-overview " +
            "piu-scores-leaderboards-rankings piu-scores-leaderboards-weekly-daily " +
            "piu-scores-leaderboards-by-the-numbers official-leaderboards-this-week official-leaderboards-rankings " +
            "official-leaderboards-players official-leaderboards-what-it-takes community-tools discord about",
        [MixEnum.Rise] =
            "tier-lists charts songs song-artists step-artists mixes chart-randomizer lifebar-calculator pumbility pumbility-pumbility-breakdown " +
            "import-scores my-sessions titles my-2026-recap weekly-charts communities rivals piu-scores-leaderboards-overview " +
            "piu-scores-leaderboards-rankings piu-scores-leaderboards-weekly-daily " +
            "piu-scores-leaderboards-by-the-numbers community-tools discord about",
        [MixEnum.XX] =
            "tier-lists charts songs song-artists step-artists mixes chart-randomizer lifebar-calculator upload-xx-scores my-sessions titles my-2026-recap " +
            "communities rivals piu-scores-leaderboards-rankings community-tools discord about",
        [MixEnum.Prime2] =
            "tier-lists charts songs song-artists step-artists mixes chart-randomizer lifebar-calculator upload-xx-scores my-sessions my-2026-recap " +
            "communities rivals piu-scores-leaderboards-rankings community-tools discord about"
    };

    public static TheoryData<MixEnum> MenuMixes()
    {
        return new TheoryData<MixEnum>(MenuOfASignedInPlayer.Keys);
    }

    [Fact]
    public void EveryIdIsOnceInTheListAndStaysWhatItIs()
    {
        Assert.Equal(IdsPeoplesDevicesKeep.Order(), Destinations.All.Select(d => d.Id).Order());
    }

    [Fact]
    public void WhatADestinationBelongsToIsADestinationToo()
    {
        Assert.All(Destinations.All.Where(d => d.Under != null),
            d => Assert.Contains(Destinations.All, parent => parent.Id == d.Under));
    }

    [Theory]
    [MemberData(nameof(MenuMixes))]
    public void TheMenuHoldsWhatTheMixHasInItsOrder(MixEnum mix)
    {
        Assert.Equal(MenuOfASignedInPlayer[mix].Split(' '), Destinations.Menu(mix, Player).Select(d => d.Id));
    }

    [Fact]
    public void AVisitorsMenuKeepsRivalsAndCommunityToolsOfWhatNeedsAnAccount()
    {
        var menu = Destinations.Menu(MixEnum.Phoenix2, Visitor).ToArray();

        Assert.Equal(new[] { "rivals", "community-tools" }, menu.Where(d => d.NeedsAccount).Select(d => d.Id));
        Assert.Equal("titles", Assert.Single(menu, d => d.Group == DestinationGroup.MyProgress).Id);
    }

    [Theory]
    [Trait("Verifies", "NAV-023")]
    [Trait("Verifies", "TOGGLE-003")]
    [MemberData(nameof(MenuMixes))]
    public void WhoDoesntSeeTheNewListsHasTheMenuAsItWasWithMixChangesInItsPlace(MixEnum mix)
    {
        var menu = Destinations.Menu(mix, Player with { Sees = toggle => toggle != FeatureToggle.EveryMix }).Select(d => d.Id);

        Assert.Equal(MenuOfASignedInPlayer[mix].Replace("songs song-artists step-artists mixes ", "").Replace("chart-randomizer ", "chart-randomizer mix-changes ").Split(' '), menu);
    }

    [Theory]
    [InlineData("tier-lists-chabala", MixEnum.Phoenix)]
    [InlineData("tier-lists-speed", MixEnum.Phoenix, MixEnum.Phoenix2)]
    [InlineData("tier-lists-personalized", MixEnum.Phoenix, MixEnum.Phoenix2, MixEnum.Rise, MixEnum.RiseArcade)]
    [InlineData("pumbility-hardmode", MixEnum.Phoenix2)]
    [InlineData("pumbility-phoenix-1", MixEnum.Phoenix2)]
    [InlineData("account-rise-linked", MixEnum.Phoenix2)]
    [InlineData("import-scores-score-check", MixEnum.Phoenix, MixEnum.Phoenix2)]
    [InlineData("import-scores-piu-scores-watcher", MixEnum.Rise, MixEnum.RiseArcade)]
    [InlineData("rankings-co-op", MixEnum.Phoenix, MixEnum.Phoenix2)]
    [InlineData("rankings-chart-1s", MixEnum.Rise, MixEnum.RiseArcade)]
    [InlineData("by-the-numbers-charts-passed", MixEnum.Phoenix, MixEnum.Phoenix2, MixEnum.RiseArcade)]
    [InlineData("by-the-numbers-full-combos", MixEnum.Rise)]
    [InlineData("by-the-numbers-misses", MixEnum.Rise, MixEnum.RiseArcade)]
    [InlineData("by-the-numbers-stage-breaks", MixEnum.Phoenix, MixEnum.Phoenix2)]
    public void APartOfAPageIsOfferedOnTheMixesThatHaveIt(string id, params MixEnum[] mixes)
    {
        Assert.Equal(mixes, Enum.GetValues<MixEnum>().Where(mix => Offers(mix, Player, id)));
    }

    [Fact]
    public void AMixWithoutPumbilityOffersNoPumbility()
    {
        foreach (var mix in Enum.GetValues<MixEnum>().Where(m => !m.HasPumbility()))
            Assert.DoesNotContain(Destinations.Offered(mix, Player), d => d.Id.Contains("pumbility"));
    }

    [Fact]
    public void ASectionBehindItsToggleIsOnlyThereForWhoSeesItAndWorldForWhoDoesNot()
    {
        var outsider = Player with { Sees = _ => false };

        Assert.DoesNotContain(Destinations.Offered(MixEnum.Phoenix2, outsider),
            d => d.Section == DestinationSection.PiuScoresLeaderboards || d.Address.StartsWith("/Leaderboards"));
        Assert.False(Offers(MixEnum.Phoenix2, outsider, "your-page-in-numbers"));
        Assert.Contains("communities-world", Destinations.Menu(MixEnum.Phoenix2, outsider).Select(d => d.Id));
        Assert.True(Offers(MixEnum.Phoenix2, Player, "your-page-in-numbers"));
        Assert.False(Offers(MixEnum.Phoenix2, Player, "communities-world"));
    }

    [Fact]
    public void WhereTheNewRecapIsOffTheOldOneIsOnlyThereForSomebodyWhoHasOne()
    {
        var before = Player with { Sees = toggle => toggle != FeatureToggle.Recap2026 };

        Assert.True(Offers(MixEnum.Phoenix, before with { HasRecap = true }, "my-recap"));
        Assert.False(Offers(MixEnum.Phoenix2, before with { HasRecap = true }, "my-recap"));
        Assert.False(Offers(MixEnum.Phoenix, before, "my-recap"));
        Assert.False(Offers(MixEnum.Phoenix, before with { IsSignedIn = false }, "my-recap"));
        Assert.All(Enum.GetValues<MixEnum>(), mix => Assert.False(Offers(mix, before with { HasRecap = true }, "my-2026-recap")));
    }

    [Theory]
    [InlineData(true, "chart-randomizer-presets", "chart-randomizer-tournaments")]
    [InlineData(false, "chart-randomizer-saved-settings", "chart-randomizer-run-as-tournament")]
    [Trait("Verifies", "SEARCH-017")]
    public void TheRandomizersPresetsAndTournamentsTakeThePlaceOfItsTwoOldNames(bool isOn, params string[] found)
    {
        var viewer = Player with { Sees = toggle => toggle != FeatureToggle.Randomizer || isOn };

        Assert.Equal(found, Destinations.Offered(MixEnum.Phoenix2, viewer).Where(d => d.Under == "chart-randomizer").Select(d => d.Id));
    }

    [Fact]
    [Trait("Verifies", "NAV-022")]
    public void WhereItIsOnMyRecapIsTheNewOneOnEveryMixWithARecapOrWithout()
    {
        Assert.All(Enum.GetValues<MixEnum>(), mix =>
        {
            Assert.True(Offers(mix, Player, "my-2026-recap"));
            Assert.False(Offers(mix, Player with { HasRecap = true }, "my-recap"));
        });
    }

    [Fact]
    [Trait("Verifies", "ACCOUNT-020")]
    public void WhereTheNewAccountPageIsOnASettingIsFoundAtItsOwnAddress()
    {
        static string[] Addresses(DestinationViewer viewer) => Destinations.Offered(MixEnum.Phoenix2, viewer)
            .Where(d => d.Group == DestinationGroup.Account && d.Id is not ("login" or "logout")).Select(d => d.WhereItIsFor(viewer).Address).ToArray();

        Assert.Equal(new[]
        {
            "/Account", "/Account?open=language", "/Account?open=theme", "/Account?open=visibility", "/Account?open=name",
            "/Account?open=data", "/Account?open=rise", "/Account?open=signin", "/Account?open=api", "/Account?open=colors",
            "/Account?open=peers", "/Account?open=tools", "/Account?open=hardmode", "/Account?open=merge", "/Account?open=undo",
            "/Account?open=delete"
        }, Addresses(Player));
        Assert.Equal(new[]
        {
            "/Account", "/Account", "/Account", "/Account", "/Account", "/Account", "/Account", "/Account?tab=signin",
            "/Account?tab=api", "/Account?tab=peers", "/Account/Merge", "/Account/Data/Undo", "/Account/Data/Delete"
        }, Addresses(Player with { Sees = toggle => toggle != FeatureToggle.AccountPage }));
    }

    [Fact]
    public void WhatNeedsAnAccountIsMarkedAndStillOfferedToAVisitor()
    {
        Assert.True(Destinations.Offered(MixEnum.Phoenix2, Visitor).Single(d => d.Id == "import-scores").NeedsAccount);
        Assert.True(Offers(MixEnum.Phoenix2, Visitor, "login"));
        Assert.False(Offers(MixEnum.Phoenix2, Player, "login"));
    }

    [Theory]
    [InlineData("/", "home")]
    [InlineData("/Home", "home")]
    [InlineData("/weeklycharts/", "weekly-charts")]
    [InlineData("/Charts", "charts")]
    [InlineData("/Charts?LevelMin=20", "charts")]
    [InlineData("/Charts?LevelMin=20&saved=todo", "charts-to-do")]
    [InlineData("/Account", "account")]
    [InlineData("/Account?tab=api", "account-api")]
    [InlineData("/Leaderboards/Rankings?who=rivals", "piu-scores-leaderboards-rankings")]
    [InlineData("/Leaderboards/Rankings?b=comp&page=2", "rankings-completion")]
    [InlineData("/Leaderboards/Numbers/arrows", "by-the-numbers-arrows-pressed")]
    [InlineData("/PlayerRankings", "official-leaderboards-rankings")]
    [InlineData("/MixChanges/phoenix/phoenix-2", "mix-changes")]
    [InlineData("/TierLists/Double/22/Breakdown", "tier-lists-personalized-breakdown")]
    [InlineData("/Community/Leaderboard?CommunityName=World", "communities-world")]
    [InlineData($"/Player/{Me}", "your-page")]
    [InlineData($"/Player/{Me}/Sessions", "my-sessions")]
    [InlineData("/Player/22222222-2222-2222-2222-222222222222", null)]
    [InlineData("/Player/22222222-2222-2222-2222-222222222222/Sessions", null)]
    [InlineData("/Community/Leaderboard?CommunityName=Example%20Crew", null)]
    [InlineData("/Communities/Invite/22222222-2222-2222-2222-222222222222", null)]
    [InlineData("/Tournament/Join/22222222-2222-2222-2222-222222222222", null)]
    [InlineData("/Charts/phoenix-2/gargoyle/d23", null)]
    [InlineData("/TierLists/Double/22", null)]
    [InlineData("/Admin", null)]
    [InlineData("/no-such-page", null)]
    public void AnAddressIsTheDestinationItOpens(string address, string? id)
    {
        Assert.Equal(id, Destinations.At(address, Guid.Parse(Me))?.Id);
    }

    [Fact]
    public void APlayersOwnPagesAreNobodysForAVisitor()
    {
        Assert.Null(Destinations.At($"/Player/{Me}/Sessions", null));
        Assert.Equal($"/Player/{Me}/Sessions",
            Destinations.All.Single(d => d.Id == "my-sessions").AddressFor(Guid.Parse(Me)));
    }

    [Fact]
    public void EveryTextIsInEveryLanguageAndSearchWordsAreFiledUnderTheirId()
    {
        var before = CultureInfo.CurrentUICulture;
        var asked = new AskedTexts(new StringLocalizer<App>(new ResourceManagerStringLocalizerFactory(
            Options.Create(new LocalizationOptions { ResourcesPath = "Resources" }), NullLoggerFactory.Instance)));
        try
        {
            foreach (var language in SupportedCultures.Codes())
            {
                CultureInfo.CurrentUICulture = new CultureInfo(language);
                foreach (var destination in Destinations.All.Concat(Destinations.All.Where(d => d.MovesTo != null).Select(d => d.WhereItIsFor(Player))))
                {
                    asked.Texts.Clear();
                    var texts = destination.Texts(asked, MixEnum.Phoenix2);

                    Assert.All(asked.Texts, text => Assert.False(text.ResourceNotFound, $"{language}: {text.Name}"));
                    Assert.Contains(asked.Texts, text => text.Name == $"Search words: {destination.Id}");
                    Assert.NotEmpty(texts.Label);
                    Assert.NotEmpty(texts.Line);
                }
            }
        }
        finally
        {
            CultureInfo.CurrentUICulture = before;
        }
    }

    private static bool Offers(MixEnum mix, DestinationViewer viewer, string id)
    {
        return Destinations.Offered(mix, viewer).Any(d => d.Id == id);
    }

    private sealed class AskedTexts(IStringLocalizer<App> texts) : IStringLocalizer<App>
    {
        public List<LocalizedString> Texts { get; } = new();

        public LocalizedString this[string name] => Kept(texts[name]);

        public LocalizedString this[string name, params object[] arguments] => Kept(texts[name, arguments]);

        public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures)
        {
            return texts.GetAllStrings(includeParentCultures);
        }

        private LocalizedString Kept(LocalizedString text)
        {
            Texts.Add(text);
            return text;
        }
    }
}
