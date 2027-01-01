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

public sealed class FindChartsHandlerTests
{
    private static readonly Guid PlayerOne = Guid.NewGuid();
    private static readonly Guid PlayerTwo = Guid.NewGuid();
    private static readonly DateTimeOffset Morning = new(2026, 12, 27, 9, 0, 0, TimeSpan.Zero);

    private readonly MemoryCache _cache = new(new MemoryCacheOptions());
    private readonly Mock<IChartRepository> _charts = new();
    private readonly Mock<IDateTimeOffsetAccessor> _clock = FakeDateTime.At(Morning);
    private readonly Mock<IChartListRepository> _lists = new();
    private readonly Mock<IChartSkillMetricRepository> _metrics = new();
    private readonly Mock<IPumbilityPoolReader> _pools = new();
    private readonly Mock<IChartDifficultyRatingRepository> _ratings = new();
    private readonly Mock<IScoreReader> _scores = new();
    private readonly Mock<IChartScoringLevelRepository> _scoringLevels = new();
    private readonly Mock<ITierListRepository> _tierLists = new();
    private readonly Mock<IMixVersionRepository> _versions = new();

    public FindChartsHandlerTests()
    {
        _charts.Setup(c => c.GetCharts(It.IsAny<MixEnum>(), null, null, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);
        _charts.Setup(c => c.GetCatalog(It.IsAny<CancellationToken>())).ReturnsAsync(Catalogs.Of());
        _versions.Setup(v => v.GetVersions(It.IsAny<MixEnum>(), It.IsAny<CancellationToken>())).ReturnsAsync([]);
        _metrics.Setup(m => m.GetMetricsByChart(PiuCenterMetrics.Source, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, IReadOnlyList<ChartSkillMetric>>());
        _tierLists.Setup(t => t.GetAllEntries(It.IsAny<MixEnum>(), It.IsAny<Name>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);
        _scoringLevels.Setup(s => s.GetScoringLevels(It.IsAny<MixEnum>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, double>());
        _ratings.Setup(r => r.GetAllChartRatedDifficulties(It.IsAny<MixEnum>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);
        _scores.Setup(s => s.GetBestScores(It.IsAny<MixEnum>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);
        _scores.Setup(s => s.GetLegacyBests(It.IsAny<MixEnum>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, XXChartAttempt>());
        _lists.Setup(l => l.GetSavedChartsByUser(It.IsAny<Guid>(), It.IsAny<CancellationToken>())).ReturnsAsync([]);
        _pools.Setup(p => p.GetChartsInPool(It.IsAny<MixEnum>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new HashSet<Guid>());
    }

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
        Seed(MixEnum.Phoenix2, goodNight, AChart("Odin", 23));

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
        Seed(MixEnum.Phoenix2, AChart("Good Night", 20));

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
        Seed(mix, known, unknown);
        _versions.Setup(v => v.GetVersions(mix, It.IsAny<CancellationToken>())).ReturnsAsync([
            new VersionStamp(mix, "1.00.0", null, 10),
            new VersionStamp(mix, "1.01.0", null, 20)
        ]);
        _metrics.Setup(m => m.GetMetricsByChart(PiuCenterMetrics.Source, It.IsAny<CancellationToken>()))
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
        _charts.Verify(c => c.GetChartsWithGhosts(It.IsAny<MixEnum>(), It.IsAny<DifficultyLevel?>(),
            It.IsAny<ChartType?>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "PQL-002")]
    [Trait("Verifies", "PQL-004")]
    public async Task ALevelIsReadByTheSideOfItsTypeAndACoOpsByItsPlayers()
    {
        var halfDouble = AChart("Odin", 12, MixEnum.Rise, chart => chart.WithType(ChartType.HalfDouble));
        var coOp = AChart("Odin", 18, MixEnum.XX, chart => chart.WithType(ChartType.CoOp).WithPlayerCount(3));
        Seed(MixEnum.Rise, halfDouble, AChart("Odin", 12, MixEnum.Rise));
        Seed(MixEnum.XX, coOp, AChart("Odin", 18, MixEnum.XX));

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
        Seed(mix, known, unrecorded, missing);
        SeedTiers(mix, "Pass Count", (known, TierListCategory.VeryHard), (unrecorded, TierListCategory.Unrecorded));
        SeedTiers(mix, "Scores", (known, TierListCategory.Overrated), (unrecorded, TierListCategory.Unrecorded));
        SeedTiers(mix == MixEnum.Phoenix ? MixEnum.Phoenix2 : MixEnum.Phoenix, "Pass Count",
            (missing, TierListCategory.Hard));
        _scoringLevels.Setup(s => s.GetScoringLevels(mix, It.IsAny<CancellationToken>()))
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
        Seed(MixEnum.XX, chart);
        SeedTiers(MixEnum.XX, "Pass Count", (chart, TierListCategory.Hard));
        SeedTiers(MixEnum.XX, "Difficulty", (chart, TierListCategory.Hard));
        _scoringLevels.Setup(s => s.GetScoringLevels(MixEnum.XX, It.IsAny<CancellationToken>()))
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
        Seed(MixEnum.XX, voted, unrated);
        _ratings.Setup(r => r.GetAllChartRatedDifficulties(MixEnum.XX, It.IsAny<CancellationToken>()))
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
        Seed(mix, passed, noScore, broken, unplayed);
        SeedBests(mix, PlayerOne,
            new RecordedPhoenixScore(passed.Id, 995_000, PhoenixPlate.UltimateGame, false, Morning.AddHours(-9)),
            new RecordedPhoenixScore(noScore.Id, null, null, false, Morning.AddDays(-30)),
            new RecordedPhoenixScore(broken.Id, 912_000, PhoenixPlate.RoughGame, true, Morning.AddHours(-9.01)));
        _lists.Setup(l => l.GetSavedChartsByUser(PlayerOne, It.IsAny<CancellationToken>())).ReturnsAsync([
            new SavedChartRecord(ChartListType.ToDo, unplayed.Id),
            new SavedChartRecord(ChartListType.Favorite, unplayed.Id),
            new SavedChartRecord(ChartListType.Favorite, passed.Id)
        ]);
        _pools.Setup(p => p.GetChartsInPool(mix, PlayerOne, It.IsAny<CancellationToken>()))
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
        Seed(MixEnum.XX, passed, broken, unplayed);
        _scores.Setup(s => s.GetLegacyBests(MixEnum.XX, PlayerOne, It.IsAny<CancellationToken>())).ReturnsAsync(
            new Dictionary<Guid, XXChartAttempt>
            {
                [passed.Id] = new(XXLetterGrade.SS, false, 12_345_678, Morning.AddDays(-2)),
                [broken.Id] = new(XXLetterGrade.A, true, null, Morning)
            });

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
    public async Task AFilterAsksAboutWhoeverAsksIt()
    {
        var chart = AChart("Odin", 22);
        Seed(MixEnum.Phoenix2, chart);
        SeedBests(MixEnum.Phoenix2, PlayerOne, new RecordedPhoenixScore(chart.Id, 990_000, null, false, Morning));

        Assert.Empty((await Ask("level = S22 and passed = false", PlayerOne)).Charts!);
        Assert.Equal([chart], (await Ask("level = S22 and passed = false", PlayerTwo)).Charts);
        Assert.Equal(FilterMistakeKind.AsksAboutAPlayer,
            (await Ask("level = S22 and passed = false", allowMistakes: true)).Mistake!.Kind);
    }

    [Fact]
    [Trait("Verifies", "PQL-015")]
    public async Task TheMixIsLaidOutOnceAndOnlyWhatsAskedAboutThePlayerIsRead()
    {
        Seed(MixEnum.Phoenix2, AChart("Odin", 22));

        await Ask("level = S22", PlayerOne);
        await Ask("song = 'Odin'");

        _charts.Verify(c => c.GetCharts(MixEnum.Phoenix2, null, null, null, It.IsAny<CancellationToken>()), Times.Once);
        _versions.Verify(v => v.GetVersions(MixEnum.Phoenix2, It.IsAny<CancellationToken>()), Times.Once);
        _scores.Verify(s => s.GetBestScores(It.IsAny<MixEnum>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()),
            Times.Never);
        _lists.VerifyNoOtherCalls();
        _pools.VerifyNoOtherCalls();

        await Ask("savedIn = 'To Do' or passed = true", PlayerOne);

        _lists.Verify(l => l.GetSavedChartsByUser(PlayerOne, It.IsAny<CancellationToken>()), Times.Once);
        _pools.VerifyNoOtherCalls();
    }

    [Fact]
    [Trait("Verifies", "PQL-017")]
    [Trait("Verifies", "PQL-019")]
    public async Task HelpGoesByTheSameFactsAndReadsNothingAboutAPlayerWhoIsNotThere()
    {
        var chart = AChart("Odin", 22);
        Seed(MixEnum.Phoenix2, chart, AChart("Bee", 22));
        SeedBests(MixEnum.Phoenix2, PlayerOne, new RecordedPhoenixScore(chart.Id, 990_000, null, false, Morning));

        var signedOut = await Help("level = S22 and ", null);

        Assert.DoesNotContain(Offers(signedOut), offer => offer.Field == "passed");
        _scores.Verify(s => s.GetBestScores(It.IsAny<MixEnum>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()),
            Times.Never);
        _lists.VerifyNoOtherCalls();
        _pools.VerifyNoOtherCalls();

        var signedIn = await Help("level = S22 and passed = ", PlayerOne);

        Assert.Equal([("true", 1), ("false", 1)], Offers(signedIn).Select(offer => (offer.Main, offer.Count!.Value)));
        Assert.Equal([("true", 0), ("false", 2)], Offers(await Help("level = S22 and passed = ", PlayerTwo))
            .Select(offer => (offer.Main, offer.Count!.Value)));
    }

    [Fact]
    public async Task AnAnswerNobodyWantsAnyMoreStops()
    {
        Seed(MixEnum.Phoenix2, AChart("Odin", 22));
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
        _clock.SetupGet(c => c.Now).Returns(new DateTimeOffset(2026, 12, 27, hour, 0, 0, TimeSpan.Zero));

        Assert.Equal(TimeSpan.FromHours(hoursKept), await TimeTheFactsAreKept());
    }

    [Fact]
    [Trait("Verifies", "PQL-015")]
    public async Task FactsLaidOutWhileTheRecountComesAreNotKeptForAnotherDay()
    {
        var recount = new DateTimeOffset(2026, 12, 27, 13, 0, 0, TimeSpan.Zero);
        _clock.SetupGet(c => c.Now).Returns(recount.AddSeconds(-1));
        _charts.Setup(c => c.GetCharts(MixEnum.Phoenix2, null, null, null, It.IsAny<CancellationToken>()))
            .Callback(() => _clock.SetupGet(c => c.Now).Returns(recount.AddSeconds(1))).ReturnsAsync([]);

        Assert.Equal(TimeSpan.FromSeconds(1), await TimeTheFactsAreKept());
    }

    [Fact]
    [Trait("Verifies", "PQL-015")]
    public async Task AMixWhoseChartsChangedIsLaidOutAgainAndNoOther()
    {
        var (odin, onRise) = (AChart("Odin", 22), AChart("Odin", 22, MixEnum.Rise));
        var learned = odin with { NoteCount = 1234 };
        var catalog = Catalogs.Of(odin, onRise);
        Seed(MixEnum.Rise, onRise);
        Seed(MixEnum.Phoenix2, odin);
        _charts.Setup(c => c.GetCatalog(It.IsAny<CancellationToken>())).ReturnsAsync(catalog);
        Assert.Empty((await Ask("noteCount = 1234")).Charts!);
        Assert.Equal([onRise], (await Ask("noteCount = none", mix: MixEnum.Rise)).Charts);

        Seed(MixEnum.Phoenix2, learned);
        _charts.Setup(c => c.GetCatalog(It.IsAny<CancellationToken>())).ReturnsAsync(catalog.With(learned));
        Assert.Equal([learned], (await Ask("noteCount = 1234")).Charts);
        Assert.Equal([onRise], (await Ask("noteCount = none", mix: MixEnum.Rise)).Charts);

        _charts.Verify(c => c.GetCharts(MixEnum.Phoenix2, null, null, null, It.IsAny<CancellationToken>()), Times.Exactly(2));
        _charts.Verify(c => c.GetCharts(MixEnum.Rise, null, null, null, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    [Trait("Verifies", "PQL-015")]
    public async Task ADayPassesAtMidnightUtc()
    {
        var chart = AChart("Odin", 22);
        Seed(MixEnum.Phoenix2, chart);
        SeedBests(MixEnum.Phoenix2, PlayerOne, new RecordedPhoenixScore(chart.Id, 990_000, null, false,
            new DateTimeOffset(2026, 12, 28, 8, 30, 0, TimeSpan.FromHours(9))));

        _clock.SetupGet(c => c.Now).Returns(new DateTimeOffset(2026, 12, 27, 23, 59, 0, TimeSpan.Zero));
        Assert.Equal([chart], (await Ask("recordedDays = 0", PlayerOne)).Charts);

        _clock.SetupGet(c => c.Now).Returns(new DateTimeOffset(2026, 12, 28, 0, 0, 0, TimeSpan.Zero));
        Assert.Equal([chart], (await Ask("recordedDays = 1", PlayerOne)).Charts);
    }

    private async Task<TimeSpan?> TimeTheFactsAreKept()
    {
        var entry = new Mock<ICacheEntry>();
        entry.SetupAllProperties();
        var cache = new Mock<IMemoryCache>();
        cache.Setup(c => c.CreateEntry(It.IsAny<object>())).Returns(() => Mock.Of<ICacheEntry>());
        cache.Setup(c => c.CreateEntry(PqlMix.CacheKey(MixEnum.Phoenix2))).Returns(entry.Object);

        await Handler(cache.Object).Handle(new FindChartsQuery(MixEnum.Phoenix2, "", null), CancellationToken.None);

        return entry.Object.AbsoluteExpirationRelativeToNow;
    }

    private PqlFactReader Facts(IMemoryCache? cache = null)
    {
        var kept = cache ?? _cache;
        return new PqlFactReader(_charts.Object, _versions.Object,
            new ChartFactReader(_metrics.Object, _tierLists.Object, _scoringLevels.Object, _ratings.Object,
                _scores.Object, kept, _clock.Object), _lists.Object, _pools.Object, kept, _clock.Object);
    }

    private FindChartsHandler Handler(IMemoryCache? cache = null)
    {
        return new FindChartsHandler(Facts(cache));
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

    private async Task<FoundCharts> Ask(string filter, Guid? userId = null, MixEnum mix = MixEnum.Phoenix2,
        bool allowMistakes = false)
    {
        var found = await Handler().Handle(new FindChartsQuery(mix, filter, userId), CancellationToken.None);
        if (!allowMistakes) Assert.Null(found.Mistake);
        return found;
    }

    private void Seed(MixEnum mix, params Chart[] charts)
    {
        _charts.Setup(c => c.GetCharts(mix, null, null, null, It.IsAny<CancellationToken>())).ReturnsAsync(charts);
    }

    private void SeedTiers(MixEnum mix, string list, params (Chart Chart, TierListCategory Tier)[] tiers)
    {
        _tierLists.Setup(t => t.GetAllEntries(mix, It.Is<Name>(name => name == list), It.IsAny<CancellationToken>()))
            .ReturnsAsync(tiers.Select((tier, i) => new SongTierListEntry(list, tier.Chart.Id, tier.Tier, i)).ToArray());
    }

    private void SeedBests(MixEnum mix, Guid userId, params RecordedPhoenixScore[] bests)
    {
        _scores.Setup(s => s.GetBestScores(mix, userId, It.IsAny<CancellationToken>())).ReturnsAsync(bests);
    }

    private static Chart AChart(string song, int level, MixEnum mix = MixEnum.Phoenix2,
        Func<ChartBuilder, ChartBuilder>? more = null)
    {
        var chart = new ChartBuilder().WithMix(mix).WithOriginalMix(mix).WithSongName(song).WithLevel(level);
        return (more?.Invoke(chart) ?? chart).Build();
    }
}
