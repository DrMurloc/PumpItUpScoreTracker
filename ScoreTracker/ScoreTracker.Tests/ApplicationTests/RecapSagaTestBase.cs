using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MassTransit;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using ScoreTracker.Domain.Events;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Recaps.Application;
using ScoreTracker.Recaps.Contracts;
using ScoreTracker.Recaps.Contracts.Messages;
using ScoreTracker.Recaps.Domain;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Tests.TestData;
using ScoreTracker.Tests.TestHelpers;

namespace ScoreTracker.Tests.ApplicationTests;

public abstract class RecapSagaTestBase
{
    protected static readonly DateTimeOffset December = new(2026, 12, 14, 11, 45, 0, TimeSpan.Zero);
    protected static readonly DateTimeOffset Closed = new(2027, 2, 1, 12, 0, 0, TimeSpan.Zero);
    protected static readonly DateTimeOffset Played = new(2026, 10, 3, 21, 15, 0, TimeSpan.FromHours(9));
    protected static readonly Guid PlayerOne = Guid.NewGuid();
    protected static readonly Guid PlayerTwo = Guid.NewGuid();

    private protected readonly Mock<IDateTimeOffsetAccessor> _clock = FakeDateTime.At(December);
    private protected readonly Mock<IStoredScoreReader> _scores = new();
    private protected readonly Mock<IChartRepository> _charts = new();
    private protected readonly Mock<IRecapRepository> _recaps = new();
    private protected readonly Mock<IAccountPurgeRepository> _purge = new();
    private protected readonly List<ScoreJournalEntry> _plays = new();
    private protected readonly List<KeptRecord> _records = new();
    private protected readonly Dictionary<Guid, (DateTimeOffset At, Recap Recap)> _saved = new();
    private protected readonly RecapGate _gate = new();
    private protected readonly PurgedAccounts _purged = new();
    private protected readonly HashSet<Guid> _removed = new();
    private protected readonly Dictionary<Guid, Name?> _countries = new();
    private protected readonly Mock<ITitleRepository> _titles = new();
    private protected readonly List<TitleAchievedRecord> _titlesHeld = new();
    private protected readonly Mock<IChartSkillReader> _skills = new();
    private protected readonly Mock<IPlayerHistoryRepository> _ratingHistory = new();
    private protected readonly BusyPlayers _busyPlayers = new();
    private protected readonly Mock<IMessageScheduler> _scheduler = new();
    private protected readonly Mock<IOfficialPlacementReader> _boards = new();
    private protected readonly List<PlayerMadeCommunity> _communities = new();
    private protected readonly Dictionary<Guid, DateTimeOffset> _firstSeen = new();
    private protected readonly List<OfficialImportRun> _imports = new();
    private protected readonly List<WeekOnBoards> _weeksOnBoards = new();
    private protected readonly List<TitleAchievedRecord> _titlesOnPhoenix = new();
    private protected RecapSaga _saga;

    protected int _runsAskedFor;
    protected Chart _chart = new ChartBuilder().WithLevel(21).Build();
    protected decimal _brackets;
    protected RecapShared? _shared;

    protected RecapSagaTestBase()
    {
        _charts.Setup(c => c.GetCharts(It.IsAny<MixEnum>(), It.IsAny<DifficultyLevel?>(), It.IsAny<ChartType?>(),
                It.IsAny<IEnumerable<Guid>?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => new[] { _chart });
        _scores.Setup(s => s.GetPlays(RecapEditions.Year2026.Mixes, RecapEditions.Year2026.From,
                RecapEditions.Year2026.FinalFrom, It.IsAny<Guid?>(), It.IsAny<CancellationToken>()))
            .Returns((IReadOnlyCollection<MixEnum> _, DateTimeOffset _, DateTimeOffset _, Guid? userId, CancellationToken _) =>
                Streamed(_plays.Where(play => userId == null || play.UserId == userId)));
        _scores.Setup(s => s.GetRecords(It.IsAny<Guid?>(), It.IsAny<CancellationToken>()))
            .Returns((Guid? userId, CancellationToken _) =>
                Streamed(_records.Where(record => userId == null || record.UserId == userId)));
        _scores.Setup(s => s.GetPassesBefore(MixEnum.Phoenix, RecapEditions.Year2026.From, It.IsAny<Guid?>(),
                It.IsAny<CancellationToken>()))
            .Returns(() => Streamed(Array.Empty<EarlierPass>()));
        _scores.Setup(s => s.GetLastDatedPlaysBefore(It.IsAny<MixEnum>(), It.IsAny<DateTimeOffset>(), It.IsAny<Guid?>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<ScoreJournalEntry>());
        _scores.Setup(s => s.GetOfficialImports(It.IsAny<MixEnum>(), It.IsAny<Guid?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((MixEnum _, Guid? userId, CancellationToken _) => _imports.Where(import => userId == null || import.UserId == userId).ToArray());
        _recaps.Setup(r => r.Save("2026", It.IsAny<DateTimeOffset>(), It.IsAny<IReadOnlyCollection<Recap>>(),
                It.IsAny<CancellationToken>()))
            .Callback<string, DateTimeOffset, IReadOnlyCollection<Recap>, CancellationToken>((_, at, recaps, _) =>
            {
                foreach (var recap in recaps) _saved[recap.UserId] = (at, recap);
            })
            .Returns(Task.CompletedTask);
        _recaps.Setup(r => r.SaveShared("2026", It.IsAny<DateTimeOffset>(), It.IsAny<RecapShared>(), It.IsAny<CancellationToken>()))
            .Callback<string, DateTimeOffset, RecapShared, CancellationToken>((_, _, shared, _) => _shared = shared)
            .Returns(Task.CompletedTask);

        _recaps.Setup(r => r.GetSummaries("2026", It.IsAny<IReadOnlyCollection<Guid>?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((string _, IReadOnlyCollection<Guid>? players, CancellationToken _) => _saved
                .Where(saved => players == null || players.Contains(saved.Key))
                .ToDictionary(saved => saved.Key, saved => saved.Value.Recap.Summary));

        _saga = AfterAStart();
        GivenAPass(PlayerOne);
        GivenAPass(PlayerTwo);
    }

    private protected RecapSaga AfterAStart(ILogger<RecapSaga>? log = null)
    {
        return new RecapSaga(Reader(), new RecapMaker(NullLogger<RecapMaker>.Instance), _recaps.Object, _gate,
            new RecapRuns(_clock.Object), new KeptMornings(_recaps.Object), _busyPlayers, _purged, _scheduler.Object,
            _clock.Object, log ?? NullLogger<RecapSaga>.Instance);
    }

    private protected EverybodyReader Reader()
    {
        _boards.Setup(b => b.GetAccountPlacements(It.IsAny<MixEnum>(), RecapEditions.Year2026.From,
                RecapEditions.Year2026.Until, 100, It.IsAny<Guid?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<AccountPlacement>());
        _boards.Setup(b => b.GetAccountsOnChartBoards(MixEnum.Phoenix2, RecapEditions.Year2026.From, RecapEditions.Year2026.Until, It.IsAny<Guid?>(),
            It.IsAny<CancellationToken>())).ReturnsAsync(Array.Empty<AccountOnBoard>());
        _boards.Setup(b => b.GetWeeksOnBoards(MixEnum.Phoenix2, It.IsAny<IReadOnlyCollection<Guid>>(), RecapEditions.Year2026.FinalFrom,
            It.IsAny<CancellationToken>())).ReturnsAsync((MixEnum _, IReadOnlyCollection<Guid> players, DateTimeOffset _, CancellationToken _) =>
            _weeksOnBoards.Where(week => players.Contains(week.UserId)).ToArray());
        _boards.Setup(b => b.GetAveragePopularity(MixEnum.Phoenix2, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, double>());
        var challenges = new Mock<IChallengeEntryReader>();
        challenges.Setup(c => c.GetDailyEntries(MixEnum.Phoenix2, It.IsAny<IReadOnlyCollection<Guid>>(),
            It.IsAny<CancellationToken>())).ReturnsAsync(Array.Empty<DayEntry>());
        challenges.Setup(c => c.GetWeeklyCharts(MixEnum.Phoenix2, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<WeeklyBoardChart>());
        var communities = new Mock<ICommunityReader>();
        communities.Setup(c => c.GetPlayerMadeCommunities(It.IsAny<Guid?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Guid? userId, CancellationToken _) => _communities
                .Where(community => userId is not { } member || community.Members.Contains(member)).ToArray());
        var hardmode = new Mock<IHardmodeChartReader>();
        hardmode.Setup(h => h.GetQualifyingCharts(MixEnum.Phoenix2, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<HardmodeChartEntry>());
        var ratings = new Mock<IPlayerStatsReader>();
        ratings.Setup(r => r.GetStats(MixEnum.Phoenix2, It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<PlayerStatsRecord>());
        _ratingHistory.Setup(r => r.GetFirstSeen(It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => _firstSeen);
        _ratingHistory.Setup(r => r.GetHistory(MixEnum.Phoenix, It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<PlayerRatingRecord>());
        var users = new Mock<IUserReader>();
        users.Setup(u => u.GetUsers(It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((IEnumerable<Guid> ids, CancellationToken _) => ids.Where(id => !_removed.Contains(id))
                .Select(id => new UserBuilder().WithId(id).Build() with { Country = _countries.GetValueOrDefault(id) })
                .ToArray());
        users.Setup(u => u.GetUiSetting(It.IsAny<string>(), It.IsAny<Guid?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, string>());
        _titles.Setup(t => t.GetUsersWithTitles(MixEnum.Phoenix2, It.IsAny<IEnumerable<Name>>(),
            It.IsAny<CancellationToken>())).ReturnsAsync(() => _titlesHeld);
        _titles.Setup(t => t.GetCompletedTitles(MixEnum.Phoenix2, It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((MixEnum _, Guid userId, CancellationToken _) => _titlesHeld.Where(title => title.UserId == userId));
        _titles.Setup(t => t.GetUsersWithTitles(MixEnum.Phoenix, It.IsAny<IEnumerable<Name>>(),
            It.IsAny<CancellationToken>())).ReturnsAsync(() => _titlesOnPhoenix);
        _skills.Setup(s => s.GetBracketShares(It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => new Dictionary<Guid, decimal> { [_chart.Id] = _brackets });
        return new EverybodyReader(_scores.Object, _charts.Object, _boards.Object, challenges.Object,
            communities.Object, hardmode.Object, ratings.Object, _ratingHistory.Object, _titles.Object, _skills.Object,
            users.Object, _purged);
    }

    protected static async IAsyncEnumerable<T> Streamed<T>(IEnumerable<T> rows, Task? isReady = null)
    {
        await (isReady ?? Task.CompletedTask);
        foreach (var row in rows.ToArray()) yield return row;
    }

    protected void GivenAPass(Guid userId, Guid? chartId = null)
    {
        _plays.Add(new PlayBuilder().By(userId).On(chartId ?? _chart.Id).At(Played.AddMinutes(4 * _plays.Count)));
    }

    protected ConsumeContext<T> Message<T>(T message) where T : class
    {
        var context = new Mock<ConsumeContext<T>>();
        context.Setup(c => c.Publish(It.IsAny<RebuildRecapsCommand>(), It.IsAny<CancellationToken>()))
            .Callback(() => _runsAskedFor++).Returns(Task.CompletedTask);
        context.SetupGet(c => c.Message).Returns(message);
        context.SetupGet(c => c.CancellationToken).Returns(CancellationToken.None);
        return context.Object;
    }

    protected Task WorkEverybodyOut()
    {
        return _saga.Consume(Message(new RebuildRecapsCommand()));
    }

    protected TaskCompletionSource TheNextRunReadsUntilItsTold()
    {
        var reading = new TaskCompletionSource();
        _scores.Setup(s => s.GetRecords(null, It.IsAny<CancellationToken>())).Returns(() => Streamed(_records, reading.Task));
        return reading;
    }

    protected TaskCompletionSource TheNextRunComparesUntilItsTold()
    {
        var comparing = new TaskCompletionSource();
        _recaps.Setup(r => r.GetSummaries("2026", null, It.IsAny<CancellationToken>())).Returns(async () =>
        {
            await comparing.Task;
            return _saved.ToDictionary(saved => saved.Key, saved => saved.Value.Recap.Summary);
        });
        return comparing;
    }

    protected Task Delete(bool bestScores = true, bool playHistory = false, MixEnum mix = MixEnum.Phoenix2)
    {
        return _saga.Consume(Message(new PlayerScoreDataDeletedEvent(PlayerOne, mix, bestScores, playHistory, true,
            true, true)));
    }

    protected Task Purge(Guid userId)
    {
        return new AccountPurgeConsumer(_purge.Object, _gate, _purged).Consume(
            Message(new AccountPurgeStartedEvent(userId)));
    }

    protected void VerifyDeleted(Times times)
    {
        _recaps.Verify(r => r.Delete("2026", PlayerOne, It.IsAny<CancellationToken>()), times);
    }
}
