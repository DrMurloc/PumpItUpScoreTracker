using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Leaderboards.Application;
using ScoreTracker.Leaderboards.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Tests.TestData;
using ScoreTracker.Tests.TestHelpers;
using ScoreTracker.WeeklyChallenge.Application;
using ScoreTracker.WeeklyChallenge.Contracts.Queries;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class CountedBoardsHandlerTests
{
    private static readonly DateOnly Monday = new(2026, 12, 21);

    private readonly Mock<IChallengeEntryReader> _entries = new();
    private readonly Mock<IChartRepository> _charts = new();
    private readonly Mock<IUserReader> _users = new();
    private readonly Mock<IPlayerVisibilityReader> _visibility = new();
    private readonly Mock<ICurrentUserAccessor> _currentUser = new();
    private readonly User _player = new UserBuilder().WithName("PlayerOne").WithIsPublic(false).Build();
    private readonly Guid _viewer = Guid.NewGuid();
    private readonly CountedBoardsHandler _handler;

    public CountedBoardsHandlerTests()
    {
        _users.Setup(u => u.GetUser(_player.Id, It.IsAny<CancellationToken>())).ReturnsAsync(_player);
        _visibility.Setup(v => v.GetAudience(It.IsAny<Guid?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(PlayerAudience.Anonymous);
        GivenEntriesOn(new ChartBuilder().WithLevel(20).Build());
        _handler = new CountedBoardsHandler(_entries.Object, _charts.Object, _users.Object, _visibility.Object,
            _currentUser.Object);
    }

    private void GivenCharts(params Chart[] charts)
    {
        _charts.Setup(c => c.GetCharts(It.IsAny<MixEnum>(), It.IsAny<DifficultyLevel?>(), It.IsAny<ChartType?>(),
                It.IsAny<IEnumerable<Guid>?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(charts);
    }

    private void GivenEntriesOn(Chart chart)
    {
        GivenCharts(chart);
        _entries.Setup(e => e.GetWeeklyEntries(MixEnum.Phoenix2, new[] { _player.Id }, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { new WeekEntry(_player.Id, Monday, true, chart.Id, 950_000, null, false) });
        _entries.Setup(e => e.GetDailyEntries(MixEnum.Phoenix2, new[] { _player.Id }, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { new DayEntry(_player.Id, Monday, true, false, chart.Id, 950_000, null, false) });
    }

    private void SignIn(Guid viewer, bool asTheirRival = false)
    {
        _currentUser.SetupGet(c => c.IsLoggedIn).Returns(true);
        _currentUser.SetupGet(c => c.User).Returns(new UserBuilder().WithId(viewer).Build());
        if (asTheirRival)
            _visibility.Setup(v => v.GetAudience(viewer, It.IsAny<CancellationToken>())).ReturnsAsync(
                new PlayerAudience(viewer, new Dictionary<Guid, IReadOnlyList<Name>>(), new HashSet<Guid> { _player.Id }));
    }

    private async Task<(int Weeks, int Days)> Open()
    {
        return ((await _handler.Handle(new GetCountedWeeksQuery(MixEnum.Phoenix2, _player.Id), CancellationToken.None)).Count,
            (await _handler.Handle(new GetCountedDaysQuery(MixEnum.Phoenix2, _player.Id), CancellationToken.None)).Count);
    }

    [Fact]
    [Trait("Verifies", "BOARDS-010")]
    [Trait("Verifies", "BOARDS-002")]
    public async Task APrivatePlayersWeeksAndDaysOpenOnlyForWhoeverMaySeeThem()
    {
        Assert.Equal((0, 0), await Open());

        SignIn(_viewer);
        Assert.Equal((0, 0), await Open());

        SignIn(_viewer, asTheirRival: true);
        Assert.Equal((1, 1), await Open());

        SignIn(_player.Id);
        Assert.Equal((1, 1), await Open());
    }

    [Theory]
    [InlineData(MixEnum.Phoenix, ChartType.Double)]
    [InlineData(MixEnum.Phoenix2, ChartType.Single)]
    [InlineData(MixEnum.Rise, ChartType.HalfDouble)]
    [InlineData(MixEnum.RiseArcade, ChartType.Double)]
    [Trait("Verifies", "BOARDS-016")]
    [Trait("Verifies", "WEEKLY-014")]
    public async Task AnEntryIsWorthWhatTheCombinedMonthlyBoardGivesIt(MixEnum mix, ChartType type)
    {
        var plates = new PhoenixPlate?[] { null, PhoenixPlate.MarvelousGame, PhoenixPlate.UltimateGame, null };
        var charts = Enumerable.Range(0, 4).Select(i => new ChartBuilder().WithType(type).WithLevel(18 + 2 * i).Build()).ToArray();
        var scores = new[] { 990_000, 962_345, 998_000, 901_000 };
        GivenCharts(charts);
        SignIn(_player.Id);
        _entries.Setup(e => e.GetWeeklyEntries(mix, new[] { _player.Id }, It.IsAny<CancellationToken>()))
            .ReturnsAsync(charts.Select((c, i) => new WeekEntry(_player.Id, Monday, true, c.Id, scores[i], plates[i], i == 3)).ToArray());
        var weekly = new Mock<IWeeklyTournamentRepository>();
        weekly.Setup(w => w.GetPastDates(mix, It.IsAny<CancellationToken>())).ReturnsAsync(Array.Empty<DateTimeOffset>());
        weekly.Setup(w => w.GetPastEntries(mix, It.IsAny<IReadOnlyCollection<DateTimeOffset>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<WeeklyTournamentEntry>());
        weekly.Setup(w => w.GetEntries(mix, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(charts.Select((c, i) => new WeeklyTournamentEntry(_player.Id, c.Id, scores[i], plates[i], i == 3, null, 20)).ToArray());
        var monthly = new WeeklyTournamentSaga(_charts.Object, weekly.Object, Mock.Of<IPlayerStatsReader>(),
            NullLogger<WeeklyTournamentSaga>.Instance, Mock.Of<IUserReader>(), Mock.Of<MassTransit.IBus>(),
            FakeDateTime.At(new DateTimeOffset(2026, 12, 22, 20, 0, 0, TimeSpan.Zero)).Object,
            Mock.Of<IRandomNumberGenerator>(), new MemoryCache(new MemoryCacheOptions()), new FinishedWeeks(new MemoryCache(new MemoryCacheOptions())));

        var row = Assert.Single((await monthly.Handle(new GetMonthlyLeaderboardQuery(mix), CancellationToken.None)).Rows);
        var week = Assert.Single(await _handler.Handle(new GetCountedWeeksQuery(mix, _player.Id), CancellationToken.None));

        Assert.Equal(3, week.Counted.Count);
        Assert.Equal(row.AllCounted.Where(e => e.Points > 0).Select(e => (e.ChartId, e.Points)),
            week.Counted.Select(e => (e.ChartId, e.Value)));
        Assert.Equal(row.Total, week.Sum, 9);
    }
}
