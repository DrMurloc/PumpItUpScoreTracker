using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Moq;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Leaderboards.Application;
using ScoreTracker.Leaderboards.Contracts;
using ScoreTracker.Leaderboards.Contracts.Queries;
using ScoreTracker.Leaderboards.Domain;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Tests.TestData;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class StreakPlaysHandlerTests
{
    private static readonly DateTimeOffset Evening = new(2026, 12, 4, 20, 0, 0, TimeSpan.Zero);
    private static readonly Chart D22 = new ChartBuilder().WithType(ChartType.Double).WithLevel(22).Build();
    private static readonly Chart S12 = new ChartBuilder().WithType(ChartType.Single).WithLevel(12).Build();
    private static readonly LimboDay Limbo = new(S12.Id, new DateTimeOffset(2026, 12, 4, 5, 0, 7, TimeSpan.Zero));

    private readonly Mock<IStoredScoreReader> _stored = new();
    private readonly Mock<IUserReader> _users = new();
    private readonly Mock<ICurrentUserAccessor> _currentUser = new();
    private readonly List<ScoreJournalEntry> _plays = new();
    private readonly StreakPlaysHandler _handler;

    public StreakPlaysHandlerTests()
    {
        var charts = new Mock<IChartRepository>();
        charts.Setup(c => c.GetCharts(MixEnum.Phoenix2, It.IsAny<DifficultyLevel?>(), It.IsAny<ChartType?>(),
            It.IsAny<IEnumerable<Guid>?>(), It.IsAny<CancellationToken>())).ReturnsAsync(new[] { D22, S12 });
        var dailySteps = new Mock<IDailyStepReader>();
        dailySteps.Setup(d => d.GetLimboDays(MixEnum.Phoenix2, It.IsAny<CancellationToken>())).ReturnsAsync(new[] { Limbo });
        _handler = new StreakPlaysHandler(_stored.Object, charts.Object, dailySteps.Object, _users.Object, _currentUser.Object);

        for (var i = 0; i < 4; i++) Play(D22, 996_000 + i);
        Play(D22, 981_000);
        for (var i = 0; i < 12; i++) Play(D22, 997_000 + i);
        Play(S12, 310_000);
        for (var i = 0; i < 3; i++) Play(D22, 998_000 + i);
    }

    private void Play(Chart chart, int score)
    {
        _plays.Add(new PlayBuilder().On(chart).At(Evening.AddMinutes(3 * _plays.Count)).Scoring(score).Judged());
    }

    private User Player(bool isPublic)
    {
        var player = new UserBuilder().WithName("PlayerEighteen").WithIsPublic(isPublic).Build();
        _users.Setup(u => u.GetUser(player.Id, It.IsAny<CancellationToken>())).ReturnsAsync(player);
        _stored.Setup(s => s.GetStoredScores(MixEnum.Phoenix2, player.Id, It.IsAny<CancellationToken>())).ReturnsAsync(Stored);
        return player;
    }

    private StoredScores Stored => new(Array.Empty<RecordedPhoenixScore>(), _plays, Array.Empty<ScoreJournalEntry>(),
        Array.Empty<PassOutsidePlays>());

    private void SignIn(User viewer)
    {
        _currentUser.SetupGet(c => c.IsLoggedIn).Returns(true);
        _currentUser.SetupGet(c => c.User).Returns(viewer);
    }

    private Task<IReadOnlyList<StreakPlay>> Open(Guid userId)
    {
        return _handler.Handle(new GetStreakPlaysQuery(MixEnum.Phoenix2, userId), CancellationToken.None);
    }

    [Fact]
    [Trait("Verifies", "NUMBERS-011")]
    [Trait("Verifies", "NUMBERS-005")]
    public async Task ARowOpensToThePlaysTheCountFoundInTheOrderTheyWerePlayed()
    {
        var plays = await Open(Player(isPublic: true).Id);

        Assert.Equal(Enumerable.Range(997_000, 12).Concat(Enumerable.Range(998_000, 3)), plays.Select(p => (int)p.Score));
        Assert.All(plays, p => Assert.Equal(D22.Id, p.ChartId));
        var counted = PlayerNumbers.WorkOut(Stored, new ChallengeEntries(Array.Empty<WeekEntry>(), Array.Empty<DayEntry>()),
            Array.Empty<RecordedPhoenixScore>(), new MixFacts(MixEnum.Phoenix2, new[] { D22, S12 }, Array.Empty<HoldTickChartStat>(), new[] { Limbo }));
        Assert.Equal(plays.Count, counted.Single(n => n.Kind == PlayerNumberKind.LongestStreak).Value);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    [Trait("Verifies", "NUMBERS-011")]
    [Trait("Verifies", "VISIBLE-003")]
    public async Task APrivatePlayersStreakOpensForNobodyButThem(bool isSignedIn)
    {
        var hidden = Player(isPublic: false);
        if (isSignedIn) SignIn(new UserBuilder().WithName("PlayerSeventeen").Build());

        Assert.Empty(await Open(hidden.Id));
        _stored.VerifyNoOtherCalls();

        SignIn(hidden);
        Assert.Equal(15, (await Open(hidden.Id)).Count);
    }

    [Fact]
    [Trait("Verifies", "NUMBERS-011")]
    public async Task AskingForSomebodyWhoIsntThereOpensToNothing()
    {
        Assert.Empty(await Open(Guid.NewGuid()));
    }
}
