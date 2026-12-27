using MassTransit;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.CompositionRoot;
using ScoreTracker.Data.Configuration;
using ScoreTracker.Data.Persistence;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.ScoreLedger.Contracts;
using ScoreTracker.ScoreLedger.Contracts.Commands;
using ScoreTracker.ScoreLedger.Contracts.Queries;
using ScoreTracker.ScoreLedger.Infrastructure;
using ScoreTracker.ScoreLedger.Infrastructure.Entities;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Tests.Integration.Fixtures;
using ScoreTracker.Tests.Integration.TestData;

namespace ScoreTracker.Tests.Integration;

[Collection(IntegrationTestCollection.Name)]
[ExcludeFromCodeCoverage]
public sealed class ScoreSessionUndoTests : IAsyncLifetime
{
    private const string Sitting = "api:watcher";
    private const PhoenixPlate Plate = PhoenixPlate.FairGame;

    private static readonly DateTimeOffset Start = new(2026, 9, 1, 12, 0, 0, TimeSpan.Zero);

    private readonly SqlServerFixture _fixture;
    private readonly TestDataSeeder _seed;
    private readonly ReadWatch _watch = new();
    private readonly Mock<ICurrentUserAccessor> _user = new();
    private readonly ServiceProvider _site;
    private readonly Dictionary<string, Guid> _charts = new();
    private readonly Dictionary<string, Guid> _sessions = new();
    private DateTimeOffset _now = Start;
    private Guid _me;

    public ScoreSessionUndoTests(SqlServerFixture fixture)
    {
        _fixture = fixture;
        _seed = new TestDataSeeder(fixture.DbContextFactory);
        var clock = new Mock<IDateTimeOffsetAccessor>();
        clock.SetupGet(c => c.Now).Returns(() => _now);
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddMemoryCache();
        services.AddMediatR(o => o.RegisterServicesFromAssemblies(VerticalAssemblies.All()));
        services.AddInfrastructure(new AzureBlobConfiguration(), new SqlConfiguration { ConnectionString = fixture.ConnectionString }, new SendGridConfiguration());
        services.ConfigureDbContext<ChartAttemptDbContext>(o => o.AddInterceptors(_watch));
        services.AddSingleton(clock.Object);
        services.AddSingleton(_user.Object);
        services.AddSingleton(Mock.Of<IBus>());
        services.AddSingleton(Mock.Of<IMessageScheduler>());
        _site = services.BuildServiceProvider();
    }

    private IMediator Mediator => _site.GetRequiredService<IMediator>();

    public async Task InitializeAsync()
    {
        await _fixture.ResetAsync();
        _me = await SignInAsANewPlayer();
    }

    public async Task DisposeAsync() => await _site.DisposeAsync();

    private async Task<Guid> SignInAsANewPlayer()
    {
        var player = await _seed.SeedUserAsync();
        _user.SetupGet(u => u.IsLoggedIn).Returns(true);
        _user.SetupGet(u => u.User).Returns(new User(player, Name.From($"u_{player:N}"), true, null, new Uri("https://example.invalid/avatar.png"), null));
        return player;
    }

    private async Task<Guid> Chart(string name)
    {
        if (_charts.TryGetValue(name, out var known)) return known;
        var chart = _charts[name] = await _seed.SeedPhoenixChartAsync(20);
        await _seed.AddToMixAsync(chart, TestDataSeeder.Phoenix2MixId, 20);
        return chart;
    }

    private async Task<RecordObservedPlaysCommand.ObservedPlay> Played(string play, int minute)
    {
        var words = play.Split(' ');
        var (chart, at) = (await Chart(words[0]), _now.AddHours(-2).AddMinutes(minute));
        return words[1] == "stagebreak"
            ? new RecordObservedPlaysCommand.ObservedPlay(chart, null, null, true, at, null, true)
            : new RecordObservedPlaysCommand.ObservedPlay(chart, int.Parse(words[1]), words.Contains("broken") ? null : Plate, words.Contains("broken"), at, null);
    }

    private async Task<RecordObservedPlaysCommand.ObservedPlay[]> Played(string[] plays)
    {
        var played = new List<RecordObservedPlaysCommand.ObservedPlay>();
        foreach (var play in plays) played.Add(await Played(play, played.Count));
        return played.ToArray();
    }

    private async Task Import(string name, MixEnum mix, params string[] plays)
    {
        _now = _now.AddDays(1);
        var session = _sessions[name] = await Mediator.Send(new BeginScoreSessionCommand(_me, mix, ScoreJournalEntry.OfficialImportSource, "NIGHTJAR"));
        var played = await Played(plays);
        foreach (var play in played.Where((p, i) => !p.IsBroken || plays[i].EndsWith("kept", StringComparison.Ordinal)))
            await Mediator.Send(new UpdatePhoenixBestAttemptCommand(play.ChartId, play.IsBroken, play.Score, play.Plate, KeepBestStats: true, Source: ScoreJournalEntry.OfficialImportSource,
                Mix: mix, SessionId: session, RecordedAt: play.PlayedAt, DeferAnnouncement: true));
        await Mediator.Send(new RecordObservedPlaysCommand(_me, mix, ScoreJournalEntry.OfficialImportSource, session, played));
    }

    private async Task Type(string name, MixEnum mix, string source, params string[] plays)
    {
        _now = _now.AddDays(1);
        foreach (var play in await Played(plays))
        {
            _now = _now.AddMinutes(1);
            await Mediator.Send(new UpdatePhoenixBestAttemptCommand(play.ChartId, play.IsBroken, play.Score, play.Plate, Source: source, Mix: mix));
        }

        _sessions[name] = await Newest();
    }

    private async Task Sit(string name, MixEnum mix, params string[] plays)
    {
        _now = _now.AddDays(1);
        await Mediator.Send(new RecordSittingPlaysCommand(_me, mix, Sitting, await Played(plays), RecordBrokenAsBest: true));
        _sessions[name] = await Newest();
    }

    private async Task<Guid> Newest() => (await Mediator.Send(new GetScoreSessionsQuery(_me)))[0].Id;

    private async Task RecordWithoutAPlay(string chart, int score, MixEnum mix)
    {
        await using var database = await _fixture.DbContextFactory.CreateDbContextAsync();
        database.Add(new PhoenixRecordEntity
        {
            ChartId = await Chart(chart), UserId = _me, MixId = MixIds.For(mix), Score = score, LetterGrade = "AAA", RecordedDate = Start.AddYears(-2), IsBroken = false
        });
        await database.SaveChangesAsync();
    }

    private async Task AYearOfEveryKindOfSession()
    {
        await RecordWithoutAPlay("before-the-history", 930_000, MixEnum.Phoenix2);
        await Import("first import", MixEnum.Phoenix2, "raised 910000", "climbed 900000", "broken-before 700000 broken", "corrected 990000", "steady 960000", "withdrawn 650000 broken");
        await Import("Phoenix import", MixEnum.Phoenix, "raised 970000", "climbed 940000", "phoenix-alone 955000");
        await Import("second import", MixEnum.Phoenix2, "raised 950000", "climbed 930000", "broken-before 820000", "new-here 905000", "steady 940000", "steady stagebreak",
            "before-the-history stagebreak", "only-broke stagebreak", "withdrawn 660000 broken kept");
        await Mediator.Send(new DeleteBrokenRecordsCommand(_me, new[] { MixEnum.Phoenix2 }));
        await Type("typed", MixEnum.Phoenix2, ScoreJournalEntry.ManualSource, "corrected 880000", "new-here 915000", "typed-alone 901000");
        await Type("upload", MixEnum.Phoenix2, ScoreJournalEntry.CsvSource, "climbed 925000", "uploaded-alone 890000");
        await Import("third import", MixEnum.Phoenix2, "raised 985000", "corrected 900000", "broken-before 810000");
        await Sit("sitting", MixEnum.Phoenix2, "climbed 980000", "sitting-alone 700000 broken", "raised 940000", "new-here stagebreak");
        await Import("Phoenix again", MixEnum.Phoenix, "raised 960000", "climbed 975000");
    }

    private async Task<IReadOnlyDictionary<(MixEnum Mix, Guid Chart), string>> Records(Guid player)
    {
        await using var database = await _fixture.DbContextFactory.CreateDbContextAsync();
        return (await database.Set<PhoenixRecordEntity>().AsNoTracking().Where(r => r.UserId == player).ToArrayAsync())
            .ToDictionary(r => (MixIds.ToEnum(r.MixId), r.ChartId), r => InWords(r.Score, PhoenixPlateHelperMethods.TryParse(r.Plate), r.IsBroken));
    }

    private static string InWords(int? score, PhoenixPlate? plate, bool isBroken) => $"{score} {plate}{(isBroken ? "broken" : "")}";

    private static string InWords(RecordedPhoenixScore record) => InWords((int?)record.Score, record.Plate, record.IsBroken);

    private Task<IReadOnlyList<ScoreSessionUndoChange>?> WhatItSays(Guid session) => Mediator.Send(new GetScoreSessionUndoChangesQuery(_me, session));

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    [Trait("Verifies", "UNDO-008")]
    [Trait("Verifies", "UNDO-010")]
    public async Task WhatTheWindowSaysOfEachChartIsWhatTheUndoDoesToIt(bool isNewestFirst)
    {
        await AYearOfEveryKindOfSession();
        var (me, seen) = (_me, new HashSet<ScoreAfterUndo>());

        foreach (var (name, session) in isNewestFirst ? _sessions.Reverse() : _sessions)
        {
            var mix = name.StartsWith("Phoenix", StringComparison.Ordinal) ? MixEnum.Phoenix : MixEnum.Phoenix2;
            var says = (await WhatItSays(session))!;
            var expected = (await Records(me)).ToDictionary();
            Assert.All(says, chart => Assert.Equal(expected.GetValueOrDefault((mix, chart.ChartId)), chart.Now == null ? null : InWords(chart.Now)));
            foreach (var chart in says)
                if (chart.After == ScoreAfterUndo.GoesAway) expected.Remove((mix, chart.ChartId));
                else if (chart.After == ScoreAfterUndo.GoesBack) expected[(mix, chart.ChartId)] = InWords(chart.Then!);
            seen.UnionWith(says.Select(chart => chart.After));

            var undone = await Mediator.Send(new UndoScoreSessionCommand(me, session));

            Assert.Equal(ScoreSessionUndoOutcome.Undone, undone.Outcome);
            Assert.Equal(expected.OrderBy(r => r.Key), (await Records(me)).OrderBy(r => r.Key));
        }

        Assert.Equal(isNewestFirst ? 2 : 3, seen.Count);
        Assert.Empty(await Records(me));
    }

    [Fact]
    [Trait("Verifies", "UNDO-008")]
    public async Task TheWindowNamesWhatGoesBackWhatGoesAwayAndWhatWasBeatenSince()
    {
        await AYearOfEveryKindOfSession();
        var names = _charts.ToDictionary(chart => chart.Value, chart => chart.Key);

        Assert.Equal(new[]
        {
            "before-the-history GoesAway 930000 > none", "broken-before GoesBack 820000 > 810000", "climbed Stays 980000 > 980000", "new-here Stays 915000 > 915000",
            "raised Stays 985000 > 985000", "withdrawn GoesBack none > 650000"
        }, await Named("second import"));
        Assert.Equal(new[]
        {
            "corrected GoesBack 900000 > 990000", "new-here GoesBack 915000 > 905000", "typed-alone GoesAway 901000 > none"
        }, await Named("typed"));

        async Task<string[]> Named(string session) => (await WhatItSays(_sessions[session]))!
            .Select(c => $"{names[c.ChartId]} {c.After} {(c.Now == null ? "none" : (int?)c.Now.Score)} > {(c.Then == null ? "none" : (int?)c.Then.Score)}").Order().ToArray();
    }

    [Fact]
    [Trait("Verifies", "UNDO-007")]
    public async Task ASecondUndoFromAnotherTabChangesNothingAndTheWindowHasNothingToShow()
    {
        await AYearOfEveryKindOfSession();
        await Mediator.Send(new UndoScoreSessionCommand(_me, _sessions["second import"]));
        var before = await Records(_me);

        Assert.Null(await WhatItSays(_sessions["second import"]));
        Assert.Equal(ScoreSessionUndoOutcome.NotFound, (await Mediator.Send(new UndoScoreSessionCommand(_me, _sessions["second import"]))).Outcome);

        Assert.Equal(before.OrderBy(r => r.Key), (await Records(_me)).OrderBy(r => r.Key));
    }

    [Fact]
    [Trait("Verifies", "UNDO-007")]
    public async Task AnotherPlayersSessionIsNeitherShownNorUndone()
    {
        await AYearOfEveryKindOfSession();
        var (owner, before) = (_me, await Records(_me));
        _me = await SignInAsANewPlayer();

        foreach (var session in _sessions.Values)
        {
            Assert.Null(await WhatItSays(session));
            Assert.Equal(ScoreSessionUndoOutcome.NotFound, (await Mediator.Send(new UndoScoreSessionCommand(_me, session))).Outcome);
        }

        Assert.Empty(await Mediator.Send(new GetScoreSessionsQuery(_me)));
        Assert.Equal(before.OrderBy(r => r.Key), (await Records(owner)).OrderBy(r => r.Key));
    }

    [Fact]
    [Trait("Verifies", "UNDO-007")]
    public async Task ASessionFromBeforeTheFloorIsRefusedByBothAlike()
    {
        _now = ScoreSessionRecord.UndoFloor.AddDays(-3);
        await Import("too old", MixEnum.Phoenix2, "raised 910000");
        var before = await Records(_me);

        Assert.Null(await WhatItSays(_sessions["too old"]));
        Assert.Equal(ScoreSessionUndoOutcome.TooOld, (await Mediator.Send(new UndoScoreSessionCommand(_me, _sessions["too old"]))).Outcome);
        Assert.Equal(before, await Records(_me));
    }

    [Fact]
    [Trait("Verifies", "ACCOUNT-022")]
    public async Task OpeningYourDataTakesFourStatementsUndoAnImportOneAndAPickFourHoweverManyChartsItHas()
    {
        await Import("small", MixEnum.Phoenix2, "raised 910000");
        await Import("large", MixEnum.Phoenix2, Enumerable.Range(0, 66).Select(i => $"chart-{i} {900_000 + i}").ToArray());

        Assert.Equal(4, await StatementsOf(new GetMixesWithScoresQuery(_me)) + await StatementsOf(new GetScoreSessionsQuery(_me)));
        Assert.Equal(1, await StatementsOf(new GetScoreSessionsQuery(_me)));
        Assert.Equal(4, await StatementsOf(new GetScoreSessionUndoChangesQuery(_me, _sessions["small"])));
        Assert.Equal(4, await StatementsOf(new GetScoreSessionUndoChangesQuery(_me, _sessions["large"])));
        await Mediator.Send(new GetChartsQuery(MixEnum.Phoenix2, IncludeGhosts: true));
        Assert.Equal(0, await StatementsOf(new GetChartsQuery(MixEnum.Phoenix2, IncludeGhosts: true)));
    }

    private async Task<int> StatementsOf<T>(IRequest<T> query)
    {
        _site.GetRequiredService<IMemoryCache>().Remove(EFPhoenixRecordsRepository.ScoreCache(_me, MixEnum.Phoenix2, SeasonId.AllTime));
        _watch.Reads.Clear();
        await Mediator.Send(query);
        return _watch.Reads.Count;
    }
}
