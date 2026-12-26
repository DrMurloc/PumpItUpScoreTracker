using System.Linq;
using AngleSharp.Dom;
using Bunit;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web.Components;
using ScoreTracker.Web.Services;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class ShellMoreSheetTests : ComponentTestBase
{
    private static readonly Guid UserId = Guid.Parse("11111111-1111-1111-1111-111111111111");

    [Theory]
    [InlineData(MixEnum.Rise)]
    [InlineData(MixEnum.RiseArcade)]
    [Trait("Verifies", "NAV-004")]
    public void ARiseMixOffersPumbilityTitlesAndWeeklyChartsAndNothingElseItCannotAnswerYet(MixEnum mix)
    {
        var sheet = Render(Model(mix: mix));
        var hrefs = sheet.FindAll("a").Select(a => a.GetAttribute("href") ?? string.Empty).ToArray();

        foreach (var gated in new[]
                 {
                     "/MarchOfMurlocs", "/OfficialLeaderboards", "/PhoenixCalculator",
                     "/PumbilityCalculator", "/Players", "/Popularity", "/WhatItTakes"
                 })
            Assert.DoesNotContain(hrefs, h => h.StartsWith(gated, StringComparison.Ordinal));
        Assert.Contains(hrefs, h => h.StartsWith("/WeeklyCharts", StringComparison.Ordinal));
        Assert.Contains(hrefs, h => h.StartsWith("/Pumbility", StringComparison.Ordinal)
                                    && !h.StartsWith("/PumbilityCalculator", StringComparison.Ordinal));
        Assert.Contains(hrefs, h => h.StartsWith("/Titles", StringComparison.Ordinal));
        Assert.Contains("/Charts", hrefs);
        Assert.Contains("/UploadPhoenixScores", hrefs);
        Assert.Contains(hrefs, h => h.StartsWith("/Player/", StringComparison.Ordinal) && h.EndsWith("/Sessions"));
    }

    private static ShellViewModel Model(bool loggedIn = true,
        MixEnum mix = MixEnum.Phoenix, bool hasRecap = false,
        IReadOnlyList<TournamentRecord>? events = null)
    {
        return new ShellViewModel(
            IsLoggedIn: loggedIn,
            UserId: loggedIn ? UserId : null,
            DisplayName: loggedIn ? "alice" : null,
            AvatarUrl: "https://piu.test/avatar.png",
            CurrentMix: mix,
            ThemeMix: mix,
            HasRecap: hasRecap,
            HighlightedEvents: events ?? Array.Empty<TournamentRecord>(),
            ActivePath: "/",
            ReturnUrl: "/");
    }

    private IRenderedComponent<ShellMoreSheet> Render(ShellViewModel model)
    {
        return RenderComponent<ShellMoreSheet>(p => p.Add(c => c.Model, model));
    }

    private static string[] GroupNames(IRenderedComponent<ShellMoreSheet> sheet)
    {
        return sheet.FindAll("[data-more-group-head] span")
            .Select(e => e.TextContent.Trim())
            .ToArray();
    }

    private static string[] HrefsUnder(IRenderedComponent<ShellMoreSheet> sheet, string groupName)
    {
        var head = sheet.FindAll("[data-more-group-head]")
            .First(h => h.QuerySelector("span")!.TextContent.Trim() == groupName);
        var group = head.ParentElement!;
        return group.QuerySelectorAll(".more-group-body a")
            .Select(a => a.GetAttribute("href") ?? string.Empty)
            .ToArray();
    }

    private static string[] AllHrefs(IRenderedComponent<ShellMoreSheet> sheet)
    {
        return sheet.FindAll("a").Select(a => a.GetAttribute("href") ?? string.Empty).ToArray();
    }

    [Fact]
    public void GroupsRenderInTheSameOrderAsTheDesktopMenus()
    {
        var sheet = Render(Model());

        Assert.Equal(
            new[] { "My Progress", "Compete", "Leaderboards", "Community", "Tools" },
            GroupNames(sheet));
    }

    [Fact]
    public void ChartsLivesUnderToolsOnThePhone()
    {
        var sheet = Render(Model());

        Assert.Contains("/Charts", HrefsUnder(sheet, "Tools"));
    }

    [Fact]
    public void LeaderboardsHoldsTheOfficialBoardsOnly()
    {
        var sheet = Render(Model());

        Assert.Equal(new[]
        {
            "/OfficialLeaderboards",
            "/OfficialLeaderboards/Rankings",
            "/OfficialLeaderboards/Players",
            "/OfficialLeaderboards/Popularity",
            "/OfficialLeaderboards/WhatItTakes"
        }, HrefsUnder(sheet, "Leaderboards"));
    }

    [Fact]
    public void RetiredDestinationsAreGone()
    {
        var sheet = Render(Model());

        var hrefs = AllHrefs(sheet);
        Assert.DoesNotContain("/ScoreRankings", hrefs);
        Assert.DoesNotContain("/Completion", hrefs);
        Assert.DoesNotContain("/UcsLeaderboards", hrefs);
    }

    [Fact]
    public void EveryDestinationIsEmittedExactlyOnce()
    {
        var sheet = Render(Model(hasRecap: true));

        var duplicated = AllHrefs(sheet).GroupBy(h => h)
            .Where(g => g.Count() > 1)
            .Select(g => g.Key)
            .ToArray();

        Assert.Empty(duplicated);
    }

    [Fact]
    public void TheDrillAffordancesShipInertForNavJsToPromote()
    {
        var sheet = Render(Model());

        Assert.All(sheet.FindAll("[data-more-group-head]"), head =>
        {
            Assert.False(head.HasAttribute("role"));
            Assert.False(head.HasAttribute("tabindex"));
        });
        Assert.True(sheet.Find("[data-more-back]").HasAttribute("hidden"));
    }

    [Fact]
    public void LoggedOutSheetDropsThePersonalRowsButKeepsTheRest()
    {
        var sheet = Render(Model(loggedIn: false));

        var hrefs = AllHrefs(sheet);
        Assert.DoesNotContain(hrefs, h => h.StartsWith("/Player/"));
        Assert.Contains("/Titles", hrefs);
        Assert.Contains("/WeeklyCharts", hrefs);
        Assert.Contains("/Charts", hrefs);
    }

    [Fact]
    public void UntilTheNewRecapIsOnItsRowAppearsOnlyWhenThereIsAnOldOne()
    {
        Assert.DoesNotContain(AllHrefs(Render(Model())), h => h.EndsWith("/PhoenixRecap"));
        Assert.Contains(AllHrefs(Render(Model(hasRecap: true))), h => h.EndsWith("/PhoenixRecap"));
        Assert.DoesNotContain(AllHrefs(Render(Model(hasRecap: true))), h => h.EndsWith("/Recap/2026"));
    }

    [Theory]
    [InlineData(MixEnum.Phoenix, true)]
    [InlineData(MixEnum.Phoenix2, false)]
    [InlineData(MixEnum.XX, false)]
    [Trait("Verifies", "DECK-023")]
    [Trait("Verifies", "NAV-022")]
    public void OnceItIsOnEverySignedInPlayerFindsItOnEveryMix(MixEnum mix, bool hasOldRecap)
    {
        Toggles.Set(FeatureToggle.Recap2026, FeatureState.Live);

        var hrefs = AllHrefs(Render(Model(mix: mix, hasRecap: hasOldRecap)));

        Assert.Contains($"/Player/{UserId}/Recap/2026", hrefs);
        Assert.DoesNotContain(hrefs, h => h.Contains("PhoenixRecap"));
        Assert.DoesNotContain(AllHrefs(Render(Model(false, mix))), h => h.StartsWith("/Player/"));
    }

    [Fact]
    public void PumbilityHidesOnXxWhichHasNoSuchRating()
    {
        Assert.Contains("/Pumbility", AllHrefs(Render(Model(mix: MixEnum.Phoenix))));
        Assert.DoesNotContain("/Pumbility", AllHrefs(Render(Model(mix: MixEnum.XX))));
    }

    [Fact]
    [Trait("Verifies", "NAV-006")]
    public void HighlightedTournamentsJoinCompete()
    {
        var stamina = new TournamentRecord(Guid.NewGuid(), Name.From("Storm 2026"), 12,
            TournamentType.Stamina, "Online", IsHighlighted: true, LinkOverride: null,
            StartDate: null, EndDate: null, IsMoM: false);

        var sheet = Render(Model(events: new[] { stamina }));

        Assert.Contains($"/Tournament/Stamina/{stamina.Id}", HrefsUnder(sheet, "Compete"));
    }

    [Fact]
    public void MarchOfMurlocsIsOneLinkToTheSeasonPageOnPhoenixLineageMixes()
    {
        Assert.Contains("/MarchOfMurlocs", HrefsUnder(Render(Model(mix: MixEnum.Phoenix)), "Compete"));
        Assert.Contains("/MarchOfMurlocs", HrefsUnder(Render(Model(mix: MixEnum.Phoenix2)), "Compete"));
        Assert.DoesNotContain("/MarchOfMurlocs", AllHrefs(Render(Model(mix: MixEnum.XX))));
        Assert.DoesNotContain("/Tournaments/MarchOfMurlocs", AllHrefs(Render(Model(mix: MixEnum.Phoenix))));
    }

    [Fact]
    public void TheLiveSeasonsBoardsDoNotDoubleAsStaminaLinks()
    {
        var board = new TournamentRecord(Guid.NewGuid(), Name.From("March of Murlocs Summer 2026 - Doubles"), 3,
            TournamentType.Stamina, "Remote", IsHighlighted: true, LinkOverride: null,
            StartDate: null, EndDate: null, IsMoM: true);

        var sheet = Render(Model(events: new[] { board }));

        Assert.DoesNotContain($"/Tournament/Stamina/{board.Id}", AllHrefs(sheet));
        Assert.Contains("/MarchOfMurlocs", HrefsUnder(sheet, "Compete"));
    }

    [Theory]
    [InlineData(MixEnum.XX)]
    [InlineData(MixEnum.Prime2)]
    [InlineData(MixEnum.FirstDanceFloor)]
    public void ALegacyMixKeepsEverythingThatIsNotPhoenixOnly(MixEnum mix)
    {
        var sheet = Render(Model(mix: mix));

        var hrefs = AllHrefs(sheet);
        Assert.Contains("/Charts", hrefs);
        Assert.Contains("/Communities", hrefs);
        Assert.Contains("/ChartRandomizer", hrefs);
        Assert.Contains("/Rivals", hrefs);
        Assert.Contains("/LifeCalculator", hrefs);
        Assert.Contains("/MixChanges", hrefs);
        Assert.Contains("/About", hrefs);
    }

    [Theory]
    [InlineData(MixEnum.XX)]
    [InlineData(MixEnum.Prime2)]
    [InlineData(MixEnum.FirstDanceFloor)]
    public void ALegacyMixIsOfferedNoPhoenixOnlyDestination(MixEnum mix)
    {
        var sheet = Render(Model(mix: mix, hasRecap: true));

        var hrefs = AllHrefs(sheet);
        Assert.DoesNotContain("/Pumbility", hrefs);
        Assert.DoesNotContain(hrefs, h => h.Contains("PhoenixRecap"));
        Assert.DoesNotContain(hrefs, h => h.StartsWith("/OfficialLeaderboards"));
        Assert.DoesNotContain("/PhoenixCalculator", hrefs);
        Assert.DoesNotContain("/PumbilityCalculator", hrefs);
        Assert.DoesNotContain("Leaderboards", GroupNames(sheet));
        Assert.DoesNotContain("/WeeklyCharts", hrefs);
    }

    [Theory]
    [InlineData(MixEnum.XX, true)]
    [InlineData(MixEnum.Phoenix2, true)]
    [InlineData(MixEnum.Prime2, false)]
    [InlineData(MixEnum.Prex3, false)]
    public void TitlesAreOfferedOnlyWhereALadderExists(MixEnum mix, bool expected)
    {
        var hrefs = AllHrefs(Render(Model(mix: mix)));

        Assert.Equal(expected, hrefs.Contains("/Titles"));
    }

    [Fact]
    public void PhoenixKeepsEveryGroupAndDestination()
    {
        var sheet = Render(Model(mix: MixEnum.Phoenix, hasRecap: true));

        Assert.Equal(new[] { "My Progress", "Compete", "Leaderboards", "Community", "Tools" },
            GroupNames(sheet));

        var hrefs = AllHrefs(sheet);
        Assert.Contains("/WeeklyCharts", hrefs);
        Assert.Contains("/Pumbility", hrefs);
        Assert.Contains("/Titles", hrefs);
        Assert.Contains("/PhoenixCalculator", hrefs);
        Assert.Contains("/PumbilityCalculator", hrefs);
        Assert.Contains(hrefs, h => h.Contains("PhoenixRecap"));
    }

    [Fact]
    public void TheRecapIsOfferedOnPhoenixOneOnly()
    {
        Assert.Contains(AllHrefs(Render(Model(mix: MixEnum.Phoenix, hasRecap: true))),
            h => h.Contains("PhoenixRecap"));
        Assert.DoesNotContain(AllHrefs(Render(Model(mix: MixEnum.Phoenix2, hasRecap: true))),
            h => h.Contains("PhoenixRecap"));
    }

    [Theory]
    [InlineData(MixEnum.Phoenix2, "/UploadPhoenixScores")]
    [InlineData(MixEnum.XX, "/UploadXXScores")]
    [InlineData(MixEnum.Prime2, "/UploadXXScores")]
    [Trait("Verifies", "NAV-024")]
    public void ImportPointsAtTheImporterThatMixUses(MixEnum mix, string expected)
    {
        Assert.Contains(expected, AllHrefs(Render(Model(mix: mix))));
    }

    [Fact]
    public void ImportIsOfferedOnlyToSignedInPlayers()
    {
        var hrefs = AllHrefs(Render(Model(loggedIn: false, mix: MixEnum.XX)));

        Assert.DoesNotContain("/UploadXXScores", hrefs);
        Assert.DoesNotContain("/UploadPhoenixScores", hrefs);
    }
}
