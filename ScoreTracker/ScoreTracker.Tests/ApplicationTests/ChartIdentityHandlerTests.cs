using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Moq;
using ScoreTracker.Catalog.Application;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Catalog.Contracts.Queries;
using ScoreTracker.Catalog.Domain;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Tests.TestData;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class ChartIdentityHandlerTests
{
    private readonly Mock<IArchivedSkillTagRepository> _archive = new();
    private readonly Mock<IChartFolderBaselineRepository> _baselines = new();
    private readonly Mock<IChartRepository> _charts = new();
    private readonly Mock<IChartSkillMetricRepository> _metrics = new();

    private ChartIdentityHandler BuildHandler()
    {
        return new ChartIdentityHandler(_metrics.Object, _charts.Object, _baselines.Object, _archive.Object);
    }

    private void SetupChart(Guid chartId, MixEnum mix, int? noteCount)
    {
        _charts.Setup(c => c.GetCharts(mix, null, null, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                new ChartBuilder().WithId(chartId).WithType(ChartType.Double).WithLevel(22)
                    .WithNoteCount(noteCount).Build()
            });
    }

    private void SetupHoldWorld(Guid chartId)
    {
        _metrics.Setup(m => m.GetMetrics(It.IsAny<IEnumerable<Guid>>(), PiuCenterMetrics.Source,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[]
            {
                new ChartSkillMetric(chartId, PiuCenterMetrics.TapRows, 354m, null),
                new ChartSkillMetric(chartId, PiuCenterMetrics.HoldTicks, 740m, null)
            });
        _baselines.Setup(b => b.GetFolderBaselines(It.IsAny<MixEnum>(), ChartType.Double, 22,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<string, ChartFolderBaseline>(StringComparer.OrdinalIgnoreCase)
            {
                [PiuCenterMetrics.HoldShare] = new(MixEnum.Phoenix2, ChartType.Double, 22,
                    PiuCenterMetrics.HoldShare, 0.35m, 0.61m, 0m, 20, 20)
            });
    }

    [Fact]
    [Trait("Verifies", "CATALOG-011")]
    [Trait("Verifies", "SKILLS-002")]
    [Trait("Verifies", "SKILLS-009")]
    public async Task APhoenix2ChartWithoutItsOwnCountBorrowsPhoenix1sForTheHoldShare()
    {
        var chartId = Guid.NewGuid();
        SetupChart(chartId, MixEnum.Phoenix2, null);
        SetupChart(chartId, MixEnum.Phoenix, 1087);
        SetupHoldWorld(chartId);

        var result = await BuildHandler().Handle(
            new GetChartIdentityQuery(new[] { chartId }, MixEnum.Phoenix2), CancellationToken.None);

        var chip = Assert.Single(result[chartId].Chips, c => c.Kind == IdentityChipKind.Holds);
        Assert.Equal(IdentityClaimKeys.HoldHeavy, chip.Badge);
        Assert.Equal(IdentityTier.Identity, chip.Tier);
    }

    [Fact]
    [Trait("Verifies", "SKILLS-002")]
    public async Task AChartCarryingItsOwnCountNeverTriggersTheFallbackRead()
    {
        var chartId = Guid.NewGuid();
        SetupChart(chartId, MixEnum.Phoenix2, 1087);
        SetupHoldWorld(chartId);

        var result = await BuildHandler().Handle(
            new GetChartIdentityQuery(new[] { chartId }, MixEnum.Phoenix2), CancellationToken.None);

        Assert.Contains(result[chartId].Chips, c => c.Badge == IdentityClaimKeys.HoldHeavy);
        _charts.Verify(c => c.GetCharts(MixEnum.Phoenix, null, null, null, It.IsAny<CancellationToken>()),
            Times.Never);
    }
}
