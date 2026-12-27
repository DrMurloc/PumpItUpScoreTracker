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
using ScoreTracker.Recaps.Domain.Year2026;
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

    private protected readonly Mock<IDateTimeOffsetAccessor> _clock = new();
    private protected readonly Mock<IStoredScoreReader> _scores = new();
    private protected readonly Mock<IChartRepository> _charts = new();
    private protected readonly Mock<IRecapRepository> _recaps = new();
    private protected readonly Mock<IAccountPurgeRepository> _purge = new();
    private protected readonly List<ScoreJournalEntry> _plays = new();
    private protected readonly List<KeptRecord> _records = new();
    private protected readonly Dictionary<Guid, int> _playsOnRecord = new();
    private protected readonly Dictionary<Guid, (DateTimeOffset At, Recap Recap)> _saved = new();
    private protected readonly Dictionary<Guid, KnownPlayer> _parts = new();
    private protected readonly Dictionary<Guid, DateTimeOffset> _lastSaves = new();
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
    private protected readonly ScoresChangedConsumer _events;
    private protected KeptPlayers _kept;
    private protected RecapSaga _saga;

    protected DateTimeOffset _now = December;
    protected bool _goesOn;
    protected Chart _chart = new ChartBuilder().WithLevel(21).Build();
    protected decimal _brackets;
    protected RecapShared? _shared;

    protected RecapSagaTestBase()
    {
        _clock.SetupGet(c => c.Now).Returns(() => _now);
        _charts.Setup(c => c.GetCharts(It.IsAny<MixEnum>(), It.IsAny<DifficultyLevel?>(), It.IsAny<ChartType?>(),
                It.IsAny<IEnumerable<Guid>?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => new[] { _chart });
        _scores.Setup(s => s.GetLastSaves(RecapEditions.Year2026.Mixes, It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => _plays.Select(play => play.UserId).Union(_records.Select(record => record.UserId))
                .Where(player => !_removed.Contains(player))
                .ToDictionary(player => player, player => _lastSaves.TryGetValue(player, out var at) ? at : (DateTimeOffset?)null));
        _scores.Setup(s => s.GetPlaysAndTheLastDatedOnesBefore(It.IsAny<IReadOnlyCollection<Guid>>(), RecapEditions.Year2026.Mixes,
                RecapEditions.Year2026.From, RecapEditions.Year2026.FinalFrom, It.IsAny<CancellationToken>()))
            .Returns((IReadOnlyCollection<Guid> players, IReadOnlyCollection<MixEnum> _, DateTimeOffset _, DateTimeOffset _,
                CancellationToken _) => Streamed(_plays.Where(play => players.Contains(play.UserId))));
        _scores.Setup(s => s.GetRecords(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>()))
            .Returns((IReadOnlyCollection<Guid> players, CancellationToken _) =>
                Streamed(_records.Where(record => players.Contains(record.UserId))));
        _scores.Setup(s => s.GetPassesBefore(It.IsAny<IReadOnlyCollection<Guid>>(), MixEnum.Phoenix, RecapEditions.Year2026.From,
                It.IsAny<CancellationToken>()))
            .Returns(() => Streamed(Array.Empty<EarlierPass>()));
        _scores.Setup(s => s.CountPlays(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((IReadOnlyCollection<Guid> players, CancellationToken _) => players.ToDictionary(player => player,
                player => _playsOnRecord.GetValueOrDefault(player, _plays.Count(play => play.UserId == player))));
        _scores.Setup(s => s.GetOfficialImports(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<MixEnum>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((IReadOnlyCollection<Guid> players, MixEnum _, CancellationToken _) =>
                _imports.Where(import => players.Contains(import.UserId)).ToArray());
        SavesAreKept();
        _recaps.Setup(r => r.GetPlayers("2026", It.IsAny<CancellationToken>())).ReturnsAsync(() => _parts.Keys.Union(_saved.Keys)
            .ToDictionary(player => player, player => _parts.GetValueOrDefault(player, NoPartYet) with { Summary = SummaryOf(player) }));
        _recaps.Setup(r => r.MarkAsBehind(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .Callback((Guid player, CancellationToken _) =>
            {
                if (_parts.TryGetValue(player, out var part)) _parts[player] = part with { MadeBy = 0 };
            })
            .Returns(Task.CompletedTask);
        _recaps.Setup(r => r.Delete("2026", It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .Callback((string _, Guid player, CancellationToken _) =>
            {
                _saved.Remove(player);
                _parts.Remove(player);
            })
            .Returns(Task.CompletedTask);
        _recaps.Setup(r => r.DeleteParts("2026", It.IsAny<CancellationToken>())).Callback(_parts.Clear).Returns(Task.CompletedTask);
        _recaps.Setup(r => r.SaveShared("2026", It.IsAny<DateTimeOffset>(), It.IsAny<RecapShared>(), It.IsAny<CancellationToken>()))
            .Callback<string, DateTimeOffset, RecapShared, CancellationToken>((_, _, shared, _) => _shared = shared)
            .Returns(Task.CompletedTask);

        _recaps.Setup(r => r.GetSummaries("2026", It.IsAny<IReadOnlyCollection<Guid>?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((string _, IReadOnlyCollection<Guid>? players, CancellationToken _) => _saved
                .Where(saved => players == null || players.Contains(saved.Key))
                .ToDictionary(saved => saved.Key, saved => saved.Value.Recap.Summary));

        _events = new ScoresChangedConsumer(_busyPlayers, _recaps.Object, _scheduler.Object, _clock.Object);
        (_kept, _saga) = (null!, null!);
        TheSiteStarts();
        GivenAPass(PlayerOne);
        GivenAPass(PlayerTwo);
    }

    protected void ItIs(DateTimeOffset now)
    {
        _now = now;
    }

    private static KnownPlayer NoPartYet => new(null, null, DateTimeOffset.MinValue, null, false);

    private RecapSummary? SummaryOf(Guid player)
    {
        return _saved.TryGetValue(player, out var saved) ? saved.Recap.Summary : null;
    }

    protected void SavesAreKept()
    {
        _recaps.Setup(r => r.Save("2026", It.IsAny<DateTimeOffset>(), It.IsAny<IReadOnlyCollection<WorkedOut>>(), It.IsAny<CancellationToken>()))
            .Callback((string _, DateTimeOffset at, IReadOnlyCollection<WorkedOut> players, CancellationToken _) =>
            {
                foreach (var player in players)
                {
                    _parts[player.UserId] = new KnownPlayer(player.Part, null, at, RulesOf2026.MadeBy, player.IsCompared);
                    if (player.Recap != null) _saved[player.UserId] = (at, player.Recap);
                    else if (player.Part is { Year: null }) _saved.Remove(player.UserId);
                }
            })
            .Returns(Task.CompletedTask);
    }

    private protected void TheSiteStarts(ILogger<RecapSaga>? log = null)
    {
        _kept = new KeptPlayers(_recaps.Object, _scores.Object, _purged);
        _saga = new RecapSaga(Reader(), new RecapMaker(NullLogger<RecapMaker>.Instance), _kept, _recaps.Object, _gate,
            _busyPlayers, _scheduler.Object, _clock.Object, log ?? NullLogger<RecapSaga>.Instance);
    }

    protected void TheSiteStartsWithNewSlides()
    {
        foreach (var player in _parts.Keys) _parts[player] = _parts[player] with { MadeBy = RulesOf2026.MadeBy - 1 };
        TheSiteStarts();
    }

    private protected Mock<IReadOnlyDictionary<Badge2026, Share>> MemoryRunsShortWith(Guid player)
    {
        var (kept, shares) = (_parts[player], new Mock<IReadOnlyDictionary<Badge2026, Share>>());
        shares.Setup(all => all[It.IsAny<Badge2026>()]).Throws<OutOfMemoryException>();
        _parts[player] = kept with { Part = kept.Part! with { Year = kept.Part.Year! with { Shares = shares.Object } } };
        return shares;
    }

    private protected RecapReader Reader()
    {
        _boards.Setup(b => b.GetAccountPlacements(It.IsAny<MixEnum>(), RecapEditions.Year2026.From,
                RecapEditions.Year2026.Until, 100, It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<AccountPlacement>());
        _boards.Setup(b => b.GetAccountsOnChartBoards(MixEnum.Phoenix2, RecapEditions.Year2026.From, RecapEditions.Year2026.Until, It.IsAny<Guid>(),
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
        communities.Setup(c => c.GetPlayerMadeCommunities(It.IsAny<CancellationToken>())).ReturnsAsync(() => _communities.ToArray());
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
        users.Setup(u => u.GetUiSetting(It.IsAny<string>(), It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, string>());
        _titles.Setup(t => t.GetCompletedTitles(It.IsAny<MixEnum>(), It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((MixEnum mix, Guid userId, CancellationToken _) => (mix == MixEnum.Phoenix2 ? _titlesHeld : _titlesOnPhoenix)
                .Where(title => title.UserId == userId));
        _skills.Setup(s => s.GetBracketShares(It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => new Dictionary<Guid, decimal> { [_chart.Id] = _brackets });
        return new RecapReader(_scores.Object, _charts.Object, _boards.Object, challenges.Object,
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
        context.Setup(c => c.Publish(It.IsAny<BringRecapsUpToDateCommand>(), It.IsAny<CancellationToken>()))
            .Callback(() => _goesOn = true).Returns(Task.CompletedTask);
        context.SetupGet(c => c.Message).Returns(message);
        context.SetupGet(c => c.CancellationToken).Returns(CancellationToken.None);
        return context.Object;
    }

    protected async Task<bool> WorkOutTheNextFew()
    {
        _goesOn = false;
        await _saga.Consume(Message(new BringRecapsUpToDateCommand()));
        return _goesOn;
    }

    protected async Task WorkEverybodyOut()
    {
        while (await WorkOutTheNextFew())
        {
        }
    }

    protected Task Open(Guid player)
    {
        return _saga.Consume(Message(new RecapSaga.WorkOutWhoWasOpenedCommand(player)));
    }

    protected TaskCompletionSource ReadingTakesUntilItsTold()
    {
        var reading = new TaskCompletionSource();
        _scores.Setup(s => s.GetRecords(It.IsAny<IReadOnlyCollection<Guid>>(), It.IsAny<CancellationToken>()))
            .Returns((IReadOnlyCollection<Guid> players, CancellationToken _) =>
                Streamed(_records.Where(record => players.Contains(record.UserId)), reading.Task));
        return reading;
    }

    protected void VerifyRead(Guid player, Times times)
    {
        _scores.Verify(s => s.GetRecords(It.Is<IReadOnlyCollection<Guid>>(players => players.Contains(player)),
            It.IsAny<CancellationToken>()), times);
    }

    protected Task Delete(bool bestScores = true, bool playHistory = false, MixEnum mix = MixEnum.Phoenix2)
    {
        var deletion = Message(new PlayerScoreDataDeletedEvent(PlayerOne, mix, bestScores, playHistory, true, true, true));
        return Task.WhenAll(_events.Consume(deletion), _saga.Consume(deletion));
    }

    protected Task Purge(Guid userId)
    {
        return new AccountPurgeConsumer(_purge.Object, _kept, _gate, _purged).Consume(
            Message(new AccountPurgeStartedEvent(userId)));
    }

    protected void VerifyDeleted(Times times)
    {
        _recaps.Verify(r => r.Delete("2026", PlayerOne, It.IsAny<CancellationToken>()), times);
    }
}
