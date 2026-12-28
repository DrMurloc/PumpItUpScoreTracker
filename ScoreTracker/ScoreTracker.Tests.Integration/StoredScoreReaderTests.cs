using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Moq;
using ScoreTracker.Catalog.Infrastructure;
using ScoreTracker.CompositionRoot;
using ScoreTracker.Data.Persistence;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.ScoreLedger.Infrastructure;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Tests.Integration.Fixtures;
using ScoreTracker.Tests.Integration.TestData;

namespace ScoreTracker.Tests.Integration;

[Collection(IntegrationTestCollection.Name)]
[ExcludeFromCodeCoverage]
public sealed class StoredScoreReaderTests : IAsyncLifetime
{
    private const string Tool = "api:capture-tool";

    private static readonly DateTimeOffset ImportStarted = new(2026, 12, 4, 20, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Played = ImportStarted.AddHours(-3);
    private static readonly DateTimeOffset AsItWasSaved = ImportStarted.AddSeconds(40);
    private static readonly JudgementCounts Judged = new(900, 40, 5, 2, 3);

    private readonly SqlServerFixture _fixture;
    private readonly TestDataSeeder _seed;

    public StoredScoreReaderTests(SqlServerFixture fixture)
    {
        _fixture = fixture;
        _seed = new TestDataSeeder(_fixture.DbContextFactory);
    }

    public Task InitializeAsync() => _fixture.ResetAsync();
    public Task DisposeAsync() => Task.CompletedTask;

    private EFChartRepository Charts() => new(new MemoryCache(new MemoryCacheOptions()), _fixture.DbContextFactory);

    private EFStoredScoreReader Reader() => new(_fixture.DbContextFactory, Charts());

    private EFPhoenixRecordsRepository Records() =>
        new(_fixture.DbContextFactory, new MemoryCache(new MemoryCacheOptions()), Charts(),
            new EFXXChartAttemptRepository(_fixture.DbContextFactory, new MemoryCache(new MemoryCacheOptions())), Mock.Of<IMediator>(),
            Mock.Of<IPlayerStatsReader>(), new PeerScoreStore(_fixture.DbContextFactory));

    private async Task<Guid> OpenSession(Guid userId, string source, DateTimeOffset startedAt)
    {
        var id = Guid.NewGuid();
        await new EFScoreSessionRepository(_fixture.DbContextFactory).Open(id, userId, MixEnum.Phoenix, source, null,
            null, startedAt);
        return id;
    }

    private Task KeepRecord(ScoreJournalEntry entry) =>
        new EFScoreJournalRepository(_fixture.DbContextFactory).Append(entry, CancellationToken.None);

    private Task KeepPlays(params ScoreJournalEntry[] entries) =>
        new EFScoreJournalRepository(_fixture.DbContextFactory).AppendObservations(entries, CancellationToken.None);

    private static ScoreJournalEntry Pass(Guid userId, Guid chartId, DateTimeOffset at, string source,
        Guid? sessionId, JudgementCounts? judgements = null, MixEnum mix = MixEnum.Phoenix)
    {
        return new ScoreJournalEntry(at, source, userId, chartId, 950_000, PhoenixPlate.FairGame, false, mix,
            sessionId, judgements);
    }

    private static ScoreJournalEntry StageBreak(Guid userId, Guid chartId, DateTimeOffset at, Guid? sessionId)
    {
        return new ScoreJournalEntry(at, ScoreJournalEntry.OfficialImportSource, userId, chartId, null, null, true,
            MixEnum.Phoenix, sessionId, IsStageBroken: true);
    }

    [Fact]
    [Trait("Verifies", "NUMBERS-001")]
    public async Task AnImportsRowsAreToldApartByWhenItStarted()
    {
        var userId = await _seed.SeedUserAsync();
        var undatedCard = await _seed.SeedPhoenixChartAsync(18);
        var datedCard = await _seed.SeedPhoenixChartAsync(19);
        var recentPlay = await _seed.SeedPhoenixChartAsync(20);
        var stageBreak = await _seed.SeedPhoenixChartAsync(21);
        var session = await OpenSession(userId, ScoreJournalEntry.OfficialImportSource, ImportStarted);
        const string import = ScoreJournalEntry.OfficialImportSource;
        await KeepPlays(Pass(userId, recentPlay, Played, import, session, Judged),
            StageBreak(userId, stageBreak, Played.AddMinutes(4), session));
        await KeepRecord(Pass(userId, datedCard, Played.AddMinutes(8), import, session));
        await KeepRecord(Pass(userId, undatedCard, AsItWasSaved, import, session));

        var stored = await Reader().GetStoredScores(MixEnum.Phoenix, userId, CancellationToken.None);

        Assert.Equal(new[] { recentPlay, stageBreak, datedCard }, stored.Plays.Select(p => p.ChartId));
        Assert.Equal(Judged, stored.Plays[0].Judgements);
        Assert.True(stored.Plays[1].IsStageBroken);
        Assert.Equal(undatedCard, Assert.Single(stored.ChartsPassedOutsidePlays));
        Assert.Empty(stored.EarlierJudgedPlays);
    }

    [Fact]
    [Trait("Verifies", "NUMBERS-001")]
    public async Task ASongListAToolReadStandsBesideItsRealPlaysAndIsNone()
    {
        var userId = await _seed.SeedUserAsync();
        var played = await _seed.SeedPhoenixChartAsync(20);
        var listed = await _seed.SeedPhoenixChartAsync(21);
        var sitting = await OpenSession(userId, Tool, Played.AddMinutes(1));
        await KeepPlays(Pass(userId, played, Played, Tool, sitting, Judged),
            Pass(userId, played, Played.AddMinutes(4), Tool, sitting));
        await KeepPlays(Pass(userId, listed, Played, "api:watcher-songlist", sitting));

        var stored = await Reader().GetStoredScores(MixEnum.Phoenix, userId, CancellationToken.None);

        Assert.Equal(new[] { played, played }, stored.Plays.Select(p => p.ChartId));
        Assert.Equal(listed, Assert.Single(stored.ChartsPassedOutsidePlays));
    }

    [Fact]
    [Trait("Verifies", "NUMBERS-001")]
    [Trait("Verifies", "GHOST-002")]
    public async Task OnlyThePlayersOwnPlaysOnTheMixsOrdinaryChartsAreRead()
    {
        var userId = await _seed.SeedUserAsync();
        var somebodyElse = await _seed.SeedUserAsync();
        var chartId = await _seed.SeedPhoenixChartAsync(20);
        var ghost = await _seed.SeedGhostChartAsync(20);
        await _seed.AddToMixAsync(chartId, TestDataSeeder.Phoenix2MixId, 20);
        await KeepPlays(Pass(userId, chartId, Played, Tool, null, Judged),
            Pass(userId, ghost, Played.AddMinutes(4), Tool, null, Judged),
            Pass(userId, chartId, Played.AddMinutes(8), Tool, null, Judged, MixEnum.Phoenix2));
        await KeepPlays(Pass(somebodyElse, chartId, Played.AddMinutes(12), Tool, null, Judged));
        foreach (var held in new[] { chartId, ghost })
            await Records().UpdateBestAttempt(MixEnum.Phoenix, userId,
                new RecordedPhoenixScore(held, 950_000, PhoenixPlate.FairGame, false, Played));
        await Records().UpdateBestAttempt(MixEnum.Phoenix, userId,
            new RecordedPhoenixScore(chartId, 1_000_000, PhoenixPlate.PerfectGame, false, Played),
            SeasonId.From(2026, 4));

        var stored = await Reader().GetStoredScores(MixEnum.Phoenix, userId, CancellationToken.None);

        Assert.Equal(Played, Assert.Single(stored.Plays).OccurredAt);
        var record = Assert.Single(stored.Records);
        Assert.Equal((chartId, (PhoenixScore?)950_000, (PhoenixPlate?)PhoenixPlate.FairGame, false),
            (record.ChartId, record.Score, record.Plate, record.IsBroken));
    }

    [Fact]
    [Trait("Verifies", "NUMBERS-004")]
    public async Task APassFromBeforeJudgmentsWereKeptIsRememberedForTheChartsPlayedSince()
    {
        var userId = await _seed.SeedUserAsync();
        var passedLongAgo = await _seed.SeedPhoenixChartAsync(21);
        var brokenLongAgo = await _seed.SeedPhoenixChartAsync(22);
        var longAgo = new DateTimeOffset(2025, 3, 1, 12, 0, 0, TimeSpan.Zero);
        await KeepRecord(Pass(userId, passedLongAgo, longAgo, ScoreJournalEntry.BackfillSource, null));
        await KeepRecord(Pass(userId, brokenLongAgo, longAgo, ScoreJournalEntry.BackfillSource, null) with
        {
            IsBroken = true
        });
        await KeepPlays(Pass(userId, passedLongAgo, Played, Tool, null, Judged),
            Pass(userId, brokenLongAgo, Played.AddMinutes(4), Tool, null, Judged));

        var stored = await Reader().GetStoredScores(MixEnum.Phoenix, userId, CancellationToken.None);

        Assert.Equal(new[] { passedLongAgo, brokenLongAgo }, stored.Plays.Select(p => p.ChartId));
        Assert.Equal(passedLongAgo, Assert.Single(stored.ChartsPassedOutsidePlays));
    }

    [Fact]
    [Trait("Verifies", "NUMBERS-015")]
    public async Task TheBestScoreOfThePassesFromBeforeIsRememberedWithThem()
    {
        var userId = await _seed.SeedUserAsync();
        var scored = await _seed.SeedPhoenixChartAsync(21);
        var withNoScore = await _seed.SeedPhoenixChartAsync(22);
        var longAgo = new DateTimeOffset(2025, 3, 1, 12, 0, 0, TimeSpan.Zero);
        var old = Pass(userId, scored, longAgo, ScoreJournalEntry.BackfillSource, null);
        await KeepRecord(old with { Score = 870_000 });
        await KeepRecord(old with { Score = 910_000, OccurredAt = longAgo.AddDays(1) });
        await KeepRecord(old with { Score = 950_000, OccurredAt = longAgo.AddDays(2), IsBroken = true });
        await KeepRecord(old with { ChartId = withNoScore, Score = null });
        await KeepPlays(Pass(userId, scored, Played, Tool, null, Judged), Pass(userId, scored, Played.AddMinutes(4), Tool, null, Judged),
            Pass(userId, withNoScore, Played.AddMinutes(8), Tool, null, Judged));

        var stored = await Reader().GetStoredScores(MixEnum.Phoenix, userId, CancellationToken.None);

        Assert.Equal(new[] { new PassOutsidePlays(scored, 910_000), new PassOutsidePlays(withNoScore, null) },
            stored.PassesOutsidePlays);
    }

    private static readonly DateTimeOffset YearStarts = new(2026, 1, 1, 5, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset YearEnds = YearStarts.AddYears(1);
    private static readonly DateTimeOffset OnTheOfficialSite = new(2026, 7, 12, 21, 40, 0, TimeSpan.FromHours(9));

    private static async Task<IReadOnlyList<T>> All<T>(IAsyncEnumerable<T> rows)
    {
        var all = new List<T>();
        await foreach (var row in rows) all.Add(row);
        return all;
    }

    [Fact]
    [Trait("Verifies", "DECK-001")]
    [Trait("Verifies", "DECK-002")]
    public async Task EveryPlayOfAStretchOfTimeIsReadDatedOrNotOnTheMixesAskedFor()
    {
        var userId = await _seed.SeedUserAsync();
        var somebodyElse = await _seed.SeedUserAsync();
        var chartId = await _seed.SeedPhoenixChartAsync(20);
        var session = await OpenSession(userId, ScoreJournalEntry.OfficialImportSource, ImportStarted);
        var stopped = new StageBreakCause(true, PhoenixPlate.PerfectGame, null);
        var walkedOff = Pass(userId, chartId, OnTheOfficialSite, ScoreJournalEntry.OfficialImportSource, session,
            Judged) with
        {
            Score = null, Plate = null, IsBroken = true, IsStageBroken = true, IsBest = false, Cause = stopped
        };
        await KeepPlays(Pass(userId, chartId, YearStarts.AddTicks(-1), Tool, null),
            Pass(userId, chartId, YearStarts, Tool, null), walkedOff,
            Pass(userId, chartId, YearEnds.AddTicks(-1), ScoreJournalEntry.CsvSource, null, mix: MixEnum.Phoenix2),
            Pass(userId, chartId, YearEnds, Tool, null, mix: MixEnum.Phoenix2),
            Pass(userId, chartId, Played, Tool, null, mix: MixEnum.XX));
        await KeepPlays(Pass(somebodyElse, chartId, Played, Tool, null));
        var mixes = new[] { MixEnum.Phoenix, MixEnum.Phoenix2 };

        async Task<ScoreJournalEntry[]> PlaysOf(params Guid[] players) =>
            (await All(Reader().GetPlaysAndTheLastDatedOnesBefore(players, mixes, YearStarts, YearEnds, CancellationToken.None)))
            .Where(p => p.OccurredAt >= YearStarts).ToArray();
        var theirs = await PlaysOf(userId);

        Assert.Equal((4, 0), ((await PlaysOf(userId, somebodyElse)).Length, (await PlaysOf(Guid.NewGuid())).Length));
        Assert.Equal(new[] { YearStarts, OnTheOfficialSite, YearEnds.AddTicks(-1) },
            theirs.Select(p => p.OccurredAt).Order());
        Assert.Equal(walkedOff, theirs.Single(p => p.OccurredAt == OnTheOfficialSite));
        Assert.Equal(new[] { true, true, false }, theirs.OrderBy(p => p.OccurredAt).Select(p => p.HasADate));
        Assert.Equal(new Dictionary<Guid, int> { [userId] = 6, [somebodyElse] = 1 }, await Reader().CountPlays([userId, somebodyElse, Guid.NewGuid()]));
    }

    [Fact]
    [Trait("Verifies", "DECK-002")]
    [Trait("Verifies", "Y26OTHER-009")]
    public async Task RecordsAreReadOnEveryMixWithWhereTheyCameFromAndASeasonsAreNot()
    {
        var userId = await _seed.SeedUserAsync();
        var somebodyElse = await _seed.SeedUserAsync();
        var chartId = await _seed.SeedPhoenixChartAsync(20);
        await Record(userId, chartId, 950_000, mix: MixEnum.Phoenix2);
        await Record(userId, chartId, 990_000, mix: MixEnum.Phoenix2, season: SeasonId.From(2026, 4));
        await Record(userId, chartId, null, isBroken: true, mix: MixEnum.Phoenix);
        await Record(somebodyElse, chartId, 900_000, source: ScoreJournalEntry.SongListSource);
        await new EFXXChartAttemptRepository(_fixture.DbContextFactory, new MemoryCache(new MemoryCacheOptions())).SetBestAttempt(userId,
            await Charts().GetChart(MixEnum.Phoenix, chartId) with { Mix = MixEnum.XX },
            new XXChartAttempt(XXLetterGrade.S, false, 1_250_000, Played), Played);

        var records = await All(Reader().GetRecords([userId], CancellationToken.None));

        Assert.Equal(new[]
        {
            new KeptRecord(userId, MixEnum.XX, chartId, 1_250_000, null, false, Played),
            new KeptRecord(userId, MixEnum.Phoenix, chartId, null, null, true, Played),
            new KeptRecord(userId, MixEnum.Phoenix2, chartId, 950_000, null, false, Played)
        }, records.OrderBy(r => r.Mix));
        var ofBoth = await All(Reader().GetRecords([userId, somebodyElse], CancellationToken.None));
        Assert.Equal(4, ofBoth.Count);
        Assert.Equal(ScoreJournalEntry.SongListSource, ofBoth.Single(r => r.UserId == somebodyElse).Source);
    }

    [Fact]
    [Trait("Verifies", "DECK-002")]
    public async Task ThePassesFromBeforeAreAddedUpByChartForWhoHasPlayedTheMixSince()
    {
        var stillPlays = await _seed.SeedUserAsync();
        var stoppedPlaying = await _seed.SeedUserAsync();
        var scored = await _seed.SeedPhoenixChartAsync(21);
        var withNoScore = await _seed.SeedPhoenixChartAsync(22);
        var broken = await _seed.SeedPhoenixChartAsync(23);
        var before = YearStarts.AddMonths(-3);
        foreach (var userId in new[] { stillPlays, stoppedPlaying })
            await KeepPlays(Pass(userId, scored, before, ScoreJournalEntry.BackfillSource, null) with { Score = 870_000 },
                Pass(userId, scored, before.AddDays(1), ScoreJournalEntry.BackfillSource, null) with { Score = 910_000 },
                Pass(userId, withNoScore, before, ScoreJournalEntry.BackfillSource, null) with { Score = null },
                Pass(userId, broken, before, ScoreJournalEntry.BackfillSource, null) with { IsBroken = true });
        await KeepPlays(Pass(stillPlays, scored, YearStarts, Tool, null));

        var both = new[] { stillPlays, stoppedPlaying };
        var passes = await All(Reader().GetPassesBefore(both, MixEnum.Phoenix, YearStarts, CancellationToken.None));

        Assert.Equal(new[] { new EarlierPass(stillPlays, scored, 910_000), new EarlierPass(stillPlays, withNoScore, null) },
            passes.OrderByDescending(p => p.BestScore));
        Assert.Empty(await All(Reader().GetPassesBefore([stoppedPlaying], MixEnum.Phoenix, YearStarts, CancellationToken.None)));
        Assert.Empty(await All(Reader().GetPassesBefore(both, MixEnum.Phoenix2, YearStarts, CancellationToken.None)));
    }

    [Fact]
    [Trait("Verifies", "DECK-002")]
    public async Task TheLastPlayBeforeAMomentIsTheLastOneWithADate()
    {
        var userId = await _seed.SeedUserAsync();
        var onlyUndated = await _seed.SeedUserAsync();
        var chartId = await _seed.SeedPhoenixChartAsync(20);
        const string import = ScoreJournalEntry.OfficialImportSource;
        await KeepPlays(Pass(userId, chartId, OnTheOfficialSite.AddDays(-9), import, null, Judged),
            Pass(userId, chartId, OnTheOfficialSite, import, null, Judged),
            Pass(userId, chartId, Played.AddDays(-1), import, null),
            Pass(userId, chartId, Played, import, null, Judged) with { OccurredAt = Played.ToOffset(TimeSpan.FromHours(9)) });
        await KeepPlays(Pass(onlyUndated, chartId, OnTheOfficialSite, ScoreJournalEntry.ManualSource, null));

        var plays = await All(Reader().GetPlaysAndTheLastDatedOnesBefore([userId, onlyUndated], [MixEnum.Phoenix, MixEnum.Phoenix2], Played,
            YearEnds, CancellationToken.None));

        Assert.Equal([(userId, OnTheOfficialSite), (userId, Played)], plays.OrderBy(p => p.OccurredAt).Select(p => (p.UserId, p.OccurredAt)));
    }

    [Fact]
    public async Task OnlyAnOfficialImportOnTheMixIsAnOfficialImportRun()
    {
        var userId = await _seed.SeedUserAsync();
        var somebodyElse = await _seed.SeedUserAsync();
        await OpenSession(userId, ScoreJournalEntry.OfficialImportSource, ImportStarted);
        await OpenSession(userId, ScoreJournalEntry.CsvSource, ImportStarted.AddDays(1));
        await OpenSession(somebodyElse, ScoreJournalEntry.OfficialImportSource, ImportStarted.AddDays(2));

        var imports = await Reader().GetOfficialImports([userId, somebodyElse], MixEnum.Phoenix, CancellationToken.None);

        Assert.Equal(new[]
        {
            new OfficialImportRun(userId, ImportStarted), new OfficialImportRun(somebodyElse, ImportStarted.AddDays(2))
        }, imports.OrderBy(i => i.StartedAt));
        Assert.Single(await Reader().GetOfficialImports([userId], MixEnum.Phoenix, CancellationToken.None));
        Assert.Empty(await Reader().GetOfficialImports([userId, somebodyElse], MixEnum.Phoenix2, CancellationToken.None));
    }

    private async Task<Guid> RiseChart(bool isGhost = false)
    {
        var chartId = await _seed.SeedChartAsync(20);
        await _seed.AddToMixAsync(chartId, MixIds.For(MixEnum.Rise), 20, isGhost);
        return chartId;
    }

    private Task Record(Guid userId, Guid chartId, int? score, bool isBroken = false, MixEnum mix = MixEnum.Rise,
        SeasonId season = default, string? source = null)
    {
        return Records().UpdateBestAttempt(mix, userId,
            new RecordedPhoenixScore(chartId, score, null, isBroken, Played, Source: source), season);
    }

    private async Task<IReadOnlyDictionary<Guid, (int Firsts, int Played, int ThatCount)>> Firsts(MixEnum mix = MixEnum.Rise)
    {
        return (await Reader().GetChartFirsts(mix, CancellationToken.None))
            .ToDictionary(p => p.UserId, p => (p.Firsts, p.ChartsPlayed, p.ChartsThatCount));
    }

    [Fact]
    [Trait("Verifies", "BOARDS-015")]
    public async Task ATieCountsForEverybodyInItAndAChartTwoPlayersShareForNobody()
    {
        var sixteen = await _seed.SeedUserAsync();
        var seventeen = await _seed.SeedUserAsync();
        var eighteen = await _seed.SeedUserAsync();
        var shared = await RiseChart();
        var won = await RiseChart();
        var uncontested = await RiseChart();
        await Record(sixteen, shared, 998_120);
        await Record(seventeen, shared, 998_120);
        await Record(eighteen, shared, 998_119);
        await Record(sixteen, won, 951_000);
        await Record(seventeen, won, 950_999);
        await Record(eighteen, won, 700_000);
        await Record(eighteen, uncontested, 1_000_000);
        await Record(seventeen, uncontested, 940_000);

        Assert.Equal(new Dictionary<Guid, (int, int, int)>
            { [sixteen] = (2, 2, 2), [seventeen] = (1, 3, 2), [eighteen] = (0, 3, 2) }, await Firsts());
    }

    [Fact]
    [Trait("Verifies", "BOARDS-015")]
    public async Task ABrokenRecordIsAScoreOnTheChartAndIsNeverFirst()
    {
        var passed = await _seed.SeedUserAsync();
        var alsoPassed = await _seed.SeedUserAsync();
        var broke = await _seed.SeedUserAsync();
        var noScore = await _seed.SeedUserAsync();
        var chartId = await RiseChart();
        var nobodyPassed = await RiseChart();
        var twoScores = await RiseChart();
        await Record(passed, chartId, 910_000);
        await Record(alsoPassed, chartId, 905_000);
        await Record(broke, chartId, 990_000, isBroken: true);
        foreach (var player in new[] { passed, alsoPassed, broke }) await Record(player, nobodyPassed, 800_000, isBroken: true);
        await Record(passed, twoScores, 910_000);
        await Record(alsoPassed, twoScores, 905_000);
        await Record(noScore, twoScores, null);

        Assert.Equal(new Dictionary<Guid, (int, int, int)>
            { [passed] = (1, 3, 2), [alsoPassed] = (0, 3, 2), [broke] = (0, 2, 2) }, await Firsts());
    }

    [Fact]
    [Trait("Verifies", "BOARDS-015")]
    public async Task APrivatePlayerHasFirstsOfTheirOwnAndTakesNobodyElses()
    {
        var best = await _seed.SeedUserAsync();
        var second = await _seed.SeedUserAsync();
        var third = await _seed.SeedUserAsync();
        var hidden = await _seed.SeedUserAsync(isPublic: false);
        var beaten = await RiseChart();
        var tied = await RiseChart();
        var lost = await RiseChart();
        var needsTheirScoreToCount = await RiseChart();
        foreach (var (chartId, score) in new[] { (beaten, 960_000), (tied, 950_000), (lost, 940_000) })
        {
            await Record(best, chartId, 950_000);
            await Record(second, chartId, 900_000);
            await Record(third, chartId, 890_000);
            await Record(hidden, chartId, score);
        }

        await Record(best, needsTheirScoreToCount, 950_000);
        await Record(second, needsTheirScoreToCount, 900_000);
        await Record(hidden, needsTheirScoreToCount, 990_000);

        Assert.Equal(new Dictionary<Guid, (int, int, int)>
            { [best] = (3, 4, 3), [second] = (0, 4, 3), [third] = (0, 3, 3), [hidden] = (2, 4, 3) }, await Firsts());

        await SetPublic(hidden, true);
        Assert.Equal(new Dictionary<Guid, (int, int, int)>
            { [best] = (2, 4, 4), [second] = (0, 4, 4), [third] = (0, 3, 4), [hidden] = (3, 4, 4) }, await Firsts());

        await SetPublic(best, false);
        Assert.Equal(new Dictionary<Guid, (int, int, int)>
            { [best] = (2, 4, 3), [second] = (0, 4, 3), [third] = (0, 3, 3), [hidden] = (3, 4, 3) }, await Firsts());
    }

    [Fact]
    [Trait("Verifies", "BOARDS-015")]
    [Trait("Verifies", "GHOST-002")]
    public async Task GhostChartsSeasonsAndOtherMixesAreLeftOut()
    {
        var first = await _seed.SeedUserAsync();
        var second = await _seed.SeedUserAsync();
        var third = await _seed.SeedUserAsync();
        var chartId = await RiseChart();
        var ghost = await RiseChart(isGhost: true);
        await _seed.AddToMixAsync(chartId, TestDataSeeder.Phoenix2MixId, 20);
        foreach (var (player, score) in new[] { (first, 990_000), (second, 980_000), (third, 970_000) })
        {
            await Record(player, chartId, score);
            await Record(player, ghost, 1_960_000 - score);
            await Record(player, chartId, 1_960_000 - score, mix: MixEnum.Phoenix2);
            await Record(player, chartId, 1_960_000 - score, season: SeasonId.From(2026, 4));
        }

        Assert.Equal(new Dictionary<Guid, (int, int, int)>
            { [first] = (1, 1, 1), [second] = (0, 1, 1), [third] = (0, 1, 1) }, await Firsts());
        Assert.Empty(await Firsts(MixEnum.RiseArcade));
    }

    private async Task<(Guid, int, int)> BestPlaceOf(Guid userId)
    {
        return (await Reader().GetBestPlacements(MixEnum.Rise, CancellationToken.None))
            .Where(p => p.UserId == userId).Select(p => (p.ChartId, p.Place, p.Players)).SingleOrDefault();
    }

    [Fact]
    [Trait("Verifies", "NUMBERS-015")]
    public async Task TheBestPlacementIsAmongThePublicPlayersAndTheChartWithMoreOfThemWinsATie()
    {
        var player = await _seed.SeedUserAsync();
        var hidden = await _seed.SeedUserAsync();
        var others = new[] { await _seed.SeedUserAsync(), await _seed.SeedUserAsync(), await _seed.SeedUserAsync() };
        await SetPublic(hidden, false);
        var third = await RiseChart();
        var secondOfThree = await RiseChart();
        var secondOfFour = await RiseChart();
        await Record(player, third, 950_000);
        await Record(others[0], third, 960_000);
        await Record(others[1], third, 960_000);
        foreach (var chart in new[] { secondOfThree, secondOfFour })
        {
            await Record(player, chart, 980_000);
            await Record(others[0], chart, 990_000);
            await Record(others[1], chart, 980_000);
        }

        await Record(others[2], secondOfFour, 999_000, isBroken: true);
        await Record(hidden, secondOfFour, 1_000_000);

        Assert.Equal((secondOfFour, 2, 4), await BestPlaceOf(player));
        Assert.Equal((secondOfFour, 1, 5), await BestPlaceOf(hidden));
        Assert.Equal(default, await BestPlaceOf(others[2]));
    }

    [Fact]
    [Trait("Verifies", "NUMBERS-015")]
    public async Task AGhostChartASeasonAndAnotherMixGiveNoPlacement()
    {
        var player = await _seed.SeedUserAsync();
        var ghost = await RiseChart(isGhost: true);
        var chart = await RiseChart();
        await Record(player, ghost, 990_000);
        await Record(player, chart, 990_000, season: SeasonId.From(2026, 4));
        await Record(player, chart, 990_000, mix: MixEnum.RiseArcade);

        Assert.Equal(default, await BestPlaceOf(player));
    }

    [Fact]
    [Trait("Verifies", "NUMBERS-015")]
    public async Task HowManyPassedAChartCountsPublicPlayersPassesOnTheMixAllTime()
    {
        var players = new[] { await _seed.SeedUserAsync(), await _seed.SeedUserAsync(), await _seed.SeedUserAsync(), await _seed.SeedUserAsync() };
        await SetPublic(players[3], false);
        var chart = await _seed.SeedChartAsync(22);
        var onlyHidden = await _seed.SeedChartAsync(23);
        await Record(players[0], chart, 910_000, mix: MixEnum.Phoenix2);
        await Record(players[1], chart, null, mix: MixEnum.Phoenix2);
        await Record(players[2], chart, 890_000, isBroken: true, mix: MixEnum.Phoenix2);
        await Record(players[3], chart, 990_000, mix: MixEnum.Phoenix2);
        await Record(players[3], onlyHidden, 990_000, mix: MixEnum.Phoenix2);
        await Record(players[2], chart, 990_000, mix: MixEnum.Phoenix2, season: SeasonId.From(2026, 4));
        await Record(players[2], chart, 990_000, mix: MixEnum.Phoenix);

        var passes = await Reader().GetPublicPasses(MixEnum.Phoenix2, CancellationToken.None);

        Assert.Equal(2, passes[chart]);
        Assert.False(passes.ContainsKey(onlyHidden));
        Assert.True((await Reader().GetStoredScores(MixEnum.Phoenix2, players[0], CancellationToken.None)).AreRecordsPublic);
        Assert.False((await Reader().GetStoredScores(MixEnum.Phoenix2, players[3], CancellationToken.None)).AreRecordsPublic);
    }

    private async Task SetPublic(Guid userId, bool isPublic)
    {
        await using var database = await _fixture.DbContextFactory.CreateDbContextAsync();
        await database.User.Where(u => u.Id == userId)
            .ExecuteUpdateAsync(u => u.SetProperty(x => x.IsPublic, isPublic));
    }

    [Fact]
    [Trait("Verifies", "NUMBERS-009")]
    public async Task ThePlayersOfAMixAreThoseWithARecordOrAPlayThere()
    {
        var recorded = await _seed.SeedUserAsync();
        var played = await _seed.SeedUserAsync();
        var both = await _seed.SeedUserAsync();
        var elsewhere = await _seed.SeedUserAsync();
        await _seed.SeedUserAsync();
        var chartId = await _seed.SeedPhoenixChartAsync(20);
        await _seed.AddToMixAsync(chartId, TestDataSeeder.Phoenix2MixId, 20);
        foreach (var userId in new[] { recorded, both })
            await Records().UpdateBestAttempt(MixEnum.Phoenix, userId,
                new RecordedPhoenixScore(chartId, 950_000, PhoenixPlate.FairGame, false, Played));
        foreach (var userId in new[] { played, both })
            await KeepPlays(StageBreak(userId, chartId, Played, null));
        await KeepPlays(Pass(elsewhere, chartId, Played, Tool, null, Judged, MixEnum.Phoenix2));

        var players = await Reader().GetPlayers(MixEnum.Phoenix, CancellationToken.None);

        Assert.Equal(new[] { recorded, played, both }.Order(), players.Order());
    }

    [Fact]
    [Trait("Verifies", "NUMBERS-009")]
    public async Task TheReadsOfAWholeMixOutlastTheUsualTimeLimit()
    {
        var player = await _seed.SeedUserAsync();
        var chart = await _seed.SeedPhoenixChartAsync(20);
        await Record(player, chart, 950_000, mix: MixEnum.Phoenix);
        var reader = new EFStoredScoreReader(new OneSecondLimit(_fixture.ConnectionString), Charts());
        await using var writer = await _fixture.DbContextFactory.CreateDbContextAsync();
        await using var writing = await writer.Database.BeginTransactionAsync();
        await writer.Database.ExecuteSqlRawAsync("SELECT TOP (1) 1 FROM scores.PhoenixRecord WITH (TABLOCKX, HOLDLOCK)");

        var players = reader.GetPlayers(MixEnum.Phoenix, CancellationToken.None);
        var passes = reader.GetPublicPasses(MixEnum.Phoenix, CancellationToken.None);
        await Task.Delay(TimeSpan.FromSeconds(2));
        Assert.False(players.IsCompletedSuccessfully || passes.IsCompletedSuccessfully);
        await writing.RollbackAsync();

        Assert.Equal(player, Assert.Single(await players));
        Assert.Equal(1, (await passes)[chart]);
    }

    private sealed class OneSecondLimit(string connectionString) : IDbContextFactory<ChartAttemptDbContext>
    {
        public ChartAttemptDbContext CreateDbContext()
        {
            return new ChartAttemptDbContext(new DbContextOptionsBuilder<ChartAttemptDbContext>()
                .UseSqlServer(connectionString, sql => sql.CommandTimeout(1)).Options, VerticalModelContributions.All());
        }
    }
}
