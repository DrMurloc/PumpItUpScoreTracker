using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Bunit;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Domain.Models;
using ScoreTracker.Domain.Records;
using ScoreTracker.PlayerProgress.Contracts.Queries;
using ScoreTracker.HomePage.Contracts;
using ScoreTracker.ScoreLedger.Contracts.Queries;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web.Components.HomeWidgets;
using ScoreTracker.Web.Services.HomeDashboard;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class FolderLevelsWidgetTests : ComponentTestBase
{
    private readonly Mock<IMediator> _mediator = new();
    private readonly Guid _me = Guid.NewGuid();
    private readonly List<Chart> _charts = new();
    private readonly List<RecordedPhoenixScore> _scores = new();
    private MixEnum _page = MixEnum.Phoenix;

    public FolderLevelsWidgetTests()
    {
        CurrentUser.SetupGet(c => c.IsLoggedIn).Returns(true);
        CurrentUser.SetupGet(c => c.User)
            .Returns(new User(_me, "Me", true, null, new Uri("https://piu.test/me.png"), null));

        _mediator.Setup(m => m.Send(It.IsAny<GetChartsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => _charts.ToArray());
        _mediator.Setup(m => m.Send(It.IsAny<GetPhoenixRecordsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => _scores.ToArray());
        _mediator.Setup(m => m.Send(It.IsAny<GetPlayerStatsQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PlayerStatsRecord(_me, 5000, 26, 100, 0, 0, 868, 900000, 21.5,
                852, 900000, 21.3, 774, 880000, 19.9, 20.61, 21.34, 19.87));
        Services.AddSingleton(_mediator.Object);
        this.RenderInteractive();
    }

    private void GivenFolder(ChartTypeCategory category, int level, int size, params int[] scores)
    {
        var type = category.TypeOn(_page);
        for (var i = 0; i < size; i++)
        {
            var chart = new Chart(Guid.NewGuid(), _page,
                new Song(Name.From($"Song {type}{level}-{i}"), SongType.Arcade,
                    new Uri("https://piu.test/s.png"), TimeSpan.FromMinutes(2), Name.From("Artist"), null),
                type, DifficultyLevel.From(level), _page, null, null);
            _charts.Add(chart);
            if (i < scores.Length)
                _scores.Add(new RecordedPhoenixScore(chart.Id, PhoenixScore.From(scores[i]),
                    PhoenixPlate.FairGame, false, DateTimeOffset.UnixEpoch));
        }
    }

    private IRenderedComponent<FolderLevelsWidget> Render(string sizePreset,
        params (ChartTypeCategory Type, int Level)[] folders)
    {
        var config = new FolderLevelsConfig
        {
            Folders = folders.Select(f => new FolderLevelsTarget { Type = f.Type, Level = f.Level }).ToList()
        };
        var widget = new HomePageWidgetRecord(Guid.NewGuid(), "folder-levels", null, 0, sizePreset,
            WidgetConfigJson.Write(config), 1);
        return RenderComponent<FolderLevelsWidget>(p => p
            .Add(w => w.Widget, widget)
            .Add(w => w.EffectiveMix, _page));
    }

    [Fact]
    [Trait("Verifies", "PROGWID-013")]
    public void ARiseFolderIsDrawnWithRisesBubbleAndRisesLetter()
    {
        _page = MixEnum.Rise;
        GivenFolder(ChartTypeCategory.Double, 16, 4, 960000, 960000, 960000, 960000);

        var cut = Render("2x2", (ChartTypeCategory.Double, 16));

        Assert.EndsWith("/Phoenix2/hdb16.png", cut.Find(".dash-fl-row-name img").GetAttribute("src"));
        Assert.Equal("S", cut.Find(".dash-fl-row-grade").TextContent);
    }

    [Fact]
    [Trait("Verifies", "FOLDER-005")]
    [Trait("Verifies", "PROGWID-013")]
    public void OneByOneGivesASingleFolderTheWholeCell()
    {
        GivenFolder(ChartTypeCategory.Single, 22, 10, 930000, 930000, 930000, 930000, 930000);

        var cut = Render("1x1", (ChartTypeCategory.Single, 22));

        Assert.Single(cut.FindAll(".dash-fl-hero"));
        Assert.Contains("AA+", cut.Markup);
        Assert.Contains("50% complete", cut.Markup);
        Assert.Contains("5 to Folder Lamp", cut.Markup);
        Assert.Equal("S22", cut.Find(".dash-fl-hero img").GetAttribute("alt"));
    }

    [Fact]
    [Trait("Verifies", "PROGWID-013")]
    public void TwoByOneStacksARowPerFolderWithoutTicks()
    {
        GivenFolder(ChartTypeCategory.Single, 22, 10, 930000, 930000, 930000, 930000, 930000, 930000);
        GivenFolder(ChartTypeCategory.Double, 18, 4, 990000, 990000);

        var cut = Render("2x1", (ChartTypeCategory.Single, 22), (ChartTypeCategory.Double, 18));

        Assert.Equal(2, cut.FindAll(".dash-fl-row").Count);
        Assert.Empty(cut.FindAll(".fl-tick"));
    }

    [Fact]
    [Trait("Verifies", "PROGWID-013")]
    public void TwoRowsAreEnoughToCutTheTierTicksIn()
    {
        GivenFolder(ChartTypeCategory.Single, 22, 10, 930000);

        var cut = Render("2x2", (ChartTypeCategory.Single, 22));

        Assert.Equal(4, cut.FindAll(".fl-tick").Count);
    }

    [Fact]
    [Trait("Verifies", "PROGWID-013")]
    public void TheCompactSizeDropsChartCountsAndEverythingTallerKeepsThem()
    {
        GivenFolder(ChartTypeCategory.Single, 22, 10, 930000, 930000);

        var compact = Render("2x1", (ChartTypeCategory.Single, 22));
        var tall = Render("2x2", (ChartTypeCategory.Single, 22));

        Assert.Empty(compact.FindAll(".dash-fl-row-count"));
        Assert.Contains("2 of 10", tall.Markup);
    }

    [Theory]
    [InlineData("1x1", 1)]
    [InlineData("2x1", 2)]
    [InlineData("2x2", 4)]
    [InlineData("2x3", 7)]
    [Trait("Verifies", "PROGWID-012")]
    public void EachSizeShowsExactlyAsManyFoldersAsItHoldsRoomFor(string sizePreset, int capacity)
    {
        var targets = Enumerable.Range(16, 10)
            .Select(level => (ChartTypeCategory.Single, level)).ToArray();
        foreach (var (_, level) in targets) GivenFolder(ChartTypeCategory.Single, level, 4, 930000);

        var cut = Render(sizePreset, targets);

        var shown = sizePreset == "1x1"
            ? cut.FindAll(".dash-fl-hero").Count
            : cut.FindAll(".dash-fl-row").Count;
        Assert.Equal(capacity, shown);
    }

    [Fact]
    [Trait("Verifies", "PROGWID-012")]
    public void AFreshWidgetFillsItselfAroundYourCompetitiveLevel()
    {
        for (var level = 15; level <= 25; level++)
        {
            GivenFolder(ChartTypeCategory.Single, level, 4, 930000);
            GivenFolder(ChartTypeCategory.Double, level, 4, 930000);
        }

        var cut = Render("2x2");

        Assert.Equal(4, cut.FindAll(".dash-fl-row").Count);
        Assert.Contains("S21", cut.Markup);
        Assert.Contains("D19", cut.Markup);
        Assert.Contains("S22", cut.Markup);
        Assert.Contains("D20", cut.Markup);
    }

    [Fact]
    [Trait("Verifies", "FOLDER-005")]
    [Trait("Verifies", "PROGWID-013")]
    public void ALampedFolderSaysSoInsteadOfShowingAHundredPercent()
    {
        GivenFolder(ChartTypeCategory.Single, 24, 3, 880000, 890000, 900000);

        var cut = Render("2x1", (ChartTypeCategory.Single, 24));

        Assert.Contains("Folder Lamp", cut.Markup);
        Assert.DoesNotContain("100% complete", cut.Markup);
    }

    [Fact]
    [Trait("Verifies", "PROGWID-012")]
    public void AFolderWithNoChartsInTheMixIsDroppedRatherThanRenderedEmpty()
    {
        GivenFolder(ChartTypeCategory.Single, 22, 4, 930000);

        var cut = Render("2x1", (ChartTypeCategory.Single, 22), (ChartTypeCategory.Single, 26));

        Assert.Single(cut.FindAll(".dash-fl-row"));
    }

    [Fact]
    [Trait("Verifies", "PROGWID-012")]
    public void AMixWithNoChartsAtAllStillAsksForFolders()
    {
        var cut = Render("2x1");

        Assert.Contains("Pick the folders you're working on.", cut.Markup);
    }

    [Fact]
    [Trait("Verifies", "FOLDER-005")]
    [Trait("Verifies", "PROGWID-013")]
    public void AnUntouchedFolderShowsNoGradeRatherThanAnF()
    {
        GivenFolder(ChartTypeCategory.Single, 25, 8);

        var cut = Render("2x1", (ChartTypeCategory.Single, 25));

        Assert.Contains("0% complete", cut.Markup);
        Assert.Contains("var(--unplayed-grade)", cut.Markup);
    }
}
