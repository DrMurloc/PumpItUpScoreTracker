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

    private ChartOpening Opening(User? viewer = null)
    {
        _currentUser.SetupGet(c => c.IsLoggedIn).Returns(viewer != null);
        if (viewer != null) _currentUser.SetupGet(c => c.User).Returns(viewer);
        return new ChartOpening(_mediator.Object, _currentUser.Object);
    }

    private void Answers<T>(IRequest<T> question, T answer)
    {
        _mediator.Setup(m => m.Send(question, It.IsAny<CancellationToken>())).ReturnsAsync(answer);
    }

    [Fact]
    public async Task APlayerWithAPassGetsItsWorthItsPlaceAndTheWayUp()
    {
        var best = new RecordedPhoenixScore(Chart.Id, 984_156, PhoenixPlate.MarvelousGame, false, DateTimeOffset.UnixEpoch);
        var standing = new PeerStanding(30, 26, 10, 0, 0, Array.Empty<PeerStandingSource>(), null);
        var worth = new ScoreWorth(346.86, 0, 1);
        Answers(new GetPhoenixRecordQuery(Chart.Id, MixEnum.Phoenix2), best);
        _mediator.Setup(m => m.Send(It.Is<GetScoresAmongPeersQuery>(q => q.Scores.Contains(984_156) && q.Scores.Contains(985_000)), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ScoresAmongPeers(new Dictionary<PhoenixScore, PeerStanding> { [984_156] = standing }, null,
                new PlayerAhead(Guid.NewGuid(), "PlayerTwo", null, 984_403, true, false)));
        _mediator.Setup(m => m.Send(It.Is<GetScoreWorthsQuery>(q => q.UserId == Viewer.Id && q.Scores.Contains(984_156) && q.Scores.Contains(984_404)), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ScoreWorths(new Dictionary<PhoenixScore, ScoreWorth> { [984_156] = worth, [PhoenixScore.Max] = new(357.5, 10.64, 1) }, null));
        var opening = Opening(Viewer);

        var yours = await opening.Best(Chart, MixEnum.Phoenix2);
        var among = await opening.AmongOthers(Chart, MixEnum.Phoenix2, yours.InPoints);

        Assert.Equal((best, worth, standing, 10.64), (yours.InPoints, among.Worth, among.Standing, among.LeftToGain));
        Assert.Equal("PlayerTwo", among.Goals!.All[0].Player!.Name);
    }

    [Fact]
    public async Task WhereRunsEndedIsAskedForThePlayerOnALineWithMarkers()
    {
        var line = new SongLineRecord([new SongLineBar(1, SectionDifficulty.Hardest)], new HardestPart(1m, 3m, null), 3m, true);
        Answers(new GetSongLineQuery(Chart.Id, MixEnum.Phoenix2), line);
        Answers(new GetChartStageBreaksQuery(Chart.Id, MixEnum.Phoenix2, Viewer.Id),
            new ChartStageBreaksRecord([new ChartStageBreakRecord(2, false, true, ViewerPlayedAt: DateTimeOffset.UnixEpoch)], 0));
        Answers(new GetChartStepChartQuery(Chart.Id, MixEnum.Phoenix2), new ChartStepChartRecord("82626", DateTimeOffset.UnixEpoch, 5, true,
            StepChartVisibility.Full, 3, 3, new[] { 1m, 2m, 3m }.Select(at => new StepChartRowRecord(at, 1, 1, 4, null)).ToArray(),
            [], [], [], []));
        var opening = Opening(Viewer);

        var runs = await opening.Runs(Chart, MixEnum.Phoenix2, await opening.Line(Chart, MixEnum.Phoenix2));

        Assert.Equal((1, 2m), (runs.InHardestPart, runs.YoursEndedAt));
        Assert.Empty((await opening.Runs(Chart, MixEnum.Phoenix2, line with { HasMarkers = false })).All);
        Assert.Empty((await opening.Runs(Chart, MixEnum.Phoenix2, null)).All);
    }

    [Fact]
    public async Task AVisitorIsAskedForNothingOfTheirOwn()
    {
        _mediator.Setup(m => m.Send(It.IsAny<GetScoresAmongPeersQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(ScoresAmongPeers.None with { HalfHave = new MiddleScore(971_000, 9) });
        var opening = Opening();

        Assert.Equal(OwnBest.None, await opening.Best(Chart, MixEnum.Phoenix2));
        Assert.Equal(PhoenixLetterGrade.S, (await opening.AmongOthers(Chart, MixEnum.Phoenix2, null)).Goals!.Picked.Grade);
    }

    [Fact]
    public async Task AMixScoredInLettersHasALetterAndNothingToAimFor()
    {
        var attempt = new XXChartAttempt(XXLetterGrade.S, true, 12_640_500, DateTimeOffset.UnixEpoch);
        Answers(new GetXXBestChartAttemptQuery(Chart.Id, MixEnum.XX), new BestXXChartAttempt(Chart, attempt));
        var opening = Opening(Viewer);

        Assert.Equal(new OwnBest(null, attempt), await opening.Best(Chart, MixEnum.XX));
        Assert.Null((await opening.AmongOthers(Chart, MixEnum.XX, null)).Goals);
    }
}
