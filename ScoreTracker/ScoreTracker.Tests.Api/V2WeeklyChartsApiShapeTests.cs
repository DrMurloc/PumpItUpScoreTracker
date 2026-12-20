using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.WeeklyChallenge.Contracts.Queries;
using ScoreTracker.Web.Controllers.Api.V2;

namespace ScoreTracker.Tests.Api;

public sealed class V2WeeklyChartsApiShapeTests
{
    private readonly Mock<IMediator> _mediator = new();
    private readonly Mock<IUserRepository> _users = new();

    private WeeklyChartsController Controller()
    {
        return new WeeklyChartsController(_mediator.Object, _users.Object)
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() }
        };
    }

    [Fact]
    [Trait("Verifies", "WEEKLY-022")]
    public async Task AFullComboOnRiseReadsAsUltimateGame()
    {
        _mediator.Setup(m => m.Send(It.Is<GetWeeklyChartEntriesQuery>(q => q.Mix == MixEnum.Rise),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                new WeeklyTournamentEntry(ApiTestData.PublicUserId, ApiTestData.ChartId1, 991000,
                    PhoenixPlate.UltimateGame, false, null, 21.0)
            });
        _users.Setup(u => u.GetUsers(It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { ApiTestData.PublicUser });

        var result = await Controller().GetScores("Rise");

        JsonApproval.AssertWireShape("""
            {
              "data": [
                {
                  "chartId": "11111111-1111-1111-1111-111111111111",
                  "userId": "33333333-3333-3333-3333-333333333333",
                  "username": "VisiblePlayer",
                  "score": 991000,
                  "plate": "Ultimate Game",
                  "isBroken": false
                }
              ],
              "limit": 1,
              "total": 1,
              "next": null
            }
            """, result);
    }
}
