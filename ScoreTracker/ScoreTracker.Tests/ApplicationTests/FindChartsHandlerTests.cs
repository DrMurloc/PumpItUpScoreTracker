using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Caching.Memory;
using Moq;
using ScoreTracker.Catalog.Application;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Catalog.Domain;
using ScoreTracker.Catalog.Domain.Pql;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Tests.TestData;
using ScoreTracker.Tests.TestHelpers;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class FindChartsHandlerTests : FilterHandlerTestBase
{
    public static TheoryData<MixEnum> MixesPeoplePlayOn => new(MixEnum.Phoenix2, MixEnum.Phoenix, MixEnum.Rise,
        MixEnum.RiseArcade, MixEnum.XX);

    public static TheoryData<MixEnum> MixesWithPhoenixScoring => new(MixEnum.Phoenix2, MixEnum.Phoenix, MixEnum.Rise,
        MixEnum.RiseArcade);

    [Fact]
    [Trait("Verifies", "PQL-001")]
    [Trait("Verifies", "PQL-012")]
    [Trait("Verifies", "PQL-014")]
    public async Task TheAnswerHoldsTheChartsTheLevelsAndTheFilterAsItsKept()
    {
        var goodNight = AChart("Good Night", 20);
        Seed(goodNight, AChart("Odin", 23));

        var found = await Ask("s20-22 not passed", PlayerOne, MixEnum.Phoenix2, allowMistakes: true);
        Assert.Equal(FilterMistakeKind.AndOrOr, found.Mistake!.Kind);

        found = await Ask("s20-22 and not passed", PlayerOne);

        Assert.Equal([goodNight], found.Charts);
        Assert.Equal([new FilterLevel(ChartTypeCategory.Single, 20)], found.Levels);
        Assert.Equal("level between S20-S22 and passed = false", found.Filter);
        Assert.Null(found.Mistake);
    }

    [Fact]
    [Trait("Verifies", "PQL-011")]
    public async Task ATextThatCantBeReadIsNeitherEveryChartNorNone()
    {
        Seed(AChart("Good Night", 20));

        var found = await Ask("level between S20-S22 and songType = 'Remixx'", PlayerOne, allowMistakes: true);

        Assert.Equal(new FilterMistake(FilterMistakeKind.NoSuchValue, 37, 45), found.Mistake);
        Assert.Null(found.Charts);
        Assert.Null(found.Levels);
        Assert.Null(found.Filter);
    }

    [Theory]
    [MemberData(nameof(MixesPeoplePlayOn))]
    [Trait("Verifies", "PQL-002")]
    public async Task EveryFactOfAChartAndItsSongIsTheOneOfItsMix(MixEnum mix)
    {
        var known = AChart("Odin", 23, mix, chart => chart.WithNoteCount(1234).WithBpm(100, 200).Lasting(127)
            .WithArtist("Someone").WithStepArtist("Nimgo").WithSongType(SongType.ShortCut).WithChannel(Channel.WorldMusic)
            .WithAddedIn("1.01.0"));
        var unknown = AChart("Nobody Knows", 23, mix, chart => chart.WithArtist("Unknown").Lasting(0)
            .WithOriginalMix(MixEnum.Prime));
        SeedCatalog(Catalogs.Of([
            new VersionStamp(mix, "1.00.0", null, 10), new VersionStamp(mix, "1.01.0", null, 20)
        ], known, unknown));
        Metrics.Setup(m => m.GetMetricsByChart(PiuCenterMetrics.Source, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, IReadOnlyList<ChartSkillMetric>>
            {
                [known.Id] =
                [
                    new ChartSkillMetric(known.Id, "top3:bracket", 1, null),
                    new ChartSkillMetric(known.Id, "top3:brand_new_thing", 1, null),
                    new ChartSkillMetric(known.Id, "badge_fraction:twists", 1, null),
                    new ChartSkillMetric(known.Id, PiuCenterMetrics.Nps, 12.5m, null)
                ]
            });

        foreach (var filter in new[]
                 {
                     "level = S23", "type = 'Single'", "skill = 'Brackets'", "skill = 'Brand New Thing'",
                     "noteCount = 1234", "nps = 12.5", "version = '1.01.0'", "version > '1.00.0'", "debut = true",
                     $"debutMix = '{mix}'", "stepArtist = 'Nimgo'", "song = 'Odin'", "artist = 'Someone'", "songType = 'Short Cut'", "channel = 'World Music'",
                     "bpm = 150", "slowestBpm = 100", "fastestBpm = 200", "bpmChanges = true", "duration = 2:07"
                 })
            Assert.Contains(known, (await Ask(filter, mix: mix)).Charts!);
        foreach (var field in new[]
                 {
                     "skill", "nps", "noteCount", "version", "artist", "stepArtist", "channel", "bpm", "slowestBpm", "fastestBpm",
                     "duration"
                 })
            Assert.Equal([unknown], (await Ask($"{field} = none", mix: mix)).Charts);
        Assert.Equal([unknown], (await Ask("bpmChanges notlike '%'", mix: mix)).Charts);
        Assert.Equal([unknown], (await Ask("debut = false", mix: mix)).Charts);
        Assert.Empty((await Ask("skill = 'Twists'", mix: mix)).Charts!);
    }

    [Fact]
    [Trait("Verifies", "PQL-002")]
    [Trait("Verifies", "PQL-004")]
    public async Task ALevelIsReadByTheSideOfItsTypeAndACoOpsByItsPlayers()
    {
        var halfDouble = AChart("Odin", 12, MixEnum.Rise, chart => chart.WithType(ChartType.HalfDouble));
        var coOp = AChart("Odin", 18, MixEnum.XX, chart => chart.WithType(ChartType.CoOp).WithPlayerCount(3));
        Seed(halfDouble, AChart("Odin", 12, MixEnum.Rise));
        Seed(coOp, AChart("Odin", 18, MixEnum.XX));

        Assert.Equal([halfDouble], (await Ask("level = D12", mix: MixEnum.Rise)).Charts);
        var found = await Ask("level = CoOp3", mix: MixEnum.XX);
        Assert.Equal([coOp], found.Charts);
        Assert.Equal([new FilterLevel(ChartTypeCategory.CoOp, 3)], found.Levels);
        Assert.DoesNotContain(coOp, (await Ask("level = 18", mix: MixEnum.XX)).Charts!);
    }

    [Theory]
    [MemberData(nameof(MixesWithPhoenixScoring))]
    [Trait("Verifies", "PQL-002")]
    [Trait("Verifies", "PQL-008")]
    public async Task HowHardAChartIsComesFromTheMixsOwnLists(MixEnum mix)
    {
        var known = AChart("Odin", 23, mix);
        var unrecorded = AChart("Nobody Passed It", 23, mix);
        var missing = AChart("Not On The List", 23, mix);
        Seed(known, unrecorded, missing);
        SeedTiers(mix, "Pass Count", (known, TierListCategory.VeryHard), (unrecorded, TierListCategory.Unrecorded));
        SeedTiers(mix, "Scores", (known, TierListCategory.Overrated), (unrecorded, TierListCategory.Unrecorded));
        SeedTiers(mix == MixEnum.Phoenix ? MixEnum.Phoenix2 : MixEnum.Phoenix, "Pass Count",
            (missing, TierListCategory.Hard));
        ScoringLevels.Setup(s => s.GetScoringLevels(mix, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, double> { [known.Id] = 23.4499 });

        Assert.Equal([known], (await Ask("passDifficulty = 'Very Hard'", mix: mix)).Charts);
        Assert.Equal([known], (await Ask("scoreDifficulty <= 'Very Easy'", mix: mix)).Charts);
        Assert.Equal([known], (await Ask("scoringLevel = 23.4", mix: mix)).Charts);
        foreach (var field in new[] { "passDifficulty", "scoreDifficulty", "scoringLevel" })
            Assert.Equal([unrecorded, missing], (await Ask($"{field} = none", mix: mix)).Charts);
        Assert.Empty((await Ask("passDifficulty = 'Hard'", mix: mix)).Charts!);
    }

    [Fact]
    [Trait("Verifies", "PQL-002")]
    [Trait("Verifies", "PQL-013")]
    public async Task AMixWithLegacyScoringHasNoDifficultyEvenWhereRowsLieAround()
    {
        var chart = AChart("Odin", 23, MixEnum.XX);
        Seed(chart);
        SeedTiers(MixEnum.XX, "Pass Count", (chart, TierListCategory.Hard));
        SeedTiers(MixEnum.XX, "Difficulty", (chart, TierListCategory.Hard));
        ScoringLevels.Setup(s => s.GetScoringLevels(MixEnum.XX, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, double> { [chart.Id] = 23.4 });

        foreach (var field in new[] { "passDifficulty", "scoreDifficulty", "scoringLevel" })
            Assert.Equal([chart], (await Ask($"{field} = none", mix: MixEnum.XX)).Charts);
    }

    [Fact]
    [Trait("Verifies", "PQL-002")]
    [Trait("Verifies", "PQL-013")]
    public async Task OnAMixWithLegacyScoringTheVotesAreTheScoringLevel()
    {
        var voted = AChart("Slam", 21, MixEnum.XX, chart => chart.WithType(ChartType.Double));
        var unrated = AChart("Odin", 21, MixEnum.XX);
        Seed(voted, unrated);
        Ratings.Setup(r => r.GetAllChartRatedDifficulties(MixEnum.XX, It.IsAny<CancellationToken>()))
            .ReturnsAsync([new ChartDifficultyRatingRecord(voted.Id, 21.7, 9, 0.5)]);

        Assert.Equal([voted], (await Ask("scoringLevel > 21.5", mix: MixEnum.XX)).Charts);
        Assert.Equal([unrated], (await Ask("scoringLevel = none", mix: MixEnum.XX)).Charts);
        foreach (var field in new[] { "passDifficulty", "scoreDifficulty" })
            Assert.Equal([voted, unrated], (await Ask($"{field} = none", mix: MixEnum.XX)).Charts);
    }

    [Theory]
    [MemberData(nameof(MixesWithPhoenixScoring))]
    [Trait("Verifies", "PQL-009")]
    public async Task APlayersFactsComeFromTheirBestOnTheMix(MixEnum mix)
    {
        var passed = AChart("Passed", 20, mix);
        var noScore = AChart("Passed Without A Score", 20, mix);
        var broken = AChart("Broken", 20, mix);
        var unplayed = AChart("Unplayed", 20, mix);
        Seed(passed, noScore, broken, unplayed);
        SeedBests(mix, PlayerOne,
            new RecordedPhoenixScore(passed.Id, 995_000, PhoenixPlate.UltimateGame, false, Morning.AddHours(-9)),
            new RecordedPhoenixScore(noScore.Id, null, null, false, Morning.AddDays(-30)),
            new RecordedPhoenixScore(broken.Id, 912_000, PhoenixPlate.RoughGame, true, Morning.AddHours(-9.01)));
        Lists.Setup(l => l.GetSavedChartsByUser(PlayerOne, It.IsAny<CancellationToken>())).ReturnsAsync([
            new SavedChartRecord(ChartListType.ToDo, unplayed.Id),
            new SavedChartRecord(ChartListType.Favorite, unplayed.Id),
            new SavedChartRecord(ChartListType.Favorite, passed.Id)
        ]);
        Pools.Setup(p => p.GetChartsInPool(mix, PlayerOne, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new HashSet<Guid> { passed.Id });

        async Task Finds(string filter, params Chart[] charts) =>
            Assert.Equal(charts, (await Ask(filter, PlayerOne, mix)).Charts);

        await Finds("passed = true", passed, noScore);
        await Finds("played = true", passed, noScore, broken);
        await Finds("grade >= 'SSS'", passed);
        await Finds("grade = none", noScore, broken, unplayed);
        await Finds("score = 995000", passed);
        await Finds("score = none", noScore, broken, unplayed);
        await Finds("plate = 'UG'", passed);
        await Finds("plate = none", noScore, broken, unplayed);
        await Finds("recordedDays = 0", passed);
        await Finds("recordedDays = 1", broken);
        await Finds("recordedDays = 30", noScore);
        await Finds("recordedDays = none", unplayed);
        await Finds("savedIn = 'To Do'", unplayed);
        await Finds("savedIn = 'Favorites'", passed, unplayed);
        await Finds("savedIn = none", noScore, broken);
        await Finds("countsIn = 'PUMBILITY'", passed);
        await Finds("countsIn = none", noScore, broken, unplayed);
    }

    [Fact]
    [Trait("Verifies", "PQL-009")]
    [Trait("Verifies", "PQL-013")]
    public async Task AnOldBestHasItsLetterAndNoScoreAndNoPlate()
    {
        var passed = AChart("Passed", 20, MixEnum.XX);
        var broken = AChart("Broken", 20, MixEnum.XX);
        var unplayed = AChart("Unplayed", 20, MixEnum.XX);
        Seed(passed, broken, unplayed);
        SeedLetters(MixEnum.XX, (passed, new XXChartAttempt(XXLetterGrade.SS, false, 12_345_678, Morning.AddDays(-2))),
            (broken, new XXChartAttempt(XXLetterGrade.A, true, null, Morning)));

        async Task Finds(string filter, params Chart[] charts) =>
            Assert.Equal(charts, (await Ask(filter, PlayerOne, MixEnum.XX)).Charts);

        await Finds("passed = true", passed);
        await Finds("grade = 'SS'", passed);
        await Finds("grade > 'S+'", passed);
        await Finds("grade = none", broken, unplayed);
        await Finds("played = false", unplayed);
        await Finds("recordedDays = 2", passed);
        await Finds("score = none", passed, broken, unplayed);
        await Finds("plate = none", passed, broken, unplayed);
        await Finds("level = S20 and passed = true", passed);
    }

    [Fact]
    [Trait("Verifies", "PQL-009")]
    [Trait("Verifies", "PQL-011")]
    public async Task AFilterAsksAboutWhoeverAsksIt()
    {
        var chart = AChart("Odin", 22);
        Seed(chart);
        SeedBests(MixEnum.Phoenix2, PlayerOne, new RecordedPhoenixScore(chart.Id, 990_000, null, false, Morning));

        Assert.Empty((await Ask("level = S22 and passed = false", PlayerOne)).Charts!);
        Assert.Equal([chart], (await Ask("level = S22 and passed = false", PlayerTwo)).Charts);

        var signedOut = await Ask("level = S22 and (passed = false or grade >= 'S')");
        Assert.Equal([chart], signedOut.Charts);
        Assert.Equal([new LeftOutOfAFilter("passed", "passed = false"), new LeftOutOfAFilter("grade", "grade >= 'S'")],
            signedOut.LeftOut);
        Assert.Equal("level = S22 and (passed = false or grade >= 'S')", signedOut.Filter);
        Assert.Equal([chart], (await Ask("passed = true")).Charts);
        Assert.Equal(FilterMistakeKind.NoSuchValue, (await Ask("passed = false and songType = 'Remixx'",
            allowMistakes: true)).Mistake!.Kind);
    }

    [Fact]
    [Trait("Verifies", "PQL-015")]
    public async Task TheMixIsLaidOutOnceAndOnlyWhatsAskedAboutThePlayerIsRead()
    {
        Seed(AChart("Odin", 22));

        await Ask("level = S22", PlayerOne);
        await Ask("song = 'Odin'");

        Metrics.Verify(m => m.GetMetricsByChart(PiuCenterMetrics.Source, It.IsAny<CancellationToken>()), Times.Once);
        Assert.Equal(0, TimesEveryMixWasLaidOut);
        Scores.Verify(s => s.GetBestScores(It.IsAny<MixEnum>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()),
            Times.Never);
        Lists.VerifyNoOtherCalls();
        Pools.VerifyNoOtherCalls();

        await Ask("savedIn = 'To Do' or passed = true", PlayerOne);

        Lists.Verify(l => l.GetSavedChartsByUser(PlayerOne, It.IsAny<CancellationToken>()), Times.Once);
        Pools.VerifyNoOtherCalls();
    }

    [Fact]
    [Trait("Verifies", "PQL-017")]
    [Trait("Verifies", "PQL-019")]
    public async Task HelpGoesByTheSameFactsAndReadsNothingAboutAPlayerWhoIsNotThere()
    {
        var chart = AChart("Odin", 22);
        Seed(chart, AChart("Bee", 22));
        SeedBests(MixEnum.Phoenix2, PlayerOne, new RecordedPhoenixScore(chart.Id, 990_000, null, false, Morning));

        var signedOut = await Help("level = S22 and ", null);

        Assert.DoesNotContain(Offers(signedOut), offer => offer.Field == "passed");
        Scores.Verify(s => s.GetBestScores(It.IsAny<MixEnum>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()),
            Times.Never);
        Lists.VerifyNoOtherCalls();
        Pools.VerifyNoOtherCalls();

        var signedIn = await Help("level = S22 and passed = ", PlayerOne);

        Assert.Equal([("true", 1), ("false", 1)], Offers(signedIn).Select(offer => (offer.Main, offer.Count!.Value)));
        Assert.Equal([("true", 0), ("false", 2)], Offers(await Help("level = S22 and passed = ", PlayerTwo))
            .Select(offer => (offer.Main, offer.Count!.Value)));
    }

    [Fact]
    public async Task AnAnswerNobodyWantsAnyMoreStops()
    {
        Seed(AChart("Odin", 22));
        using var given = new CancellationTokenSource();
        await given.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => new GetPqlHelpHandler(Facts()).Handle(
            new GetPqlHelpQuery(MixEnum.Phoenix2, PlayerOne, "level = S22"), given.Token));
    }

    [Theory]
    [InlineData(9, 4)]
    [InlineData(13, 24)]
    [InlineData(23, 14)]
    [Trait("Verifies", "PQL-015")]
    public async Task TheFactsOfAMixAreKeptUntilTheNextDailyRecount(int hour, int hoursKept)
    {
        Clock.SetupGet(c => c.Now).Returns(new DateTimeOffset(2026, 12, 27, hour, 0, 0, TimeSpan.Zero));

        Assert.Equal(TimeSpan.FromHours(hoursKept), await TimeTheFactsAreKept());
    }

    [Fact]
    [Trait("Verifies", "PQL-015")]
    public async Task FactsLaidOutWhileTheRecountComesAreNotKeptForAnotherDay()
    {
        var recount = new DateTimeOffset(2026, 12, 27, 13, 0, 0, TimeSpan.Zero);
        Clock.SetupGet(c => c.Now).Returns(recount.AddSeconds(-1));
        Metrics.Setup(m => m.GetMetricsByChart(PiuCenterMetrics.Source, It.IsAny<CancellationToken>()))
            .Callback(() => Clock.SetupGet(c => c.Now).Returns(recount.AddSeconds(1)))
            .ReturnsAsync(new Dictionary<Guid, IReadOnlyList<ChartSkillMetric>>());

        Assert.Equal(TimeSpan.FromSeconds(1), await TimeTheFactsAreKept());
    }

    [Fact]
    [Trait("Verifies", "PQL-015")]
    public async Task AMixWhoseChartsChangedIsLaidOutAgainAndNoOther()
    {
        var (odin, onRise) = (AChart("Odin", 22), AChart("Odin", 22, MixEnum.Rise));
        var learned = odin with { NoteCount = 1234 };
        var catalog = Catalogs.Of(odin, onRise);
        SeedCatalog(catalog);
        Assert.Empty((await Ask("noteCount = 1234")).Charts!);
        Assert.Equal([onRise], (await Ask("noteCount = none", mix: MixEnum.Rise)).Charts);

        SeedCatalog(catalog.With(learned));
        Assert.Equal([learned], (await Ask("noteCount = 1234")).Charts);
        Assert.Equal([onRise], (await Ask("noteCount = none", mix: MixEnum.Rise)).Charts);

        Metrics.Verify(m => m.GetMetricsByChart(PiuCenterMetrics.Source, It.IsAny<CancellationToken>()),
            Times.Exactly(3));
    }

    [Fact]
    [Trait("Verifies", "PQL-015")]
    public async Task ADayPassesAtMidnightUtc()
    {
        var chart = AChart("Odin", 22);
        Seed(chart);
        SeedBests(MixEnum.Phoenix2, PlayerOne, new RecordedPhoenixScore(chart.Id, 990_000, null, false,
            new DateTimeOffset(2026, 12, 28, 8, 30, 0, TimeSpan.FromHours(9))));

        Clock.SetupGet(c => c.Now).Returns(new DateTimeOffset(2026, 12, 27, 23, 59, 0, TimeSpan.Zero));
        Assert.Equal([chart], (await Ask("recordedDays = 0", PlayerOne)).Charts);

        Clock.SetupGet(c => c.Now).Returns(new DateTimeOffset(2026, 12, 28, 0, 0, 0, TimeSpan.Zero));
        Assert.Equal([chart], (await Ask("recordedDays = 1", PlayerOne)).Charts);
    }

    private async Task<TimeSpan?> TimeTheFactsAreKept()
    {
        var entry = new Mock<ICacheEntry>();
        entry.SetupAllProperties();
        var cache = new Mock<IMemoryCache>();
        cache.Setup(c => c.CreateEntry(It.IsAny<object>())).Returns(() => Mock.Of<ICacheEntry>());
        cache.Setup(c => c.CreateEntry(PqlMixes.CacheKey(MixEnum.Phoenix2))).Returns(entry.Object);

        await Handler(cache.Object).Handle(new FindChartsQuery(MixEnum.Phoenix2, "", null), CancellationToken.None);

        return entry.Object.AbsoluteExpirationRelativeToNow;
    }

    private Task<PqlHelp> Help(string text, Guid? userId)
    {
        return new GetPqlHelpHandler(Facts()).Handle(new GetPqlHelpQuery(MixEnum.Phoenix2, userId, text, text.Length),
            CancellationToken.None);
    }

    private static IEnumerable<PqlHelpOffer> Offers(PqlHelp help)
    {
        return help.List!.Groups.SelectMany(group => group.Offers);
    }
}
