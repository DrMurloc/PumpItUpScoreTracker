using System;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Moq;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Communities.Contracts.Queries;
using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Web.Services.Navigation;
using Xunit;

namespace ScoreTracker.Tests.Components.Shell;

public sealed class PanelModelFactoryTests : PanelTestBase
{
    private static readonly (string, int)[] FourAndWorld =
        { ("Example Crew", 12), ("World", 9000), ("Sample Club", 3), ("Chile", 140), ("Another Crew", 7) };

    [Fact]
    [Trait("Verifies", "NAV-023")]
    public async Task ASignedInPlayersMenuHasTheirThreeLargestCommunitiesAndWorldIsNotOne()
    {
        GivenCommunities(FourAndWorld);

        var model = await BuildAsync();

        Assert.Equal(new[] { "PUMBILITY", "PUMBILITY Breakdown", "Import Scores", "My Sessions", "Titles", "My Recap" },
            Names(model, DestinationGroup.MyProgress));
        Assert.Equal(new[] { "Weekly Charts", "Communities", "Chile", "Example Crew", "Another Crew", "March of Murlocs", "Rivals" },
            Names(model, DestinationGroup.Compete));
        Assert.Equal(new[] { "Chile", "Example Crew", "Another Crew" },
            model.Menu[DestinationGroup.Compete].Where(entry => entry.IsSetIn).Select(entry => entry.Name));
        Assert.Equal("/Community/Leaderboard?CommunityName=Example%20Crew",
            model.Menu[DestinationGroup.Compete].Single(entry => entry.Name == "Example Crew").To);
        Assert.Equal($"/Player/{PlayerSix.Id}/Sessions",
            model.Menu[DestinationGroup.MyProgress].Single(entry => entry.Name == "My Sessions").To);
    }

    [Fact]
    [Trait("Verifies", "NAV-023")]
    public async Task AVisitorsProgressIsTitlesThenSignIn()
    {
        GivenCommunities(FourAndWorld);

        var model = await BuildAsync(isSignedIn: false);

        Assert.Equal(new[] { ("Titles", "/Titles", null), ("Sign in", "/Login", "For PUMBILITY, sessions and imports") },
            model.Menu[DestinationGroup.MyProgress].Select(entry => (entry.Name, entry.To, entry.Note)));
        Assert.Equal(new[] { "Weekly Charts", "Communities", "March of Murlocs", "Rivals" }, Names(model, DestinationGroup.Compete));
        Assert.Equal(new[] { "Community Tools", "Discord" }, Names(model, DestinationGroup.Community));
    }

    [Fact]
    [Trait("Verifies", "NAV-004")]
    public async Task AnOlderMixKeepsWhatItHas()
    {
        var model = await BuildAsync(MixEnum.Prime2);

        Assert.Equal(new[] { "Upload XX Scores", "My Sessions", "My Recap" }, Names(model, DestinationGroup.MyProgress));
        Assert.Equal(new[] { "Rankings" }, Names(model, DestinationGroup.Leaderboards));
        Assert.Equal(new[] { "Lifebar Calculator" }, Names(model, DestinationGroup.Calculators));
    }

    [Fact]
    [Trait("Verifies", "NAV-004")]
    public async Task RiseHasNoOfficialBoardsNoPhoenixCalculatorsAndNoMarchOfMurlocs()
    {
        var model = await BuildAsync(MixEnum.Rise);
        var all = model.Menu.SelectMany(group => group).Select(entry => entry.Id).ToArray();

        Assert.All(new[] { "pumbility", "my-sessions", "titles", "weekly-charts", "piu-scores-leaderboards-overview" },
            id => Assert.Contains(id, all));
        Assert.All(new[] { "official-leaderboards-popularity", "march-of-murlocs", "official-leaderboards-this-week", "phoenix-score-calculator", "pumbility-calculator" },
            id => Assert.DoesNotContain(id, all));
    }

    [Fact]
    [Trait("Verifies", "NAV-006")]
    public async Task AHighlightedTournamentStandsLastUnderCompeteAndTheSearchGetsItToo()
    {
        var id = Guid.NewGuid();

        var model = await BuildAsync(tournaments: new[]
        {
            Tournament("Example Stamina Cup", TournamentType.Stamina, id: id), Tournament("Friday Bracket", id: id),
            Tournament("Elsewhere Open", link: "https://example.test/open"), Tournament("March of Murlocs Summer", isMoM: true)
        });

        var expected = new[]
        {
            ("Example Stamina Cup", $"/Tournament/Stamina/{id}"), ("Friday Bracket", $"/Tournament/{id}/Qualifiers"),
            ("Elsewhere Open", "https://example.test/open")
        };
        Assert.Equal(expected, model.Menu[DestinationGroup.Compete].TakeLast(3).Select(entry => (entry.Name, entry.To)));
        Assert.Equal(expected, model.Facts.Tournaments.Select(page => (page.Name, page.To)));
        Assert.Equal(model.Facts.Tournaments.Select(page => page.Id), model.Menu[DestinationGroup.Compete].TakeLast(3).Select(entry => entry.Id));
    }

    [Theory]
    [InlineData(true, MixEnum.Phoenix, true)]
    [InlineData(false, MixEnum.Phoenix, false)]
    [InlineData(true, MixEnum.Phoenix2, false)]
    public async Task UntilTheNewRecapIsOnMyRecapIsThereForWhoeverHasOneOnPhoenix(bool hasRecap, MixEnum mix, bool isThere)
    {
        Toggles.Set(FeatureToggle.Recap2026, FeatureState.Dark);

        var model = await BuildAsync(mix, hasRecap: hasRecap);

        Assert.Equal(isThere ? $"/Player/{PlayerSix.Id}/PhoenixRecap" : null, MyRecap(model)?.To);
        Assert.Equal(!hasRecap, model.Facts.LeftOut.Contains("my-recap"));
    }

    [Theory]
    [InlineData(true, MixEnum.Phoenix)]
    [InlineData(false, MixEnum.Phoenix2)]
    [InlineData(false, MixEnum.XX)]
    [Trait("Verifies", "DECK-023")]
    [Trait("Verifies", "NAV-022")]
    public async Task OnceItIsOnMyRecapLeadsEverybodyToTheirOwnNewestOneOnEveryMix(bool hasOldRecap, MixEnum mix)
    {
        var recap = MyRecap(await BuildAsync(mix, hasRecap: hasOldRecap));

        Assert.Equal(($"/Player/{PlayerSix.Id}/Recap/2026", MudBlazor.Icons.Material.Filled.Celebration), (recap?.To, recap?.Icon));
        Assert.Null(MyRecap(await BuildAsync(mix, false)));
    }

    private static PanelEntry? MyRecap(PanelModel model)
    {
        return model.Menu[DestinationGroup.MyProgress].SingleOrDefault(entry => entry.Name == "My Recap");
    }

    [Theory]
    [InlineData(MixEnum.XX, "/UploadXXScores")]
    [InlineData(MixEnum.Prime2, "/UploadXXScores")]
    [InlineData(MixEnum.Phoenix2, "/UploadPhoenixScores")]
    [InlineData(MixEnum.Rise, "/UploadPhoenixScores")]
    [Trait("Verifies", "NAV-024")]
    public async Task ImportGoesToTheMixesImporter(MixEnum mix, string address)
    {
        var model = await BuildAsync(mix);

        Assert.Equal(address, model.ImportAddress);
        Assert.Single(model.Menu[DestinationGroup.MyProgress], entry => entry.To == address);
    }

    [Theory]
    [InlineData(MixEnum.Phoenix2, true, "Import Scores, PUMBILITY, Tier Lists, Weekly Charts, Titles, Communities")]
    [InlineData(MixEnum.XX, true, "Upload XX Scores, Tier Lists, Titles, Communities, Charts")]
    [InlineData(MixEnum.Phoenix2, false, "Tier Lists, Weekly Charts, Charts, Rankings, PUMBILITY Calculator, Import Scores")]
    [InlineData(MixEnum.XX, false, "Tier Lists, Charts, Upload XX Scores")]
    [Trait("Verifies", "SEARCH-014")]
    public async Task AnEmptyBoxStartsWithPagesTheMixHas(MixEnum mix, bool isSignedIn, string pages)
    {
        var model = await BuildAsync(mix, isSignedIn);

        Assert.Equal(pages, string.Join(", ", model.Start.Select(page => page.Name)));
        Assert.Equal(!isSignedIn, model.Start.Single(page => page.Name is "Import Scores" or "Upload XX Scores").SignIn);
    }

    [Theory]
    [InlineData("/TierLists/Double/22", "tier-lists")]
    [InlineData("/tierlists?TierListType=Pass", "tier-lists")]
    [InlineData("/TierLists/Single/21/Breakdown", "tier-lists")]
    [InlineData("/Pumbility/Breakdown", "pumbility-pumbility-breakdown")]
    [InlineData("/OfficialLeaderboards/Players?player=ROXY%234471", "official-leaderboards-players")]
    [InlineData("/Player/66666666-6666-6666-6666-666666666666/Sessions", "my-sessions")]
    [InlineData("/Community/Leaderboard?CommunityName=Example%20Crew", "community:Example Crew")]
    [InlineData("/Player/11111111-1111-1111-1111-111111111111/Sessions", null)]
    [InlineData("/Charts/phoenix-2/gargoyle/d22", null)]
    [Trait("Verifies", "NAV-026")]
    public async Task TheEntryOfThePageYouAreOnIsMarkedAndNoOther(string address, string? entry)
    {
        GivenCommunities(FourAndWorld);

        var model = await BuildAsync(address: address);

        Assert.Equal(entry == null ? Array.Empty<string>() : new[] { entry },
            model.Menu.SelectMany(group => group).Where(e => e.IsHere).Select(e => e.Id));
    }

    [Theory]
    [InlineData("/Charts/phoenix-2/gargoyle/d22", true)]
    [InlineData("/songs", true)]
    [InlineData("/Songs/slam", true)]
    [InlineData("/Artists/banya", true)]
    [InlineData("/StepArtists", true)]
    [InlineData("/Mixes/phoenix-2/1.03.0", true)]
    [InlineData("/About", false)]
    [Trait("Verifies", "NAV-012")]
    public async Task ChartsInTheBottomNavIsMarkedOnEveryListBesideItAndOnTheirPages(string address, bool isMarked)
    {
        var charts = (await BuildAsync(isSignedIn: false, address: address)).Slots.Single(slot => slot.Id == "charts");

        Assert.Equal((isMarked, "/Songs /Artists /StepArtists /Mixes"), (charts.IsHere, charts.AlsoAt));
    }

    [Fact]
    [Trait("Verifies", "TOGGLE-003")]
    public async Task WhoDoesntSeeTheNewListsHasTheOldBottomNavAndNoThirdFileToAskFor()
    {
        Toggles.Set(FeatureToggle.EveryMix, FeatureState.SemiDark);

        var model = await BuildAsync(isSignedIn: false, address: "/Songs");

        Assert.Equal((false, null, null), (model.Slots.Single(slot => slot.Id == "charts").IsHere, model.Slots.Single(slot => slot.Id == "charts").AlsoAt, model.Facts.Elsewhere));
        Assert.DoesNotContain("elsewhere", JsonSerializer.Serialize(model.Facts, JsonSerializerOptions.Web), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    [Trait("Verifies", "SEARCH-029")]
    public async Task TheSearchIsToldWhereTheRestStandsAndNobodyMakesItBeforeSomebodyTypes()
    {
        Assert.Equal("/Search/Elsewhere/prime-2", (await BuildAsync(MixEnum.Prime2)).Facts.Elsewhere);
        Mediator.Verify(m => m.Send(It.IsAny<GetElsewhereQuery>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "SEARCH-019")]
    public async Task TheSearchIsToldThePlayersOwnWholeLevelsAndAVisitorHasNone()
    {
        Assert.Equal((22, 23), (await BuildAsync()).Facts.Levels is var levels ? (levels["s"], levels["d"]) : default);
        Assert.Empty((await BuildAsync(isSignedIn: false)).Facts.Levels);
    }

    [Fact]
    [Trait("Verifies", "SEARCH-021")]
    public async Task TheSearchIsToldThePlayersOwnCommunitiesAndNobodyElses()
    {
        GivenCommunities(FourAndWorld);

        Assert.Equal(new[] { "Chile", "Example Crew", "Another Crew", "Sample Club" }, (await BuildAsync()).Facts.OwnCommunities);
        Assert.Empty((await BuildAsync(isSignedIn: false)).Facts.OwnCommunities);
    }

    [Fact]
    public async Task YourCommunitiesAreReadOnceForManyPages()
    {
        for (var page = 0; page < 3; page++) await BuildAsync();

        Mediator.Verify(m => m.Send(It.IsAny<GetMyCommunitiesQuery>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory]
    [InlineData("Single/21", "Single", "21")]
    [InlineData(null, "Double", "18")]
    public async Task TheBreakdownOpensOnTheFolderLastLookedAt(string? lastFolder, string type, string level)
    {
        var holes = (await BuildAsync(lastFolder: lastFolder)).Facts.Holes;

        Assert.Equal((type, level, PlayerSix.Id.ToString()), (holes["{type}"], holes["{level}"], holes["{me}"]));
        Assert.All(Destinations.All.Where(d => d.MenuOrder == null || !d.NeedsAccount).Where(d => d.Address.Contains('{')),
            d => Assert.DoesNotContain("{", holes.Aggregate(d.Address, (address, hole) => address.Replace(hole.Key, hole.Value))));
    }

    [Fact]
    public async Task WorldIsInTheMenuWhileTheLeaderboardsAreHidden()
    {
        Toggles.Set(FeatureToggle.Leaderboards, FeatureState.Dark);

        var model = await BuildAsync(address: "/Community/Leaderboard?CommunityName=World");

        Assert.Equal("World", Assert.Single(model.Menu.SelectMany(group => group), entry => entry.IsHere).Name);
    }
}
