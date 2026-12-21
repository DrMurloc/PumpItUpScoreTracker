using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Identity.Contracts.Queries;
using ScoreTracker.OfficialMirror.Contracts.Queries;
using ScoreTracker.ScoreLedger.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web.Controllers.Api.V2;
using ScoreTracker.Web.Dtos.ApiV2;

namespace ScoreTracker.Tests.Api;

public sealed class V2PlayerApiShapeTests
{
    private readonly Mock<IMediator> _mediator = new();
    private readonly PlayersController _controller;

    public V2PlayerApiShapeTests()
    {
        var currentUser = new Mock<ICurrentUserAccessor>();
        currentUser.SetupGet(c => c.User).Returns(ApiTestData.PublicUser);
        _controller = new PlayersController(_mediator.Object, currentUser.Object, ApiTestClock.Accessor)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { Request = { Scheme = "https", Host = new HostString("piu") } }
            }
        };
        _mediator.Setup(m => m.Send(It.IsAny<GetChartsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { ApiTestData.Chart1 });
    }

    private void SetupScores(params RecordedPhoenixScore[] scores)
    {
        _mediator.Setup(m => m.Send(It.IsAny<GetPhoenixRecordsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(scores);
    }

    [Fact]
    [Trait("Verifies", "SCOREAPI-001")]
    [Trait("Verifies", "SCOREAPI-002")]
    public async Task ScorePageCarriesTheScoringModelAndJudgmentCounts()
    {
        SetupScores(new RecordedPhoenixScore(ApiTestData.ChartId1, PhoenixScore.From(978210),
            PhoenixPlate.MarvelousGame, false, ApiTestData.Date1, "officialImport",
            new JudgementCounts(1013, 4, 0, 0, 1, 1016)));

        var result = await _controller.GetScores("me", "Phoenix");

        var page = Assert.IsType<PlayerScorePageDto>(Assert.IsType<JsonResult>(result).Value);
        Assert.Equal("Phoenix", page.Mix);
        Assert.Equal("phoenix", page.ScoringModel);
        var row = Assert.Single(page.Data);
        Assert.Equal(978210, row.Score);
        Assert.Equal("Marvelous Game", row.Plate);
        Assert.Equal(1013, row.Judgments!.Perfects);
        Assert.Equal(1, row.Judgments.Misses);
        Assert.Equal(1016, row.Judgments.MaxCombo);
    }

    [Fact]
    [Trait("Verifies", "GHOST-005")]
    [Trait("Verifies", "SCOREAPI-002")]
    public async Task AScoreOnAGhostChartIsListedAndWorthNoPumbility()
    {
        _mediator.Setup(m => m.Send(It.Is<GetChartsQuery>(q => q.IncludeGhosts), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { ApiTestData.Chart1 with { Mix = MixEnum.Rise, IsGhost = true } });
        _mediator.Setup(m => m.Send(It.Is<GetPhoenixRecordsQuery>(q => q.IncludeGhosts), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                new RecordedPhoenixScore(ApiTestData.ChartId1, PhoenixScore.From(962000), PhoenixPlate.SuperbGame,
                    false, ApiTestData.Date1)
            });

        var result = await _controller.GetScores("me", "Rise");

        var page = Assert.IsType<PlayerScorePageDto>(Assert.IsType<JsonResult>(result).Value);
        var row = Assert.Single(page.Data);
        Assert.Equal(962000, row.Score);
        Assert.Null(row.Pumbility);
    }

    [Fact]
    [Trait("Verifies", "SCOREAPI-002")]
    public async Task AnUnsolvableComboReportsNullBesideTheCounts()
    {
        SetupScores(new RecordedPhoenixScore(ApiTestData.ChartId1, PhoenixScore.From(978210),
            PhoenixPlate.MarvelousGame, false, ApiTestData.Date1, "officialImport",
            new JudgementCounts(1013, 4, 0, 0, 1)));

        var result = await _controller.GetScores("me", "Phoenix");

        var page = Assert.IsType<PlayerScorePageDto>(Assert.IsType<JsonResult>(result).Value);
        var judgments = Assert.Single(page.Data).Judgments!;
        Assert.Equal(1013, judgments.Perfects);
        Assert.Null(judgments.MaxCombo);
    }

    [Fact]
    [Trait("Verifies", "SCOREAPI-002")]
    public async Task ScoreWithoutJudgmentsReportsNullRatherThanZeros()
    {
        SetupScores(new RecordedPhoenixScore(ApiTestData.ChartId1, PhoenixScore.From(978210),
            PhoenixPlate.MarvelousGame, false, ApiTestData.Date1, "csv"));

        var result = await _controller.GetScores("me", "Phoenix");

        var page = Assert.IsType<PlayerScorePageDto>(Assert.IsType<JsonResult>(result).Value);
        Assert.Null(Assert.Single(page.Data).Judgments);
    }

    [Fact]
    [Trait("Verifies", "APICONV-006")]
    public async Task LegacyMixReportsTheLegacyScoringModel()
    {
        SetupScores();

        var result = await _controller.GetScores("me", "FiestaEx");

        var page = Assert.IsType<PlayerScorePageDto>(Assert.IsType<JsonResult>(result).Value);
        Assert.Equal("legacy", page.ScoringModel);
    }

    [Fact]
    [Trait("Verifies", "SCOREAPI-002")]
    public async Task LegacyMixScoresCarryNoPumbilityRatherThanThrowing()
    {
        SetupScores(new RecordedPhoenixScore(ApiTestData.ChartId1, PhoenixScore.From(874350),
            null, false, ApiTestData.Date1, "manual"));

        var result = await _controller.GetScores("me", "FiestaEx");

        var page = Assert.IsType<PlayerScorePageDto>(Assert.IsType<JsonResult>(result).Value);
        Assert.Null(Assert.Single(page.Data).Pumbility);
    }

    [Fact]
    [Trait("Verifies", "SCOREAPI-003")]
    [Trait("Verifies", "SCOREAPI-004")]
    public async Task RecordedAfterExcludesOlderRecords()
    {
        SetupScores(
            new RecordedPhoenixScore(ApiTestData.ChartId1, PhoenixScore.From(900000), PhoenixPlate.FairGame,
                false, ApiTestData.Date1),
            new RecordedPhoenixScore(ApiTestData.ChartId1, PhoenixScore.From(978210), PhoenixPlate.MarvelousGame,
                false, ApiTestData.Date2));

        var result = await _controller.GetScores("me", "Phoenix",
            recordedAfter: ApiTestData.Date1.AddDays(1));

        var page = Assert.IsType<PlayerScorePageDto>(Assert.IsType<JsonResult>(result).Value);
        Assert.Equal(ApiTestData.Date2, Assert.Single(page.Data).RecordedAt);
    }

    [Fact]
    [Trait("Verifies", "SCOREAPI-003")]
    public async Task ChartIdsNarrowsToTheListedCharts()
    {
        _mediator.Setup(m => m.Send(It.IsAny<GetChartsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { ApiTestData.Chart1, ApiTestData.Chart2 });
        SetupScores(
            new RecordedPhoenixScore(ApiTestData.ChartId1, PhoenixScore.From(900000), PhoenixPlate.FairGame,
                false, ApiTestData.Date1),
            new RecordedPhoenixScore(ApiTestData.ChartId2, PhoenixScore.From(978210), PhoenixPlate.MarvelousGame,
                false, ApiTestData.Date2));

        var result = await _controller.GetScores("me", "Phoenix", chartIdsValue: $"{ApiTestData.ChartId2},");

        var page = Assert.IsType<PlayerScorePageDto>(Assert.IsType<JsonResult>(result).Value);
        Assert.Equal(ApiTestData.ChartId2, Assert.Single(page.Data).ChartId);
    }

    [Fact]
    [Trait("Verifies", "SCOREAPI-003")]
    public async Task AChartIdThatIsNotAGuidIs400()
    {
        var result = await _controller.GetScores("me", "Phoenix", chartIdsValue: $"{ApiTestData.ChartId1},not-a-chart");

        var problem = Assert.IsType<ProblemDetails>(Assert.IsType<ObjectResult>(result).Value);
        Assert.Equal(StatusCodes.Status400BadRequest, problem.Status);
        Assert.Equal("https://piuscores.arroweclip.se/errors/invalid-chart-id", problem.Type);
    }

    [Fact]
    [Trait("Verifies", "SCOREAPI-003")]
    public async Task MoreThanFiftyChartIdsIs400()
    {
        var ids = string.Join(",", Enumerable.Range(0, PlayersController.MaxChartIds + 1).Select(_ => Guid.NewGuid()));

        var result = await _controller.GetScores("me", "Phoenix", chartIdsValue: ids);

        var problem = Assert.IsType<ProblemDetails>(Assert.IsType<ObjectResult>(result).Value);
        Assert.Equal("https://piuscores.arroweclip.se/errors/too-many-chart-ids", problem.Type);
    }

    [Fact]
    [Trait("Verifies", "APICONV-009")]
    [Trait("Verifies", "SCOREAPI-003")]
    public async Task TheChartTypeFilterIsAUnion()
    {
        _mediator.Setup(m => m.Send(It.IsAny<GetChartsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { ApiTestData.Chart1, ApiTestData.Chart2 });
        SetupScores(
            new RecordedPhoenixScore(ApiTestData.ChartId1, PhoenixScore.From(900000), PhoenixPlate.FairGame,
                false, ApiTestData.Date1),
            new RecordedPhoenixScore(ApiTestData.ChartId2, PhoenixScore.From(978210), PhoenixPlate.MarvelousGame,
                false, ApiTestData.Date2));

        var both = await _controller.GetScores("me", "Phoenix", chartTypeValues: new[] { "Single,Double" });
        var doubles = await _controller.GetScores("me", "Phoenix", chartTypeValues: new[] { "Double" });

        Assert.Equal(2, Assert.IsType<PlayerScorePageDto>(Assert.IsType<JsonResult>(both).Value).Data.Length);
        Assert.Equal(ApiTestData.ChartId2,
            Assert.Single(Assert.IsType<PlayerScorePageDto>(Assert.IsType<JsonResult>(doubles).Value).Data).ChartId);
    }

    [Fact]
    [Trait("Verifies", "APICONV-009")]
    public async Task AChartTypeThatIsNotANameIs400()
    {
        var result = await _controller.GetScores("me", "Phoenix", chartTypeValues: new[] { "1" });

        var problem = Assert.IsType<ProblemDetails>(Assert.IsType<ObjectResult>(result).Value);
        Assert.Equal("https://piuscores.arroweclip.se/errors/invalid-chart-type", problem.Type);
    }

    [Fact]
    [Trait("Verifies", "APIAUTH-006")]
    public async Task AnotherPlayersIdIs404NotForbidden()
    {
        var result = await _controller.GetScores(ApiTestData.PrivateUserId.ToString(), "Phoenix");

        var problem = Assert.IsType<ProblemDetails>(Assert.IsType<ObjectResult>(result).Value);
        Assert.Equal(StatusCodes.Status404NotFound, problem.Status);
    }

    [Fact]
    [Trait("Verifies", "SHARE-010")]
    public async Task ProfileCarriesOneGameTagNotOnePerMix()
    {
        _mediator.Setup(m => m.Send(It.IsAny<GetUserByIdQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(ApiTestData.PublicUser);
        _mediator.Setup(m => m.Send(It.Is<GetLinkedOfficialPlayerTagQuery>(q => q.Mix == MixEnum.Phoenix2),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync("MURLOC#8065");

        var result = await _controller.GetPlayer("me");

        var dto = Assert.IsType<PlayerV2Dto>(Assert.IsType<JsonResult>(result).Value);
        Assert.Equal("MURLOC#8065", dto.GameTag);
        Assert.Equal(ApiTestData.PublicUserId, dto.UserId);
    }

    [Fact]
    [Trait("Verifies", "SHARE-010")]
    public async Task PrivatePlayerKeepsTheirNameAndIsFlaggedAsPrivate()
    {
        var currentUser = new Mock<ICurrentUserAccessor>();
        currentUser.SetupGet(c => c.User).Returns(ApiTestData.PrivateUser);
        var controller = new PlayersController(_mediator.Object, currentUser.Object, ApiTestClock.Accessor)
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() }
        };
        _mediator.Setup(m => m.Send(It.IsAny<GetUserByIdQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(ApiTestData.PrivateUser);

        var result = await controller.GetPlayer("me");

        var dto = Assert.IsType<PlayerV2Dto>(Assert.IsType<JsonResult>(result).Value);
        Assert.Equal("HiddenPlayer", dto.Username);
        Assert.False(dto.IsPublic);
    }

    [Fact]
    [Trait("Verifies", "SCOREAPI-006")]
    [Trait("Verifies", "SCOREAPI-007")]
    public async Task JournalCarriesEveryPlayNotJustRecords()
    {
        _mediator.Setup(m => m.Send(It.IsAny<GetPlayerJournalQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                new ScoreJournalEntry(ApiTestData.Date2, ScoreJournalEntry.OfficialImportSource,
                    ApiTestData.PublicUserId, ApiTestData.ChartId1, PhoenixScore.From(978210),
                    PhoenixPlate.MarvelousGame, false, MixEnum.Phoenix, null,
                    new JudgementCounts(1013, 4, 0, 0, 1), false)
            });

        var result = await _controller.GetJournal("me", "Phoenix");

        var page = Assert.IsType<CursorPageDto<JournalEntryDto>>(Assert.IsType<JsonResult>(result).Value);
        var row = Assert.Single(page.Data);
        Assert.False(row.IsBest);
        Assert.False(row.IsStageBroken);
        Assert.Equal(1013, row.Judgments!.Perfects);
        Assert.Null(page.Total);
    }

    [Fact]
    [Trait("Verifies", "SCOREAPI-007")]
    public async Task JournalCarriesAStageBreakFlaggedAndScoreless()
    {
        _mediator.Setup(m => m.Send(It.IsAny<GetPlayerJournalQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                new ScoreJournalEntry(ApiTestData.Date2, ScoreJournalEntry.OfficialImportSource,
                    ApiTestData.PublicUserId, ApiTestData.ChartId1, null, null, true, MixEnum.Phoenix2, null,
                    new JudgementCounts(134, 2, 0, 0, 70), false, IsStageBroken: true)
            });

        var result = await _controller.GetJournal("me", "Phoenix2");

        var page = Assert.IsType<CursorPageDto<JournalEntryDto>>(Assert.IsType<JsonResult>(result).Value);
        var row = Assert.Single(page.Data);
        Assert.True(row.IsStageBroken);
        Assert.True(row.IsBroken);
        Assert.False(row.IsBest);
        Assert.Null(row.Score);
        Assert.Null(row.LetterGrade);
        Assert.Null(row.Plate);
        Assert.Equal(70, row.Judgments!.Misses);
        Assert.Null(row.Judgments.MaxCombo);
    }
}
