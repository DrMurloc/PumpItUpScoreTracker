using System;
using System.Collections.Generic;
using System.Linq;
using Bunit;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web.Components;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class ChartSearchCardTests : ComponentTestBase
{
    public ChartSearchCardTests()
    {
        SetRendererInfo(new Microsoft.AspNetCore.Components.RendererInfo("Server", true));
    }

    [Fact]
    [Trait("Verifies", "CHARTS-016")]
    public void BadgesAreNamedInFullAndTintedByTheirFamily()
    {
        var result = ChartsPageTests.MakeResult("District 1", 21, badges: new[]
        {
            new ChartBadge("staggered_bracket", "Staggered Brackets", BadgeCategory.Brackets),
            new ChartBadge("doublestep", "Doublesteps", BadgeCategory.Tech)
        });

        var cut = RenderComponent<ChartSearchCard>(p => p.Add(x => x.Result, result));

        Assert.Contains("Staggered Brackets", cut.Markup);
        Assert.Contains("Doublesteps", cut.Markup);
        Assert.Single(cut.FindAll(".badgecat-brackets"));
        Assert.Single(cut.FindAll(".badgecat-tech"));
    }

    [Fact]
    [Trait("Verifies", "CHARTS-016")]
    public void LegacyResultsWearTheCommunityVoteChipModernOnesThePassChip()
    {
        var legacy = ChartsPageTests.MakeResult("Turkey March", 6, MixEnum.Prex3,
            communityVote: TierListCategory.VeryHard);
        var modern = ChartsPageTests.MakeResult("Bee", 23, communityVote: null,
            passDifficulty: TierListCategory.Hard);

        var legacyCut = RenderComponent<ChartSearchCard>(p => p.Add(x => x.Result, legacy));
        var modernCut = RenderComponent<ChartSearchCard>(p => p.Add(x => x.Result, modern));

        Assert.Contains("Community Vote", legacyCut.Markup);
        Assert.Contains("Very Hard", legacyCut.Markup);
        Assert.DoesNotContain("Community Vote", modernCut.Markup);
        Assert.Contains("Pass", modernCut.Markup);
    }

    [Fact]
    [Trait("Verifies", "CHARTS-016")]
    public void SignedInVisitorsSeeUnplayedUntilARecordExists()
    {
        var unplayed = ChartsPageTests.MakeResult("Bee", 23);
        var played = ChartsPageTests.MakeResult("District 1", 21,
            my: new ChartSearchMyState(912447, PhoenixLetterGrade.A, PhoenixPlate.TalentedGame, null, null,
                true, false, DateTimeOffset.Parse("2026-06-01T00:00:00Z")));

        var unplayedCut = RenderComponent<ChartSearchCard>(p => p
            .Add(x => x.Result, unplayed).Add(x => x.ShowMyState, true));
        var playedCut = RenderComponent<ChartSearchCard>(p => p
            .Add(x => x.Result, played).Add(x => x.ShowMyState, true));

        Assert.Contains("Unplayed", unplayedCut.Markup);
        Assert.Contains("912,447", playedCut.Markup);
        Assert.Contains("TG", playedCut.Markup);
    }

    [Theory]
    [InlineData(MixEnum.Rise, "FC")]
    [InlineData(MixEnum.RiseArcade, "UG")]
    [InlineData(MixEnum.Phoenix2, "UG")]
    [Trait("Verifies", "CHARTS-016")]
    [Trait("Verifies", "PSCALC-005")]
    public void ThePlateReadsAsTheMixInViewWritesIt(MixEnum mix, string plate)
    {
        var result = ChartsPageTests.MakeResult("District 1", 21, mix,
            my: new ChartSearchMyState(997500, PhoenixLetterGrade.SSS, PhoenixPlate.UltimateGame, null, null,
                false, true, DateTimeOffset.Parse("2026-06-01T00:00:00Z")));

        var cut = RenderComponent<ChartSearchCard>(p => p
            .Add(x => x.Result, result).Add(x => x.ShowMyState, true));

        Assert.Equal(plate, cut.Find(".srp-card-plate").TextContent);
    }

    [Fact]
    [Trait("Verifies", "CHARTS-016")]
    public void ALegacyGradeRendersAsLetterArtNotBareText()
    {
        var result = ChartsPageTests.MakeResult("Turkey March", 6, MixEnum.Prex3,
            my: new ChartSearchMyState(null, null, null, XXLetterGrade.D, 88000, true,
                true, DateTimeOffset.Parse("2026-06-01T00:00:00Z")));

        var cut = RenderComponent<ChartSearchCard>(p => p
            .Add(x => x.Result, result).Add(x => x.ShowMyState, true));

        var src = cut.Find(".srp-card-my img").GetAttribute("src")!;
        Assert.Contains("/letters/d_broken.png", src);
        Assert.DoesNotContain("⨯", cut.Markup);
    }

    [Fact]
    [Trait("Verifies", "CHARTS-016")]
    public void ABpmThatChangesReadsAsItsSlowestAndItsFastest()
    {
        var result = ChartsPageTests.MakeResult("District 1", 21, bpm: Bpm.From(100, 440));

        var cut = RenderComponent<ChartSearchCard>(p => p.Add(x => x.Result, result));

        Assert.Contains("BPM 100 ~ 440", cut.FindAll(".srp-card-facts span").Select(fact => fact.TextContent));
    }

    [Fact]
    [Trait("Verifies", "CHARTS-014")]
    public void TheLeadFactRendersAheadOfTheStandingFacts()
    {
        var result = ChartsPageTests.MakeResult("District 1", 21);

        var cut = RenderComponent<ChartSearchCard>(p => p
            .Add(x => x.Result, result).Add(x => x.LeadFact, "Scoring level 21.4"));

        Assert.Equal("Scoring level 21.4", cut.Find(".srp-card-fact-lead").TextContent);
    }

    [Fact]
    [Trait("Verifies", "CHARTS-023")]
    public void TheStateBorderLanguagePutsPassedAheadOfToDo()
    {
        var passed = ChartsPageTests.MakeResult("Passed", 19,
            my: new ChartSearchMyState(950000, PhoenixLetterGrade.AAA, null, null, null, false,
                true, DateTimeOffset.Parse("2026-06-01T00:00:00Z")));
        var todoOnly = ChartsPageTests.MakeResult("Saved", 19);

        var passedCut = RenderComponent<ChartSearchCard>(p => p
            .Add(x => x.Result, passed).Add(x => x.IsToDo, true).Add(x => x.ShowMyState, true));
        var todoCut = RenderComponent<ChartSearchCard>(p => p
            .Add(x => x.Result, todoOnly).Add(x => x.IsToDo, true).Add(x => x.ShowMyState, true));

        Assert.NotNull(passedCut.Find(".srp-card-pass"));
        Assert.Empty(passedCut.FindAll(".srp-card-todo"));
        Assert.NotNull(todoCut.Find(".srp-card-todo"));
    }

    [Fact]
    [Trait("Verifies", "CHARTS-019")]
    public void TheWholeCardIsOneLinkToTheChartPage()
    {
        var result = ChartsPageTests.MakeResult("District 1", 21);

        var cut = RenderComponent<ChartSearchCard>(p => p.Add(x => x.Result, result));

        var href = cut.Find(".srp-card-link").GetAttribute("href");
        Assert.StartsWith("/Charts/phoenix/district-1/", href);
    }
}
