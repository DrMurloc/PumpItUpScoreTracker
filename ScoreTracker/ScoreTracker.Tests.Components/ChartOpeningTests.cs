using MediatR;
using Moq;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.PlayerProgress.Contracts.Queries;
using ScoreTracker.Rivals.Contracts;
using ScoreTracker.Rivals.Contracts.Queries;
using ScoreTracker.ScoreLedger.Contracts;
using ScoreTracker.ScoreLedger.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web.Services;
using Xunit;
using ChartType = ScoreTracker.SharedKernel.Enums.ChartType;

namespace ScoreTracker.Tests.Components;

public sealed class ChartOpeningTests
{
    private static readonly User Viewer = new(Guid.NewGuid(), "PlayerOne", true, null, new Uri("https://piu.test/a.png"), null);

    private static readonly Chart Chart = new(Guid.NewGuid(), MixEnum.Phoenix,
        new Song("1950", SongType.Arcade, new Uri("https://piu.test/a.png"), TimeSpan.FromSeconds(120), "SLAM", null),
        ChartType.Single, 20, MixEnum.Phoenix2, null, 1_173);

    private readonly Mock<ICurrentUserAccessor> _currentUser = new();
    private readonly Mock<IMediator> _mediator = new(MockBehavior.Strict);

    private Task<ChartOpened> Open(MixEnum mix = MixEnum.Phoenix2, User? viewer = null)
    {
        _currentUser.SetupGet(c => c.IsLoggedIn).Returns(viewer != null);
        if (viewer != null) _currentUser.SetupGet(c => c.User).Returns(viewer);
        return new ChartOpening(_mediator.Object, _currentUser.Object).Ask(Chart, mix);
    }

    private void Answers<T>(IRequest<T> question, T answer)
    {
        _mediator.Setup(m => m.Send(question, It.IsAny<CancellationToken>())).ReturnsAsync(answer);
    }

    private void TheLineIs(SongLineRecord? line, MixEnum mix = MixEnum.Phoenix2)
    {
        Answers(new GetSongLineQuery(Chart.Id, mix), line);
    }

    [Fact]
    public async Task APlayerWithAPassGetsItsWorthItsPlaceAndTheWayUp()
    {
        var best = new RecordedPhoenixScore(Chart.Id, 984_156, PhoenixPlate.MarvelousGame, false, DateTimeOffset.UnixEpoch);
        var standing = new PeerStanding(30, 26, 10, 0, 0, Array.Empty<PeerStandingSource>(), null);
        var worth = new ScoreWorth(346.86, 0, 1);
        TheLineIs(new SongLineRecord([new SongLineBar(1, SectionDifficulty.Hardest)], new HardestPart(1m, 3m, null), 3m, true));
        Answers(new HasPlayedChartQuery(Chart.Id), true);
        Answers(new GetPhoenixRecordQuery(Chart.Id, MixEnum.Phoenix2), best);
        Answers(new GetChartStageBreaksQuery(Chart.Id, MixEnum.Phoenix2, Viewer.Id),
            new ChartStageBreaksRecord([new ChartStageBreakRecord(2, false, true, ViewerPlayedAt: DateTimeOffset.UnixEpoch)], 0));
        Answers(new GetChartStepChartQuery(Chart.Id, MixEnum.Phoenix2), new ChartStepChartRecord("82626", DateTimeOffset.UnixEpoch, 5, true,
            StepChartVisibility.Full, 3, 3, new[] { 1m, 2m, 3m }.Select(at => new StepChartRowRecord(at, 1, 1, 4, null)).ToArray(),
            [], [], [], []));
        _mediator.Setup(m => m.Send(It.Is<GetScoresAmongPeersQuery>(q => q.Scores.Contains(984_156) && q.Scores.Contains(985_000)), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ScoresAmongPeers(new Dictionary<PhoenixScore, PeerStanding> { [984_156] = standing }, null,
                new PlayerAhead(Guid.NewGuid(), "PlayerTwo", null, 984_403, true, false)));
        _mediator.Setup(m => m.Send(It.Is<GetScoreWorthsQuery>(q => q.UserId == Viewer.Id && q.Scores.Contains(984_156) && q.Scores.Contains(984_404)), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ScoreWorths(new Dictionary<PhoenixScore, ScoreWorth> { [984_156] = worth }, null));

        var opened = await Open(viewer: Viewer);

        Assert.Equal((best, worth, standing, true), (opened.Best, opened.Worth, opened.Standing, opened.HasPlayed));
        Assert.Equal((1, 2m), (opened.Runs.InHardestPart, opened.Runs.YoursEndedAt));
        Assert.Equal("PlayerTwo", opened.Goals!.All[0].Player!.Name);
    }

    [Fact]
    public async Task AVisitorIsAskedForNothingOfTheirOwn()
    {
        TheLineIs(null);
        Answers(new HasPlayedChartQuery(Chart.Id), false);
        _mediator.Setup(m => m.Send(It.IsAny<GetScoresAmongPeersQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(ScoresAmongPeers.None with { HalfHave = new MiddleScore(971_000, 9) });

        var opened = await Open();

        Assert.Null(opened.Best);
        Assert.Null(opened.Line);
        Assert.Empty(opened.Runs.All);
        Assert.Equal(PhoenixLetterGrade.S, opened.Goals!.Picked.Grade);
    }

    [Fact]
    public async Task AMixScoredInLettersIsAskedOnlyWhetherThePlayerWasThere()
    {
        TheLineIs(null, MixEnum.XX);
        Answers(new HasPlayedChartQuery(Chart.Id), true);

        var opened = await Open(MixEnum.XX, Viewer);

        Assert.True(opened.HasPlayed);
        Assert.Null(opened.Goals);
    }

    [Fact]
    public async Task WhatAPlayerIsAskedForIsAskedSideBySide()
    {
        var line = new TaskCompletionSource<SongLineRecord?>();
        var played = new TaskCompletionSource<bool>();
        var peers = new TaskCompletionSource<ScoresAmongPeers>();
        Answers(new GetPhoenixRecordQuery(Chart.Id, MixEnum.Phoenix2), null);
        _mediator.Setup(m => m.Send(It.IsAny<GetSongLineQuery>(), It.IsAny<CancellationToken>())).Returns(line.Task);
        _mediator.Setup(m => m.Send(It.IsAny<HasPlayedChartQuery>(), It.IsAny<CancellationToken>())).Returns(played.Task);
        _mediator.Setup(m => m.Send(It.IsAny<GetScoresAmongPeersQuery>(), It.IsAny<CancellationToken>())).Returns(peers.Task);
        _mediator.Setup(m => m.Send(It.IsAny<GetScoreWorthsQuery>(), It.IsAny<CancellationToken>())).ReturnsAsync(ScoreWorths.None);

        var opening = Open(viewer: Viewer);

        _mediator.Verify(m => m.Send(It.IsAny<GetSongLineQuery>(), It.IsAny<CancellationToken>()), Times.Once);
        _mediator.Verify(m => m.Send(It.IsAny<HasPlayedChartQuery>(), It.IsAny<CancellationToken>()), Times.Once);
        _mediator.Verify(m => m.Send(It.IsAny<GetScoresAmongPeersQuery>(), It.IsAny<CancellationToken>()), Times.Once);
        line.SetResult(null);
        played.SetResult(false);
        peers.SetResult(ScoresAmongPeers.None);
        Assert.False((await opening).HasPlayed);
    }
}
