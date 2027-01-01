using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Moq;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Catalog.Domain;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Tests.TestData;
using ScoreTracker.Tests.TestHelpers;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class GetChartListHandlerTests : FilterHandlerTestBase
{
    private static readonly DateOnly TheFirstUpdate = new(2026, 7, 9);
    private static readonly DateOnly TheNewestUpdate = new(2026, 11, 24);

    public GetChartListHandlerTests()
    {
        Charts.Setup(c => c.GetSongNames(It.IsAny<Name>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Name, Name>());
        Scores.Setup(s => s.GetChartScoreAggregates(It.IsAny<MixEnum>(), It.IsAny<CancellationToken>())).ReturnsAsync([]);
    }

    [Theory]
    [InlineData(null, "Cedar D21, Birch S20, élan S20, Ash S20", "Ash S20, Birch S20, élan S20, Cedar D21")]
    [InlineData(ChartSearchSort.Level, "Cedar D21, Birch S20, élan S20, Ash S20", "Ash S20, Birch S20, élan S20, Cedar D21")]
    [InlineData(ChartSearchSort.ScoringLevel, "Cedar D21, élan S20, Ash S20, Birch S20", "Ash S20, élan S20, Cedar D21, Birch S20")]
    [InlineData(ChartSearchSort.PassDifficulty, "Birch S20, Ash S20, élan S20, Cedar D21", "élan S20, Ash S20, Birch S20, Cedar D21")]
    [InlineData(ChartSearchSort.Popularity, "Birch S20, Ash S20, élan S20, Cedar D21", "Cedar D21, Ash S20, élan S20, Birch S20")]
    [InlineData(ChartSearchSort.DebutEra, "Birch S20, Ash S20, élan S20, Cedar D21", "Cedar D21, Ash S20, élan S20, Birch S20")]
    [InlineData(ChartSearchSort.Name, "Ash S20, Birch S20, Cedar D21, élan S20", "élan S20, Cedar D21, Birch S20, Ash S20")]
    [InlineData(ChartSearchSort.Bpm, "Birch S20, Ash S20, élan S20, Cedar D21", "Ash S20, élan S20, Birch S20, Cedar D21")]
    [InlineData(ChartSearchSort.Nps, "élan S20, Ash S20, Birch S20, Cedar D21", "Birch S20, Ash S20, élan S20, Cedar D21")]
    [InlineData(ChartSearchSort.Duration, "Cedar D21, Ash S20, élan S20, Birch S20", "élan S20, Ash S20, Cedar D21, Birch S20")]
    [InlineData(ChartSearchSort.MyGrade, "élan S20, Ash S20, Birch S20, Cedar D21", "Birch S20, Ash S20, élan S20, Cedar D21")]
    [InlineData(ChartSearchSort.MyRecent, "Birch S20, élan S20, Ash S20, Cedar D21", "Ash S20, élan S20, Birch S20, Cedar D21")]
    [Trait("Verifies", "CHLIST-006")]
    public async Task EachSortRunsItsOwnWayFirstAndWhatNobodyKnowsComesLast(ChartSearchSort? sort, string first, string turned)
    {
        SeedFourTrees();

        Assert.Equal(first, Said(await List(sort: sort, userId: PlayerOne)));
        Assert.Equal(turned, Said(await List(sort: sort, isTurnedRound: true, userId: PlayerOne)));
    }

    [Fact]
    [Trait("Verifies", "CHLIST-006")]
    public async Task YoursFirstGoesByTheMixesEachWasPlayedOnAndWhatWasntPlayedHereFollowsTheHardestFirstBothWays()
    {
        var (everywhere, twice, hereHard, hereEasy) = (ALife("Everywhere", (MixEnum.XX, 15), (MixEnum.Phoenix, 15), (MixEnum.Phoenix2, 15)), ALife("Twice", (MixEnum.Phoenix, 16), (MixEnum.Phoenix2, 16)), AChart("Hard", 23), AChart("Easy", 17));
        var (elsewhere, never) = (ALife("Elsewhere", (MixEnum.Phoenix, 20), (MixEnum.Phoenix2, 20)), AChart("Never", 25));
        Seed([..everywhere, ..twice, ..elsewhere, hereHard, hereEasy, never]);
        SeedLetters(MixEnum.XX, (everywhere[0], ALetter(XXLetterGrade.A)));
        SeedBests(MixEnum.Phoenix, PlayerOne, ABest(everywhere[1], 950_000), ABest(twice[0], 950_000), ABest(elsewhere[0], 950_000));
        SeedBests(MixEnum.Phoenix2, PlayerOne, ABest(everywhere[2], 900_000, isBroken: true), ABest(twice[1], 950_000), ABest(hereHard, 950_000), ABest(hereEasy, 950_000));

        Assert.Equal("Everywhere S15, Twice S16, Hard S23, Easy S17, Never S25, Elsewhere S20", Said(await List(sort: ChartSearchSort.YoursFirst, userId: PlayerOne)));
        Assert.Equal("Easy S17, Hard S23, Twice S16, Everywhere S15, Never S25, Elsewhere S20", Said(await List(sort: ChartSearchSort.YoursFirst, isTurnedRound: true, userId: PlayerOne)));
    }

    [Theory]
    [InlineData(ChartSearchSort.YoursFirst)]
    [InlineData(ChartSearchSort.MyGrade)]
    [InlineData(ChartSearchSort.MyRecent)]
    [Trait("Verifies", "CHLIST-006")]
    public async Task ASortAboutAPlayerWhoIsntThereIsTheUsualOne(ChartSearchSort sort)
    {
        SeedFourTrees();

        Assert.Equal(Said(await List()), Said(await List(sort: sort)));
    }

    [Fact]
    [Trait("Verifies", "CHLIST-006")]
    public async Task OnAMixWithLettersTheGradeIsTheLetterAndTheVotesAreTheScoringLevel()
    {
        var (bee, slam, wire) = (AChart("Bee", 18, MixEnum.XX), AChart("Slam", 18, MixEnum.XX), AChart("Wire", 18, MixEnum.XX));
        Seed(bee, slam, wire);
        SeedLetters(MixEnum.XX, (bee, ALetter(XXLetterGrade.A, 990_000)), (slam, ALetter(XXLetterGrade.SSS)),
            (wire, ALetter(XXLetterGrade.A, 950_000)));
        Ratings.Setup(r => r.GetAllChartRatedDifficulties(MixEnum.XX, It.IsAny<CancellationToken>()))
            .ReturnsAsync([new ChartDifficultyRatingRecord(wire.Id, 18.7, 9, .2)]);

        Assert.Equal("Slam S18, Bee S18, Wire S18", Said(await List(MixEnum.XX, sort: ChartSearchSort.MyGrade, userId: PlayerOne)));
        Assert.Equal("Wire S18, Bee S18, Slam S18", Said(await List(MixEnum.XX)));
    }

    [Fact]
    [Trait("Verifies", "CHLIST-006")]
    public async Task TheChartsOfOneSongStandSinglesFirstByTheirLevel()
    {
        Seed(AChart("Slam", 20, more: chart => chart.WithType(ChartType.Double)), AChart("Slam", 18),
            AChart("Slam", 2, more: chart => chart.WithType(ChartType.CoOp)), AChart("Slam", 7));

        Assert.Equal("Slam S7, Slam S18, Slam D20, Slam CoOp2", Said(await List(sort: ChartSearchSort.Name)));
    }

    [Theory]
    [InlineData(1, 1, 24)]
    [InlineData(3, 3, 2)]
    [InlineData(9, 3, 2)]
    [InlineData(-1, 1, 24)]
    [InlineData(null, 1, 50)]
    [Trait("Verifies", "CHLIST-001")]
    public async Task APageHolds24AndOnePastTheLastIsTheLast(int? page, int number, int charts)
    {
        Seed(Enumerable.Range(0, 50).Select(i => AChart($"Song {i:00}", 20)).ToArray());

        var list = await List(how: query => query with { Page = page });

        Assert.Equal((number, charts, 50), (list.Number, list.Charts.Count, list.Count));
    }

    [Fact]
    [Trait("Verifies", "CHLIST-010")]
    public async Task OneAnswerHoldsTheChartsTheirNumberTheQuickFiltersAndWhatEachConditionCosts()
    {
        SeedQuickFilters();

        var list = await List(text: "slma s20+", filter: "songType = 'Arcade' and passed = false", userId: PlayerOne);

        Assert.Equal("Slam S22, Slam S20", Said(list));
        Assert.Equal(("slam s20+", true, 2), (list.Meant, list.IsWhole, list.CountWithoutText));
        Assert.Equal([("songType = 'Arcade'", "passed = false", 3), ("passed = false", "songType = 'Arcade'", 2)],
            list.Conditions.Select(condition => (condition.Text, condition.Without, condition.CountWithout)));
        Assert.Equal([(QuickFilterKind.New, 0), (QuickFilterKind.Uprated, 1), (QuickFilterKind.Downrated, 0), (QuickFilterKind.NotPassed, 2), (QuickFilterKind.Passed, 0)],
            list.QuickFilters.Select(quick => (quick.Kind, quick.Count)));
    }

    [Fact]
    public async Task EachConditionSaysWhereItIsSaidAndWhetherAQuickFilterSaysItAlready()
    {
        SeedQuickFilters();

        var list = await List(filter: "passed <> true and songType = 'Arcade' and change = 'Uprated' and onMix = 'Phoenix' and bpm between 173-181", userId: PlayerOne);

        Assert.Equal([(FilterPart.YourScores, true), (FilterPart.SongType, false), (FilterPart.ThroughTheMixes, true), (FilterPart.ThroughTheMixes, true), (null, false)],
            list.Conditions.Select(condition => (condition.SaidIn, condition.IsAQuickFilter)));
    }

    [Theory]
    [InlineData("", "version = '1.03.0'", "change = 'Uprated' and onMix = 'Phoenix'", "change = 'Downrated'", "passed = false", "passed = true")]
    [InlineData("passed = true", "passed = true and version = '1.03.0'", "passed = true and change = 'Uprated' and onMix = 'Phoenix'", "passed = true and change = 'Downrated'", "passed = false", "+")]
    [InlineData("change = 'Downrated' and passed <> true and bpm >= 150", "passed <> true and bpm >= 150 and version = '1.03.0'", "passed <> true and bpm >= 150 and change = 'Uprated' and onMix = 'Phoenix'", "+passed <> true and bpm >= 150", "+change = 'Downrated' and bpm >= 150", "change = 'Downrated' and bpm >= 150 and passed = true")]
    [InlineData("onMix = 'Phoenix' and change in ('Uprated')", "version = '1.03.0'", "+", "change = 'Downrated'", "onMix = 'Phoenix' and change in ('Uprated') and passed = false", "onMix = 'Phoenix' and change in ('Uprated') and passed = true")]
    [InlineData("level = S20 or level = S22", "(level = S20 or level = S22) and version = '1.03.0'", "(level = S20 or level = S22) and change = 'Uprated' and onMix = 'Phoenix'", "(level = S20 or level = S22) and change = 'Downrated'", "(level = S20 or level = S22) and passed = false", "(level = S20 or level = S22) and passed = true")]
    [Trait("Verifies", "CHLIST-004")]
    public async Task APressOnAQuickFilterWritesItInPlaceOfItsNeighborAndASecondTakesItOut(string filter, params string[] pressed)
    {
        SeedQuickFilters();

        var quick = (await List(filter: filter, userId: PlayerOne)).QuickFilters;

        Assert.Equal(pressed, quick.Select(each => (each.IsOn ? "+" : "") + each.Filter));
    }

    [Fact]
    [Trait("Verifies", "CHLIST-004")]
    public async Task AQuickFilterSaysWhatItIsAboutAndShowsItsHardestSongsNoneTwice()
    {
        SeedQuickFilters();

        var quick = (await List()).QuickFilters;

        Assert.Equal([QuickFilterKind.New, QuickFilterKind.Uprated, QuickFilterKind.Downrated], quick.Select(each => each.Kind));
        Assert.Equal(("1.03.0", MixEnum.Phoenix, MixEnum.Phoenix), (quick[0].Version, quick[1].MixBefore, quick[2].MixBefore));
        Assert.Equal(["Bamboo", "Slam", "Odin+Slam Remix"], quick.Select(each => string.Join('+', each.Songs.Select(song => song.Name))));
        Assert.Equal([1, 1, 2], quick.Select(each => each.Count));
    }

    [Theory]
    [InlineData(MixEnum.FirstDanceFloor, "")]
    [InlineData(MixEnum.Exceed, "")]
    [InlineData(MixEnum.Prex3, "Uprated from Premiere3, Downrated from Premiere3")]
    [InlineData(MixEnum.Rise, "Uprated from Phoenix, Downrated from Phoenix")]
    [Trait("Verifies", "CHLIST-004")]
    public async Task AQuickFilterTheMixHasNoAnswerForIsntThere(MixEnum mix, string offered)
    {
        Seed(AChart("Slam", 9, mix, chart => chart.WithAddedIn("Release")));

        Assert.Equal(offered, string.Join(", ", (await List(mix)).QuickFilters.Select(quick => $"{quick.Kind} from {quick.MixBefore}")));
    }

    [Theory]
    [InlineData("level =", false, "", 0)]
    [InlineData("level = S20 and pas", false, "level = S20", 1)]
    [InlineData("mkae = 5", false, "", 0)]
    [InlineData("", true, "", 6)]
    [InlineData("s20", true, "level = S20", 1)]
    [Trait("Verifies", "CHLIST-011")]
    public async Task AFilterNobodyCanReadFindsNothingAndItsFinishedPartCounts(string filter, bool isWhole, string kept, int count)
    {
        SeedQuickFilters();

        var list = await List(filter: filter);

        Assert.Equal((isWhole, kept, count), (list.IsWhole, list.WrittenFilter, list.Count));
    }

    [Fact]
    public async Task TheFilterComesBackAsItWasTypedBesideTheWayItsWritten()
    {
        SeedQuickFilters();

        var list = await List(filter: "version = '1.03' and not passed");

        Assert.Equal(("version = '1.03' and not passed", "version = '1.03.0' and passed = false"), (list.Filter, list.WrittenFilter));
    }

    [Fact]
    [Trait("Verifies", "CHLIST-011")]
    public async Task AFilterThatsTooLongFindsNothing()
    {
        SeedQuickFilters();

        var list = await List(filter: string.Join(" or ", Enumerable.Repeat("songType = 'Arcade'", 60)));

        Assert.Equal((false, 0, 0), (list.IsWhole, list.Count, list.Conditions.Count));
    }

    [Fact]
    [Trait("Verifies", "CHLIST-011")]
    public async Task ForSomebodySignedOutWhatAsksAboutThePlayerIsLeftOutAndSaid()
    {
        SeedQuickFilters();

        var list = await List(filter: "level >= 20 and passed = false and grade < 'S'");

        Assert.Equal(("level >= 20 and passed = false and grade < 'S'", 5), (list.WrittenFilter, list.Count));
        Assert.Equal([new LeftOutOfAFilter("passed", "passed = false"), new LeftOutOfAFilter("grade", "grade < 'S'")], list.LeftOut);
        Assert.Equal([("level >= 20", "passed = false and grade < 'S'", 6)], list.Conditions.Select(each => (each.Text, each.Without, each.CountWithout)));
    }

    [Fact]
    [Trait("Verifies", "CHLIST-013")]
    public async Task ScoresAreCountedForThePageOfAListSortedByThemAndForAFileThatHoldsThem()
    {
        var (bee, slam) = (AChart("Bee", 20), AChart("Slam", 21));
        Seed(bee, slam);
        Scores.Setup(s => s.GetChartScoreAggregates(MixEnum.Phoenix2, It.IsAny<CancellationToken>()))
            .ReturnsAsync([new ChartScoreAggregate(bee.Id, 40, 0, 2), new ChartScoreAggregate(slam.Id, 12, 0, 1)]);
        Scores.Setup(s => s.GetChartScoreAggregates(MixEnum.Phoenix2, new[] { bee.Id, slam.Id }, It.IsAny<CancellationToken>()))
            .ReturnsAsync([new ChartScoreAggregate(bee.Id, 41, 0, 2), new ChartScoreAggregate(slam.Id, 90, 0, 1)]);

        Assert.Equal([0, 0], (await List(sort: ChartSearchSort.Name)).Charts.Select(chart => chart.ScoreCount));
        Assert.Empty(Scores.Invocations);

        Assert.Equal([41, 90], (await List(sort: ChartSearchSort.Popularity)).Charts.Select(chart => chart.ScoreCount));
        Assert.Equal([12, 40], (await List(how: query => query with { Page = null, IncludeScoreCounts = true })).Charts.Select(chart => chart.ScoreCount));
    }

    [Fact]
    [Trait("Verifies", "CHLIST-005")]
    public async Task ACardHasWhatsKnownOfItsChartAndThePlayersBestOnTheMixItsReadOn()
    {
        SeedFourTrees();

        var ash = (await List(filter: "song = 'Ash'", userId: PlayerOne)).Charts.Single();

        Assert.Equal((7.1m, TierListCategory.Hard, 20.2), (ash.Nps, ash.PassDifficulty, ash.ScoringLevel));
        Assert.Equal((950_000, false, Morning.AddDays(-3)), (ash.My!.PhoenixScore, ash.My.IsBroken, ash.My.RecordedOn));
    }

    [Fact]
    [Trait("Verifies", "CHLIST-014")]
    public async Task AListSaysWhichChartsItFoundOnAllOfItsPagesAndWhatIsKnownOfAnyChartOfTheMix()
    {
        SeedFourTrees();

        var list = await List(filter: "level = S20", how: query => query with { Page = 1, PageSize = 2 });

        Assert.Equal(("Birch S20, élan S20", 3), (Said(list), list.Ids.Distinct().Count()));
        Assert.Subset(list.Ids.ToHashSet(), list.Charts.Select(chart => chart.Chart.Id).ToHashSet());
        Assert.Equal([true, true, true, true, false, false], new[] { "nps", "bpm", "scoringLevel", "passDifficulty", "skill", "stepArtist" }.Select(list.KnownFields.Contains));
    }

    private void SeedFourTrees()
    {
        var ash = AChart("Ash", 20, more: chart => chart.Lasting(100).WithBpm(150, 150).WithAddedIn("1.00.0", TheFirstUpdate));
        var birch = AChart("Birch", 20, more: chart => chart.Lasting(0).WithBpm(100, 440).WithAddedIn("1.03.0", TheNewestUpdate, 40));
        var cedar = AChart("Cedar", 21, more: chart => chart.WithType(ChartType.Double).WithOriginalMix(MixEnum.XX).Lasting(150));
        var elan = AChart("élan", 20, more: chart => chart.Lasting(90).WithBpm(150, 150).WithAddedIn("1.00.0", TheFirstUpdate));
        SeedCatalog(Catalogs.Of([ash.AddedIn!, birch.AddedIn!, new VersionStamp(MixEnum.XX, "1.00.0", new DateOnly(2019, 1, 7), 10)], elan, cedar, birch, ash));
        ScoringLevels.Setup(s => s.GetScoringLevels(MixEnum.Phoenix2, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, double> { [ash.Id] = 20.2, [cedar.Id] = 20.9, [elan.Id] = 20.5 });
        SeedTiers(MixEnum.Phoenix2, "Pass Count", (ash, TierListCategory.Hard), (birch, TierListCategory.VeryHard),
            (cedar, TierListCategory.Unrecorded), (elan, TierListCategory.Overrated));
        Metrics.Setup(m => m.GetMetricsByChart(PiuCenterMetrics.Source, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { (ash, 7.1m), (birch, 5m), (elan, 9m) }.ToDictionary(each => each.Item1.Id,
                each => (IReadOnlyList<ChartSkillMetric>)[new ChartSkillMetric(each.Item1.Id, PiuCenterMetrics.Nps, each.Item2, null)]));
        Scores.Setup(s => s.GetChartScoreAggregates(MixEnum.Phoenix2, It.IsAny<CancellationToken>()))
            .ReturnsAsync([new ChartScoreAggregate(ash.Id, 5, 0, 1), new ChartScoreAggregate(birch.Id, 40, 0, 1), new ChartScoreAggregate(elan.Id, 5, 0, 1)]);
        Scores.Setup(s => s.GetChartScoreAggregates(MixEnum.Phoenix2, It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>())).ReturnsAsync([]);
        SeedBests(MixEnum.Phoenix2, PlayerOne, ABest(ash, 950_000, daysAgo: 3), ABest(birch, 900_000, daysAgo: 1, isBroken: true),
            ABest(elan, 990_000, daysAgo: 2));
    }

    private void SeedQuickFilters()
    {
        var slam = ALife("Slam", (MixEnum.Phoenix, 21), (MixEnum.Phoenix2, 22));
        var odin = ALife("Odin", (MixEnum.Phoenix, 24), (MixEnum.Phoenix2, 23));
        var radetzky = ALife("Radetzky", (MixEnum.XX, 20), (MixEnum.Phoenix2, 21));
        var slamS20 = AChart("Slam", 20, more: chart => chart.WithAddedIn("1.00.0", TheFirstUpdate));
        var remix = ALife("Slam Remix", (MixEnum.Phoenix, 22), (MixEnum.Phoenix2, 21)).Select(chart => chart with { Song = chart.Song with { Type = SongType.Remix } }).ToArray();
        var bamboo = AChart("Bamboo", 19, more: chart => chart.WithAddedIn("1.03.0", TheNewestUpdate, 40));
        Seed([..slam, ..odin, ..radetzky, ..remix, slamS20, bamboo]);
        SeedBests(MixEnum.Phoenix2, PlayerOne, ABest(odin[1], 950_000), ABest(slam[1], 900_000, isBroken: true), ABest(radetzky[1], 980_000), ABest(bamboo, 980_000));
    }

    private Task<ChartListPage> List(MixEnum mix = MixEnum.Phoenix2, string? text = null, string? filter = null,
        ChartSearchSort? sort = null, bool isTurnedRound = false, Guid? userId = null,
        Func<GetChartListQuery, GetChartListQuery>? how = null)
    {
        var query = new GetChartListQuery(mix, userId) { Text = text, Filter = filter, Sort = sort, IsTurnedRound = isTurnedRound };
        return ListHandler().Handle(how?.Invoke(query) ?? query, CancellationToken.None);
    }

    private static string Said(ChartListPage list)
    {
        return string.Join(", ", list.Charts.Select(chart => $"{chart.Chart.Song.Name} {chart.Chart.DifficultyString}"));
    }

    private static Chart[] ALife(string song, params (MixEnum Mix, int Level)[] on)
    {
        var chart = AChart(song, on[0].Level, on[0].Mix);
        return on.Select(each => chart with { Mix = each.Mix, Level = each.Level }).ToArray();
    }

    private static RecordedPhoenixScore ABest(Chart chart, int score, int daysAgo = 0, bool isBroken = false)
    {
        return new RecordedPhoenixScore(chart.Id, score, null, isBroken, Morning.AddDays(-daysAgo));
    }

    private static XXChartAttempt ALetter(XXLetterGrade letter, int? score = null)
    {
        return new XXChartAttempt(letter, false, score, Morning);
    }
}
