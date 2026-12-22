using AngleSharp.Dom;
using Bunit;
using MediatR;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Models.Titles;
using ScoreTracker.PlayerProgress.Contracts;
using ScoreTracker.PlayerProgress.Contracts.Queries;
using ScoreTracker.ScoreLedger.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web.Pages.Progress;
using ScoreTracker.Web.Services.Contracts;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class RiseTitlesPageTests : ComponentTestBase
{
    private static readonly Chart GuitarReverie = new(Guid.NewGuid(), MixEnum.Rise,
        new Song("Guitar Reverie", SongType.Remix, new Uri("https://piu.test/reverie.png"), TimeSpan.Zero,
            "Various Artists", null),
        ChartType.Single, 13, MixEnum.Rise, null, null, IsGhost: true);

    private readonly Mock<IMediator> _mediator = new();

    public RiseTitlesPageTests()
    {
        CurrentUser.Setup(c => c.IsLoggedIn).Returns(true);
        CurrentUser.Setup(c => c.User).Returns(new User(Guid.NewGuid(), "PlayerThree", true, null,
            new Uri("https://piu.test/p.png"), null));
        var settings = new Mock<IUiSettingsAccessor>();
        settings.Setup(s => s.GetSelectedMix()).ReturnsAsync(MixEnum.Rise);
        Services.AddSingleton(settings.Object);
        Services.AddSingleton(_mediator.Object);

        var pass = new RecordedPhoenixScore(GuitarReverie.Id, 720_000, null, false, DateTimeOffset.UnixEpoch);
        var progress = TitleLists.For(MixEnum.Rise)!.BuildProgress(
            new Dictionary<Guid, Chart> { [GuitarReverie.Id] = GuitarReverie }, new[] { pass }, new HashSet<Name>());
        _mediator.Setup(m => m.Send(It.IsAny<GetTitleProgressQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(progress);
        _mediator.Setup(m => m.Send(It.IsAny<GetTitleRarityQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new TitleRarityRecord(new Dictionary<Name, int>(), 100));
        _mediator.Setup(m => m.Send(It.IsAny<GetTitleHoldersQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new TitleHoldersRecord(Array.Empty<TitleHolder>(), 0));
        _mediator.Setup(m => m.Send(It.Is<GetChartsQuery>(q => q.IncludeGhosts), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { GuitarReverie });
        _mediator.Setup(m => m.Send(It.Is<GetPhoenixRecordsQuery>(q => q.IncludeGhosts), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { pass });
    }

    private static IElement Section(IRenderedComponent<Titles> page, string name) =>
        page.FindAll(".title-section").Single(s => s.QuerySelector("h2")!.TextContent == name);

    private static IElement Rail(IRenderedComponent<Titles> page, string name) =>
        page.FindAll(".title-rail").Single(r => r.QuerySelector(".title-rail-name")!.TextContent.Trim() == name);

    [Fact]
    [Trait("Verifies", "TITLE-010")]
    public void ASkillTrackCountsItsStagesAndEndsOnItsExpert()
    {
        var page = RenderComponent<Titles>();

        Assert.Equal(Enumerable.Range(1, 15).Select(n => n.ToString()).Append("EXPERT"),
            Rail(page, "RUN & STAIR S").QuerySelectorAll(".title-pip").Select(p => p.TextContent.Trim()));
        Assert.Equal(Enumerable.Range(1, 10).Select(n => n.ToString()).Append("EXPERT"),
            Rail(page, "MIX HD").QuerySelectorAll(".title-pip").Select(p => p.TextContent.Trim()));
    }

    [Fact]
    [Trait("Verifies", "TITLE-010")]
    public void TheTracksAndSpecialistAreRisesSkillSection()
    {
        var skill = Section(RenderComponent<Titles>(), "Skill");

        Assert.Equal(10, skill.QuerySelectorAll(".title-rail").Length);
        Assert.Equal("SPECIALIST", Assert.Single(skill.QuerySelectorAll(".title-badge")).TextContent.Trim());
    }

    [Fact]
    [Trait("Verifies", "TITLE-002")]
    [Trait("Verifies", "TITLE-019")]
    [Trait("Verifies", "TITLE-023")]
    public async Task ARungsDetailIsItsGhostChartWithYourScoreAndAsksForAnyClear()
    {
        this.RenderInteractive();
        var page = RenderComponent<Titles>();
        var rung = page.FindAll(".title-pip").Single(p => p.GetAttribute("title") == "[DRILL & JACK S] LV.1");

        Assert.Contains("earned", rung.ClassList);
        await rung.ClickAsync(new MouseEventArgs());

        Assert.Contains("Guitar Reverie", page.Find(".title-drawer .tier-chart-card.tier-chart-card-pass").TextContent);
        Assert.Contains("Any clear", page.Find(".title-chart-req").TextContent);
    }
}
