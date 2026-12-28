using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Internal;
using Moq;
using ScoreTracker.Communities.Domain;
using ScoreTracker.Domain.Records;
using ScoreTracker.PlayerProgress.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Tests.TestHelpers;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class ActivityPicturesTests
{
    private readonly WallClock _wall = new();
    private readonly SomeActivity _some;

    public ActivityPicturesTests()
    {
        _some = new SomeActivity { Cache = new MemoryCache(new MemoryCacheOptions { Clock = _wall }) };
    }

    private void DrawnTimes(int times, MixEnum mix = MixEnum.Phoenix2)
    {
        _some.Sessions.Verify(s => s.GetSessionsSince(mix, It.IsAny<DateTimeOffset>(), It.IsAny<CancellationToken>()),
            Times.Exactly(times));
    }

    [Fact]
    [Trait("Verifies", "ACTIVITY-006")]
    public async Task ThePictureIsDrawnAgainAfterTenMinutes()
    {
        await _some.Pictures().Get(MixEnum.Phoenix2, CancellationToken.None);
        _wall.UtcNow += TimeSpan.FromMinutes(9.9);
        await _some.Pictures().Get(MixEnum.Phoenix2, CancellationToken.None);
        DrawnTimes(1);

        _wall.UtcNow += TimeSpan.FromMinutes(0.1);
        var player = _some.Player("PlayerFour", "Peru");
        var peru = _some.Place("Peru", player);
        _some.Played(player, _some.Now.AddMinutes(-10));
        var picture = await _some.Pictures().Get(MixEnum.Phoenix2, CancellationToken.None);

        DrawnTimes(2);
        Assert.Equal(1, picture.Communities[peru.Id].Activity.Days[0].Counts[0].Bright);
    }

    [Fact]
    [Trait("Verifies", "ACTIVITY-006")]
    public async Task EachMixHasAPictureOfItsOwnAndEveryReaderTheSame()
    {
        var one = await _some.ReadBy(_some.Player("PlayerOne")).Pictures().Get(MixEnum.Phoenix2, CancellationToken.None);
        var two = await _some.ReadBy(null).Pictures().Get(MixEnum.Phoenix2, CancellationToken.None);
        await _some.Pictures().Get(MixEnum.Phoenix, CancellationToken.None);

        Assert.Same(one, two);
        DrawnTimes(1);
        DrawnTimes(1, MixEnum.Phoenix);
    }

    [Fact]
    public async Task WhatAPictureIsDrawnFromIsReadAtTheSameTime()
    {
        var sessions = SlowSessions();
        var everybody = new TaskCompletionSource();
        _some.Communities.Setup(c => c.GetEverybody(It.IsAny<CancellationToken>()))
            .Callback(() => everybody.TrySetResult()).ReturnsAsync(Array.Empty<CommunityOnRecord>());

        var picture = _some.Pictures().Get(MixEnum.Phoenix2, CancellationToken.None);
        await everybody.Task.WaitAsync(TimeSpan.FromSeconds(10));

        _some.Mediator.Verify(m => m.Send(It.IsAny<GetSessionGainsQuery>(), It.IsAny<CancellationToken>()), Times.Once);
        Assert.False(picture.IsCompleted);
        sessions.SetResult(Array.Empty<PlayedSession>());
        Assert.NotNull(await picture);
    }

    [Fact]
    public async Task VisitorsWhoArriveTogetherWaitForOnePicture()
    {
        var sessions = SlowSessions();

        var visitors = Enumerable.Range(0, 12)
            .Select(_ => _some.Pictures().Get(MixEnum.Phoenix2, CancellationToken.None)).ToArray();
        sessions.SetResult(Array.Empty<PlayedSession>());
        await Task.WhenAll(visitors);

        DrawnTimes(1);
    }

    [Fact]
    public async Task AVisitorWhoLeavesDoesNotTakeThePictureFromThoseStillWaiting()
    {
        var sessions = SlowSessions();
        using var leaving = new CancellationTokenSource();

        var first = _some.Pictures().Get(MixEnum.Phoenix2, leaving.Token);
        var second = _some.Pictures().Get(MixEnum.Phoenix2, CancellationToken.None);
        await leaving.CancelAsync();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => first);
        sessions.SetResult(Array.Empty<PlayedSession>());

        Assert.NotNull(await second);
        DrawnTimes(1);
    }

    [Fact]
    public async Task APictureThatFailsIsDrawnAgainForTheNextVisitor()
    {
        _some.Sessions.SetupSequence(s => s.GetSessionsSince(MixEnum.Phoenix2, It.IsAny<DateTimeOffset>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new TimeoutException())
            .ReturnsAsync(Array.Empty<PlayedSession>());

        await Assert.ThrowsAsync<TimeoutException>(() => _some.Pictures().Get(MixEnum.Phoenix2, CancellationToken.None));

        Assert.NotNull(await _some.Pictures().Get(MixEnum.Phoenix2, CancellationToken.None));
    }

    private TaskCompletionSource<IReadOnlyList<PlayedSession>> SlowSessions()
    {
        var sessions = new TaskCompletionSource<IReadOnlyList<PlayedSession>>();
        _some.Sessions.Setup(s => s.GetSessionsSince(MixEnum.Phoenix2, It.IsAny<DateTimeOffset>(),
                It.IsAny<CancellationToken>()))
            .Returns((MixEnum _, DateTimeOffset _, CancellationToken token) => sessions.Task.WaitAsync(token));
        return sessions;
    }

    private sealed class WallClock : ISystemClock
    {
        public DateTimeOffset UtcNow { get; set; } = new(2026, 12, 22, 20, 0, 0, TimeSpan.Zero);
    }
}
