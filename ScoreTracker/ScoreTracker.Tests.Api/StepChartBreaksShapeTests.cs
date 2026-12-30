using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.ScoreLedger.Contracts;
using ScoreTracker.ScoreLedger.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Web.Controllers;
using Xunit;

namespace ScoreTracker.Tests.Api;

public sealed class StepChartBreaksShapeTests
{
    private static readonly Guid ChartId = Guid.NewGuid();
    private static readonly User Viewer = new(Guid.NewGuid(), "PlayerOne", true, null,
        new Uri("https://piu.test/avatar.png"), null);

    private readonly Mock<IMediator> _mediator = new();
    private readonly Mock<ICurrentUserAccessor> _currentUser = new();

    private void StepsAre(StepChartVisibility visibility)
    {
        _mediator.Setup(m => m.Send(new GetChartStepChartQuery(ChartId, MixEnum.Phoenix2), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ChartStepChartRecord("82626", DateTimeOffset.UnixEpoch, 5, true, visibility, 200, 200,
                Enumerable.Range(1, 80).Select(second => new StepChartRowRecord(second, 1, 1, 4, null)).ToArray(),
                Array.Empty<StepChartHoldRecord>(),
                Enumerable.Range(1, 20).Select(tick => 80m + tick / 2m).ToArray(),
                Array.Empty<StepChartSegmentRecord>(), Array.Empty<StepChartRangeRecord>()));
    }

    private async Task<IActionResult> Breaks()
    {
        _currentUser.SetupGet(c => c.IsLoggedIn).Returns(true);
        _currentUser.SetupGet(c => c.User).Returns(Viewer);
        var controller = new StepChartController(_mediator.Object, _currentUser.Object)
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() }
        };
        return await controller.Breaks(ChartId, "phoenix2", CancellationToken.None);
    }

    [Fact]
    [Trait("Verifies", "STEPS-015")]
    [Trait("Verifies", "STEPS-019")]
    public async Task EveryRunStandsOnItsNoteAndRunsThatEndedAlikeShareAMarker()
    {
        StepsAre(StepChartVisibility.Full);
        _mediator.Setup(m => m.Send(new GetChartStageBreaksQuery(ChartId, MixEnum.Phoenix2, Viewer.Id), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ChartStageBreaksRecord(new[]
            {
                new ChartStageBreakRecord(184, false, true),
                new ChartStageBreakRecord(100, false, false),
                new ChartStageBreakRecord(101, false, true),
                new ChartStageBreakRecord(111, false, false, Misses: 51, IsWalkOff: true),
                new ChartStageBreakRecord(100, true, false, "Perfect Game", "SSS+"),
                new ChartStageBreakRecord(100, true, false, "Perfect Game"),
                new ChartStageBreakRecord(99, false, false)
            }, 2, 4));

        JsonApproval.AssertWireShape(
            """
            {
              "total": 7,
              "life": 4,
              "walk": 1,
              "pass": 2,
              "unplaced": 2,
              "finished": 4,
              "yours": [
                51,
                86
              ],
              "pins": [
                {
                  "t": 30,
                  "n": 1,
                  "from": 30,
                  "to": 30,
                  "cause": "walk",
                  "cmds": []
                },
                {
                  "t": 50,
                  "n": 2,
                  "from": 50,
                  "to": 50,
                  "cause": "life",
                  "cmds": []
                },
                {
                  "t": 50,
                  "n": 2,
                  "from": 50,
                  "to": 50,
                  "cause": "pass",
                  "cmds": [
                    "Pass_Plate_PG",
                    "Pass_Grade_SSS\u002B"
                  ]
                },
                {
                  "t": 51,
                  "n": 1,
                  "from": 51,
                  "to": 51,
                  "cause": "life",
                  "cmds": []
                },
                {
                  "t": 86,
                  "n": 1,
                  "from": 86,
                  "to": 86,
                  "cause": "life",
                  "cmds": []
                }
              ]
            }
            """, await Breaks());
    }

    [Fact]
    [Trait("Verifies", "STEPS-019")]
    public async Task AStepChartWithoutMarkersAnswersNothing()
    {
        StepsAre(StepChartVisibility.StepsOnly);

        JsonApproval.AssertWireShape(
            """
            {
              "total": 0,
              "life": 0,
              "walk": 0,
              "pass": 0,
              "unplaced": 0,
              "finished": 0,
              "yours": [],
              "pins": []
            }
            """, await Breaks());
    }
}
