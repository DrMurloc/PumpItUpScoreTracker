using AngleSharp.Dom;
using Bunit;
using Microsoft.AspNetCore.Components.Web;
using Moq;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.ChartIntelligence.Contracts;
using ScoreTracker.ChartIntelligence.Contracts.Queries;
using ScoreTracker.Components;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.PlayerProgress.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web.Components;
using Xunit;
using ChartType = ScoreTracker.SharedKernel.Enums.ChartType;
using static ScoreTracker.Web.Components.ChartDetailsDialog;

namespace ScoreTracker.Tests.Components;

public sealed class StatsTabTests : OneChartTestBase
{
    private const string Stats = "[data-panel=Stats]";

    [Fact]
    [Trait("Verifies", "CSTATS-019")]
    [Trait("Verifies", "CHANNEL-013")]
    [Trait("Verifies", "POPULAR-017")]
    [Trait("Verifies", "PRESENCE-001")]
    [Trait("Verifies", "DETAILS-007")]
    public void EverythingItHasToSayStandsInItsOrder()
    {
        TheirBestIs(Best(984_156));
        Tiers("Pass Count", TierListCategory.Hard);
        Tiers("Scores", TierListCategory.Medium);
        Tracked(12, 9, (PhoenixLetterGrade.SSS, 2), (PhoenixLetterGrade.SS, 4), (PhoenixLetterGrade.S, 3));
        Wears(new IdentityChipRecord(IdentityChipKind.Core, IdentityTier.Identity, "bracket", "Brackets", BadgeCategory.Brackets, .5m));
        Mediator.Setup(m => m.Send(It.Is<GetChartPumbilityPresenceQuery>(q => q.ViewerId == Owner.Id), It.IsAny<CancellationToken>())).ReturnsAsync(new ChartPumbilityPresenceRecord([], null, [], null, When));
        AreAlike((Named("Kugutsu", 21), .81));

        var stats = OpenOn(DetailsTab.Stats, NineteenFifty with { Song = NineteenFifty.Song with { Channel = Channel.WorldMusic } }, more: p => p.Add(d => d.OfficialPlace, 1_393).Add(d => d.OfficialFolderPlace, 11)).Find($"{Stats} > .cd-stats");

        Assert.Equal(["History", "Channel", "Played", "Pass difficulty", "Score difficulty", "Pass rate", "Notes per second", "Length", "Core Skills", "PUMBILITY top 50s by title", "Grades", "Charts like this", "View full chart on PIU Center"],
            stats.QuerySelectorAll(".piu-h3, dt:not(.piu-life dt), .skills > div > span:first-child, .chart-overline, .piu-graphcard .title, .there").Select(NameOf));
        Assert.Equal(["Channel: World Music", "Popularity overall · #1,393 Popularity in S20 · #11", "Hard", "Medium", "75% of 12", "9.8", "2:00"], stats.QuerySelectorAll(".piu-factrows dd").Select(fact => fact.QuerySelector(".lines") is { } lines ? string.Join(' ', lines.Children.Select(Plain)) : Plain(fact)));
        Assert.Equal("/Charts?Channel=WorldMusic", stats.QuerySelector("dd a")!.GetAttribute("href"));
    }

    [Fact]
    [Trait("Verifies", "PRESENCE-011")]
    public void WithATieInTheTopFiftyTheGraphSaysTheSamePlaceAsTheScore()
    {
        TheirBestIs(Best(984_156));
        Mediator.Setup(m => m.Send(It.IsAny<GetScoreWorthsQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(new ScoreWorths(new Dictionary<PhoenixScore, ScoreWorth> { [984_156] = new(346.86, 0, 18) }, null));
        Mediator.Setup(m => m.Send(It.IsAny<GetChartPumbilityPresenceQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(new ChartPumbilityPresenceRecord(
            [new PumbilityPresenceColumn("PLATINUM LV.5", "PLATINUM", 5, 100, 3, null, [4, 9, 20], null, null)], null, [], new PumbilityPresenceViewer(0, 19), When));

        var dialog = OpenOn(DetailsTab.Stats);

        Assert.EndsWith("#18 in your top 50", Plain(dialog, ".cd-yours .worth"));
        Assert.Contains("it's #18 in your top 50.", Plain(dialog, $"{Stats} .presence"));
        Assert.DoesNotContain("#19", Plain(dialog, $"{Stats} .presence"));
    }

    [Theory]
    [Trait("Verifies", "CSTATS-019")]
    [InlineData(MixEnum.Phoenix2, "No similar charts for this one yet.")]
    [InlineData(MixEnum.XX, "Charts are compared on Phoenix, Phoenix 2 and RISE.")]
    public void AChartNobodyPassedThatTheCatalogKnowsLittleOfHasNoEmptyPiece(MixEnum mix, string note)
    {
        Tracked(3, 0);
        var bare = Named("Dead End", 21, ChartType.CoOp) with { NoteCount = null };

        var stats = OpenOn(DetailsTab.Stats, bare with { Song = bare.Song with { Duration = TimeSpan.Zero } }, mix).Find(Stats);

        Assert.Empty(stats.QuerySelectorAll(".piu-factrows, .skills, .presence, .piu-graphcard, .piu-chartrow, .piu-notice"));
        Assert.Equal(["History", "Charts like this"], stats.QuerySelectorAll(".piu-h3").Select(NameOf));
        Assert.Equal(note, Plain(stats.QuerySelector(".cd-note")!));
    }

    [Theory]
    [Trait("Verifies", "CSTATS-019")]
    [InlineData(1_173, 0)]
    [InlineData(null, 120)]
    [InlineData(0, 120)]
    public void WithoutItsNotesOrItsLengthNobodyDividesByThem(int? notes, int seconds)
    {
        var stats = OpenOn(DetailsTab.Stats, NineteenFifty with { NoteCount = notes, Song = NineteenFifty.Song with { Duration = TimeSpan.FromSeconds(seconds) } }).Find(Stats);

        Assert.Equal(seconds == 0 ? [] : ["Length"], stats.QuerySelectorAll(".piu-factrows dt").Select(Plain));
    }

    [Fact]
    [Trait("Verifies", "CSTATS-019")]
    public void AChartThreePlayersPassedHasARateAndNoGrades()
    {
        Tracked(4, 3, (PhoenixLetterGrade.SS, 3));

        var stats = OpenOn(DetailsTab.Stats).Find(Stats);

        Assert.Contains("75% of 4", Plain(stats));
        Assert.Empty(stats.QuerySelectorAll(".piu-graphcard"));
    }

    [Theory]
    [Trait("Verifies", "CSTATS-019")]
    [InlineData(984_156, 2, false, "7 of 9 have SS or better, and so do you.", "SSS+:0|SSS:2|SS+:0|SS:5|S+:0|S:2", "grade-ss")]
    [InlineData(996_000, 2, false, "1 of 10 have SSS+ or better, and so do you.", "SSS+:1|SSS:2|SS+:0|SS:5|S+:0|S:2", "grade-sssplus")]
    [InlineData(812_000, 2, false, "10 of 10 have A or better, and so do you.", "SSS+:0|SSS:2|SS+:0|SS:5|S+:0|S:2|AAA+:0|AAA:0|AA+:0|AA:0|A+:0|A:1", "grade-a")]
    [InlineData(984_156, 2, true, "Half of them have SS or better.", "SSS+:0|SSS:2|SS+:0|SS:5|S+:0|S:2", null)]
    [InlineData(984_156, 7, true, "Half of them have SS or better.", "SSS+:0|SSS:2|SS+:0|SS:5|S+:0|S:7", null)]
    public void TheGradesSayHowManyGotEachAndWhichIsTheirs(int best, int haveS, bool isBroken, string says, string bars, string? theirs)
    {
        TheirBestIs(Best(best, isBroken: isBroken));
        Tracked(20, 7 + haveS, (PhoenixLetterGrade.SSS, 2), (PhoenixLetterGrade.SS, 5), (PhoenixLetterGrade.S, haveS));

        var dialog = OpenOn(DetailsTab.Stats);

        var drawn = dialog.FindComponent<BarGraph>().Instance.Bars;
        Assert.Equal(says, dialog.FindComponent<GraphCard>().Instance.Answer);
        Assert.Equal(bars, string.Join('|', drawn.Select(bar => $"{bar.Label}:{bar.Amount}")));
        Assert.Equal(theirs == null ? [] : [theirs], drawn.Select(bar => bar.Color).Where(color => color != "graph-quiet"));
    }

    [Fact]
    [Trait("Verifies", "CSTATS-018")]
    public void ItStartsWithTheChartsLife()
    {
        Finds(new HistoryVerdict(MixEnum.Phoenix, [],
        [
            new ChartHistoryEvent(MixEnum.Phoenix, ChartHistoryEventKind.Removed, new VersionStamp(MixEnum.Phoenix, "1.00.0", new DateOnly(2023, 7, 4), 100), null, 0),
            new ChartHistoryEvent(MixEnum.Phoenix, ChartHistoryEventKind.Revived, new VersionStamp(MixEnum.Phoenix, "2.00.0", new DateOnly(2024, 5, 27), 200), 18, -1)
        ]));

        var life = OpenOn(DetailsTab.Stats).FindComponent<ChartLife>().Instance.Events;

        Assert.Equal([new LifeEvent(MixEnum.Phoenix, LifeEventKind.Removed) { Day = new DateOnly(2023, 7, 4), Patch = "v1.00.0" }, new LifeEvent(MixEnum.Phoenix, LifeEventKind.Revived) { Day = new DateOnly(2024, 5, 27), Patch = "v2.00.0", Level = 18, Harder = -1 }], life);
    }

    [Fact]
    [Trait("Verifies", "CSTATS-018")]
    public void AChartWithoutALifeAcrossMixesHasItsDebut()
    {
        var chart = NineteenFifty with { OriginalMix = MixEnum.Exceed2, Debut = new VersionStamp(MixEnum.Exceed2, "Release", new DateOnly(2004, 11, 30), 1) };

        Assert.Equal([new LifeEvent(MixEnum.Exceed2, LifeEventKind.Debuted) { Day = new DateOnly(2004, 11, 30), Level = 20 }], OpenOn(DetailsTab.Stats, chart).FindComponent<ChartLife>().Instance.Events);
    }

    [Theory]
    [Trait("Verifies", "CSTATS-020")]
    [InlineData(TierListCategory.Medium, false, "Medium")]
    [InlineData(TierListCategory.Underrated, false, "1+ Level Harder")]
    [InlineData(TierListCategory.Hard, true, "Hard")]
    [InlineData(TierListCategory.Unrecorded, false, null)]
    public void ATierIsShownMediumIncludedAndFromPhoenixWherePhoenix2HasNone(TierListCategory tier, bool isPhoenixs, string? reads)
    {
        Tiers("Pass Count", tier, isPhoenixs);
        Tiers("Scores", tier, isPhoenixs);

        var dialog = OpenOn(DetailsTab.Stats);

        Assert.Equal(reads == null ? [] : [reads, reads], dialog.FindAll($"{Stats} .piu-factrows .piu-tag").Select(Plain));
        if (isPhoenixs) Assert.Empty(dialog.FindAll(".cd-says"));
    }

    [Fact]
    [Trait("Verifies", "SKILLS-001")]
    [Trait("Verifies", "SKILLS-021")]
    public void EverySkillIsThereWithItsSpeedInThePlaceOfTheSpeedChip()
    {
        Wears(
            new IdentityChipRecord(IdentityChipKind.Speed, IdentityTier.Identity, IdentityClaimKeys.VeryFast, "Very Fast", null, null),
            new IdentityChipRecord(IdentityChipKind.Unique, IdentityTier.Identity, "split", "Splits", BadgeCategory.DoublesTech, .4m),
            new IdentityChipRecord(IdentityChipKind.HardSection, IdentityTier.Identity, "", "", null, 27m, [new IdentityChipBadge("drill", "Drills", BadgeCategory.StaminaAndRuns)]),
            new IdentityChipRecord(IdentityChipKind.Core, IdentityTier.Feature, "twist_far", "Far Twists", BadgeCategory.Twists, .26m),
            new IdentityChipRecord(IdentityChipKind.Core, IdentityTier.Feature, "jack", "Jacks", BadgeCategory.Tech, .001m));
        Tiers("Speed", TierListCategory.Hard);

        var skills = OpenOn(DetailsTab.Stats).FindAll($"{Stats} .skills > div").Select(Plain).ToArray();

        Assert.Equal(["Core Skills✦Rare: SplitsHardest 27s: Drills", "FeaturesFar Twists 26%JacksFast"], skills);
    }

    [Theory]
    [Trait("Verifies", "CSTATS-019")]
    [InlineData("1950_-_SLAM_S20_ARCADE_v2", "https://www.piucenter.com/chart/1950_-_SLAM_S20_ARCADE_v2")]
    [InlineData(null, "https://www.piucenter.com/chart/1950_-_SLAM_S20_ARCADE")]
    public void ItLeadsToTheChartOnPiuCenterInATabOfItsOwn(string? key, string address)
    {
        if (key != null) Mediator.Setup(m => m.Send(It.IsAny<GetChartStepAnalysisQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(new ChartStepAnalysisRecord([], new Dictionary<string, decimal>(), null, null, null, null, key));

        var link = OpenOn(DetailsTab.Stats).Find($"{Stats} .there > a");

        Assert.Equal((address, "_blank"), (link.GetAttribute("href"), link.GetAttribute("target")));
    }

    [Fact]
    public async Task ItAsksOnlyOnceItIsOpenedAndNotAgain()
    {
        var dialog = Open();
        Mediator.Verify(m => m.Send(It.IsAny<GetChartVerdictQuery>(), It.IsAny<CancellationToken>()), Times.Never);

        foreach (var tab in new[] { "Stats", "Scores", "Stats" }) await dialog.FindAll("[role=tab]").Single(each => Plain(each) == tab).ClickAsync(new MouseEventArgs());

        Mediator.Verify(m => m.Send(It.IsAny<GetChartVerdictQuery>(), It.IsAny<CancellationToken>()), Times.Once);
        Mediator.Verify(m => m.Send(It.IsAny<GetSimilarChartsQuery>(), It.IsAny<CancellationToken>()), Times.Once);
        Mediator.Verify(m => m.Send(It.Is<GetTierListWithFallbackQuery>(q => q.TierListName == "Pass Count"), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task WhatFailedIsAskedForAgainByAPressAndTheRestStands()
    {
        Mediator.SetupSequence(m => m.Send(It.IsAny<GetChartIdentityQuery>(), It.IsAny<CancellationToken>())).ThrowsAsync(new InvalidOperationException("Raw words"))
            .ReturnsAsync(new Dictionary<Guid, ChartIdentityRecord> { [NineteenFifty.Id] = new(NineteenFifty.Id, [new IdentityChipRecord(IdentityChipKind.Core, IdentityTier.Identity, "jack", "Jacks", BadgeCategory.Tech, null)]) });
        var dialog = OpenOn(DetailsTab.Stats);
        Assert.Contains("2:00", Plain(dialog, Stats));
        Assert.DoesNotContain("Raw words", dialog.Markup);

        await dialog.Find($"{Stats} .piu-notice button").ClickAsync(new MouseEventArgs());

        Assert.Equal("Core SkillsJacks", Plain(dialog, $"{Stats} .skills"));
        Assert.Empty(dialog.FindAll(".piu-notice"));
        Mediator.Verify(m => m.Send(It.IsAny<GetChartVerdictQuery>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    private static string NameOf(IElement piece) => Plain(piece).Split([" ?", " ("], StringSplitOptions.None)[0];

    private void Finds(params ChartVerdictFacet[] facets) => Mediator.Setup(m => m.Send(It.IsAny<GetChartVerdictQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(facets);

    private void Tracked(int scores, int passes, params (PhoenixLetterGrade Grade, int Passes)[] grades) => Finds(new PopulationVerdict(scores, (double)passes / scores) { PassesByGrade = grades.ToDictionary(each => each.Grade, each => each.Passes) });

    private void Tiers(string list, TierListCategory tier, bool isPhoenixs = false) => Mediator.Setup(m => m.Send(It.Is<GetTierListWithFallbackQuery>(q => q.TierListName == list), It.IsAny<CancellationToken>()))
        .ReturnsAsync(new TierListResult([new SongTierListEntry(list, NineteenFifty.Id, tier, 1)], isPhoenixs));

    private void Wears(params IdentityChipRecord[] chips) => Mediator.Setup(m => m.Send(It.IsAny<GetChartIdentityQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(new Dictionary<Guid, ChartIdentityRecord> { [NineteenFifty.Id] = new(NineteenFifty.Id, chips) });
}
