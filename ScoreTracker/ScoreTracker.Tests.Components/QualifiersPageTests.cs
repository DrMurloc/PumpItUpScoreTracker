using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Bunit;
using MediatR;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.ChartIntelligence.Contracts.Queries;
using ScoreTracker.EventCompetition.Contracts;
using ScoreTracker.EventCompetition.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web.Components;
using ScoreTracker.Web.Services;
using Xunit;
using ChartType = ScoreTracker.SharedKernel.Enums.ChartType;
using QualifiersPage = ScoreTracker.Web.Pages.Competition.Qualifiers;

namespace ScoreTracker.Tests.Components;

public sealed class QualifiersPageTests : ComponentTestBase
{
    private static readonly Guid TournamentId = Guid.NewGuid();
    private readonly Mock<IMediator> _mediator = new();

    private static Chart BuildChart(string name, int level, ChartType type = ChartType.Double)
    {
        var song = new Song(name, SongType.Arcade, new Uri($"https://piu.test/{name}.png"),
            TimeSpan.FromMinutes(2), "Artist", null);
        return new Chart(Guid.NewGuid(), MixEnum.Phoenix, song, type, DifficultyLevel.From(level),
            MixEnum.Phoenix, null, null);
    }

    private static QualifiersConfiguration Config(IEnumerable<Chart> charts, int playCount = 2,
        string scoringType = "Phoenix") =>
        new(charts, new Dictionary<Guid, int>(), Name.From(scoringType), 0, playCount, null, false);

    private readonly Mock<IDateTimeOffsetAccessor> _clock = new();
    private readonly Mock<IAdminNotificationClient> _notifications = new();
    private readonly Mock<IFileUploadClient> _fileUpload = new();

    public QualifiersPageTests()
    {
        _clock.SetupGet(c => c.Now).Returns(new DateTimeOffset(2026, 2, 8, 12, 0, 0, TimeSpan.Zero));
        Services.AddSingleton(_clock.Object);
        Services.AddSingleton(_notifications.Object);
        Services.AddSingleton(_fileUpload.Object);
        _mediator.Setup(m => m.Send(It.IsAny<GetChartScoringLevelsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<Guid, double>());
        Services.AddScoped<ChartScoringLevels>();
    }

    private void GivenBoard(QualifierBoard board)
    {
        _mediator.Setup(m => m.Send(It.IsAny<GetQualifiersBoardQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(board);
        _mediator.Setup(m => m.Send(It.IsAny<GetTournamentRolesQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<UserTournamentRole>());
        Services.AddSingleton(_mediator.Object);
    }

    private IRenderedComponent<QualifiersPage> Render()
    {
        this.RenderInteractive();
        return RenderComponent<QualifiersPage>(p => p.Add(x => x.TournamentId, TournamentId));
    }

    [Fact]
    [Trait("Verifies", "QUAL-002")]
    public void TheChartPoolRendersWhenSignedOut()
    {
        var charts = new[] { BuildChart("Alpha", 22), BuildChart("Beta", 23) };
        GivenBoard(new QualifierBoard(Config(charts), Name.From("Test Cup"),
            Array.Empty<QualifierEntry>(), Array.Empty<Name>(), null, false, false, Array.Empty<Guid>()));

        var page = Render();

        Assert.Equal(2, page.FindAll(".qual-card").Count);
        Assert.Contains("Alpha", page.Markup);
        Assert.Contains("Beta", page.Markup);
    }

    [Fact]
    [Trait("Verifies", "QUAL-006")]
    public void SignedOutSeesAPromptToStartRatherThanAStanding()
    {
        var charts = new[] { BuildChart("Alpha", 22) };
        GivenBoard(new QualifierBoard(Config(charts), Name.From("Test Cup"),
            Array.Empty<QualifierEntry>(), Array.Empty<Name>(), null, false, false, Array.Empty<Guid>()));

        var page = Render();

        Assert.NotEmpty(page.FindAll(".qual-you-empty"));
        Assert.Empty(page.FindAll(".qual-you-place"));
    }

    [Fact]
    [Trait("Verifies", "QUAL-005")]
    public void TheBoardCarriesAChipPerCountingPlay()
    {
        var chartA = BuildChart("Alpha", 22);
        var chartB = BuildChart("Beta", 23);
        var entry = new QualifierEntry(Name.From("player"), true, 2400.5, new[]
        {
            new QualifierPlay(chartA, 990000, 1300.25, SubmissionSource.Manual),
            new QualifierPlay(chartB, 985000, 1100.25, SubmissionSource.OfficialImport)
        });
        GivenBoard(new QualifierBoard(Config(new[] { chartA, chartB }), Name.From("Test Cup"),
            new[] { entry }, Array.Empty<Name>(), null, false, false, Array.Empty<Guid>()));

        var page = Render();

        Assert.Equal(2, page.FindAll(".qual-chip").Count);
        Assert.Contains("2,400.50", page.Markup);
    }

    [Fact]
    [Trait("Verifies", "QUAL-005")]
    public void RawScoreScoringPrintsWholeNumbersWithSeparators()
    {
        var chart = BuildChart("Alpha", 22);
        var entry = new QualifierEntry(Name.From("player"), true, 2986671, new[]
        {
            new QualifierPlay(chart, 996770, 996770, SubmissionSource.Manual)
        });
        GivenBoard(new QualifierBoard(Config(new[] { chart }, scoringType: "Score"),
            Name.From("Test Cup"), new[] { entry }, Array.Empty<Name>(), null, false, false,
            Array.Empty<Guid>()));

        var page = Render();

        Assert.Contains("2,986,671", page.Markup);
        Assert.DoesNotContain("2,986,671.00", page.Markup);
        Assert.Contains("996,770", page.Find(".qual-chip-rating").TextContent);
    }

    [Fact]
    [Trait("Verifies", "QUAL-005")]
    public void RatingScoringKeepsTwoDecimalsBecauseTheySeparatePeople()
    {
        var chart = BuildChart("Alpha", 22);
        var entry = new QualifierEntry(Name.From("player"), true, 2547.04, new[]
        {
            new QualifierPlay(chart, 990000, 1319.04, SubmissionSource.Manual)
        });
        GivenBoard(new QualifierBoard(Config(new[] { chart }), Name.From("Test Cup"),
            new[] { entry }, Array.Empty<Name>(), null, false, false, Array.Empty<Guid>()));

        var page = Render();

        Assert.Contains("2,547.04", page.Markup);
        Assert.Contains("1,319.04", page.Find(".qual-chip-rating").TextContent);
    }

    [Fact]
    [Trait("Verifies", "QUAL-009")]
    public void SignedOutMustNameThemselvesBeforeSubmitting()
    {
        var chart = BuildChart("Alpha", 22);
        GivenBoard(new QualifierBoard(Config(new[] { chart }), Name.From("Test Cup"),
            Array.Empty<QualifierEntry>(), Array.Empty<Name>(), null, false, false, Array.Empty<Guid>()));

        var page = Render();

        Assert.NotEmpty(page.FindAll(".qual-you-empty input"));
        Assert.True(page.Find(".qual-you-empty button").HasAttribute("disabled"));
    }

    [Fact]
    [Trait("Verifies", "QUAL-013")]
    public async Task NotEvenAnOrganizerSeesAPhotoHereWhereverThePageCouldGetOne()
    {
        var chart = BuildChart("Alpha", 22);
        var photo = new Uri("https://piu.test/qualifiers/secret-shot.png");
        var entry = new QualifierEntry(Name.From("player"), true, 1300.25, new[]
        {
            new QualifierPlay(chart, 990000, 1300.25, SubmissionSource.Manual)
        });
        GivenBoard(new QualifierBoard(Config(new[] { chart }), Name.From("Test Cup"),
            new[] { entry }, Array.Empty<Name>(), null, false, false, Array.Empty<Guid>()));
        CurrentUser.SetupGet(c => c.IsLoggedIn).Returns(true);
        CurrentUser.SetupGet(c => c.IsLoggedInAsAdmin).Returns(true);
        CurrentUser.SetupGet(c => c.User).Returns(Owner);
        _mediator.Setup(m => m.Send(It.IsAny<GetQualifiersAdminQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new QualifierAdminView(Config(new[] { chart }), Name.From("Test Cup"),
                new[] { new QualifierAdminEntry(entry.UserName, true, entry.Total, _clock.Object.Now, new[] { new QualifierAdminPlay(chart, 990000, 1300.25, SubmissionSource.Manual, photo, _clock.Object.Now) }) },
                Array.Empty<Name>(), Array.Empty<QualifierDuplicateGroup>()));

        var page = Render();
        await page.Find("[aria-label='Show Submissions']").ClickAsync(new MouseEventArgs());

        Assert.Contains("Alpha", page.Find(".qual-breakdown").TextContent);
        Assert.DoesNotContain("secret-shot", page.Markup);
        _mediator.Verify(m => m.Send(It.IsAny<GetQualifiersAdminQuery>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "QUAL-005")]
    public void EntrantsWithoutScoresSitBelowTheLadderRatherThanHoldingARank()
    {
        var chart = BuildChart("Alpha", 22);
        GivenBoard(new QualifierBoard(Config(new[] { chart }), Name.From("Test Cup"),
            Array.Empty<QualifierEntry>(), new[] { Name.From("registered-only") }, null, false, false, Array.Empty<Guid>()));

        var page = Render();

        var unscored = page.Find(".qual-unscored");
        Assert.Contains("registered-only", unscored.TextContent);
        Assert.Empty(page.FindAll(".olb-rank-card"));
    }

    [Fact]
    [Trait("Verifies", "QUAL-007")]
    public void TheLegendOnlyNamesStatesThatAreOnScreen()
    {
        var charts = new[] { BuildChart("Alpha", 22), BuildChart("Beta", 23) };
        GivenBoard(new QualifierBoard(Config(charts), Name.From("Test Cup"),
            Array.Empty<QualifierEntry>(), Array.Empty<Name>(), null, false, false, Array.Empty<Guid>()));

        var page = Render();

        var legend = page.FindAll(".qual-legend span");
        Assert.Single(legend);
        Assert.Empty(page.FindAll(".qual-legend-counting"));
    }

    [Fact]
    [Trait("Verifies", "QUAL-008")]
    public void ASuggestedChartIsPaintedAndAppearsInTheLegend()
    {
        var suggestedChart = BuildChart("Alpha", 22);
        var plainChart = BuildChart("Beta", 23);
        GivenBoard(new QualifierBoard(Config(new[] { suggestedChart, plainChart }), Name.From("Test Cup"),
            Array.Empty<QualifierEntry>(), Array.Empty<Name>(), null, false, false,
            new[] { suggestedChart.Id }));

        var page = Render();

        Assert.Single(page.FindAll(".qual-card-suggested"));
        Assert.Single(page.FindAll(".qual-legend-suggested"));
        Assert.Single(page.FindAll(".qual-card-untouched"));
    }

    [Fact]
    [Trait("Verifies", "QUAL-008")]
    public void ASuggestionNeverOutranksAScoreYouAlreadyPosted()
    {
        var chart = BuildChart("Alpha", 22);
        var standing = new QualifierStanding(Name.From("player"), 1, 1, 1300.25, null, null);
        var entry = new QualifierEntry(Name.From("player"), true, 1300.25, new[]
        {
            new QualifierPlay(chart, 990000, 1300.25, SubmissionSource.Manual)
        });
        GivenBoard(new QualifierBoard(Config(new[] { chart }), Name.From("Test Cup"),
            new[] { entry }, Array.Empty<Name>(), standing, false, false, new[] { chart.Id }));

        var page = Render();

        Assert.Single(page.FindAll(".qual-card-counting"));
        Assert.Empty(page.FindAll(".qual-card-suggested"));
    }

    [Fact]
    [Trait("Verifies", "QUAL-003")]
    public void AClosedEventSaysSoInsteadOfHidingTheAction()
    {
        var chart = BuildChart("Alpha", 22);
        GivenBoard(new QualifierBoard(Config(new[] { chart }), Name.From("Test Cup"),
            Array.Empty<QualifierEntry>(), Array.Empty<Name>(), null, false, true, Array.Empty<Guid>()));

        var page = Render();

        Assert.NotEmpty(page.FindAll(".qual-closed"));
        Assert.Empty(page.FindAll(".qual-clock"));
        Assert.Empty(page.FindAll(".qual-you"));
    }

    [Fact]
    public void ABigPoolDropsToTheDenseTileFloor()
    {
        var charts = Enumerable.Range(1, 13).Select(i => BuildChart($"Chart{i}", 20 + i % 4)).ToArray();
        GivenBoard(new QualifierBoard(Config(charts, 8), Name.From("Big Cup"),
            Array.Empty<QualifierEntry>(), Array.Empty<Name>(), null, false, false, Array.Empty<Guid>()));

        var page = Render();

        Assert.Equal(13, page.FindAll(".qual-card").Count);
        Assert.NotEmpty(page.FindAll(".qual-pool-many"));
    }

    [Fact]
    public void ASmallPoolKeepsTheRoomierTileFloor()
    {
        var charts = Enumerable.Range(1, 4).Select(i => BuildChart($"Chart{i}", 22)).ToArray();
        GivenBoard(new QualifierBoard(Config(charts), Name.From("Test Cup"),
            Array.Empty<QualifierEntry>(), Array.Empty<Name>(), null, false, false, Array.Empty<Guid>()));

        var page = Render();

        Assert.Empty(page.FindAll(".qual-pool-many"));
    }

    [Fact]
    [Trait("Verifies", "QUAL-006")]
    public void TheStandingPanelPrintsThePlaceAndTheGapToTheRungAbove()
    {
        var chart = BuildChart("Alpha", 22);
        var standing = new QualifierStanding(Name.From("chezmix"), 4, 5, 1206.89, 1141.30,
            Name.From("LIGHTW8"));
        GivenBoard(new QualifierBoard(Config(new[] { chart }), Name.From("Test Cup"),
            Array.Empty<QualifierEntry>(), Array.Empty<Name>(), standing, false, false, Array.Empty<Guid>()));

        var page = Render();

        Assert.Equal("4", page.Find(".qual-you-place").TextContent.Trim());
        Assert.Contains("1,206.89", page.Find(".qual-you-total-value").TextContent);
        Assert.Contains("Need To Pass", page.Find(".qual-you-gap").TextContent);
        Assert.DoesNotContain("Leading The Field", page.Markup);
    }

    [Fact]
    [Trait("Verifies", "DETAILS-023")]
    public void ChartDetailsGoesThroughTheBoardsCharts()
    {
        ComponentFactories.AddStub<ChartDetailsDialog>();
        GivenBoard(new QualifierBoard(Config([BuildChart("Beta", 23), BuildChart("Alpha", 22)]), Name.From("Test Cup"), [], [], null, false, false, []));

        Assert.Equal(["Alpha", "Beta"], Render().Handed());
    }
}
