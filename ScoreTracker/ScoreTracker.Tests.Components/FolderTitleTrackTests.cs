using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web.Services;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class FolderTitleTrackTests
{
    private static Chart Chart(ChartType type, int level) =>
        new(Guid.NewGuid(), MixEnum.Phoenix2,
            new Song("song", SongType.Arcade, new Uri("https://piu.test/a.png"),
                TimeSpan.FromMinutes(2), "artist", Bpm.From(140, 140)),
            type, level, MixEnum.Phoenix2, null, 1000);

    private static RecordedPhoenixScore Score(Guid chartId, int value, PhoenixPlate plate) =>
        new(chartId, value, plate, false, DateTimeOffset.UtcNow);

    private static (Dictionary<Guid, Chart> Charts, Dictionary<Guid, RecordedPhoenixScore> Scores) Folder(
        ChartType type, int level, int scoredCount, int folderSize, int value, PhoenixPlate plate,
        Dictionary<Guid, Chart>? into = null, Dictionary<Guid, RecordedPhoenixScore>? scoresInto = null)
    {
        var charts = into ?? new Dictionary<Guid, Chart>();
        var scores = scoresInto ?? new Dictionary<Guid, RecordedPhoenixScore>();
        for (var i = 0; i < folderSize; i++)
        {
            var chart = Chart(type, level);
            charts[chart.Id] = chart;
            if (i < scoredCount)
                scores[chart.Id] = Score(chart.Id, Math.Min(1_000_000, value + (scoredCount - i) * 300), plate);
        }

        return (charts, scores);
    }

    [Fact]
    [Trait("Verifies", "TIERS-020")]
    public void OffPhoenix2ThereIsNothingToPointAt()
    {
        var (charts, scores) = Folder(ChartType.Single, 20, 50, 55, 925_000, PhoenixPlate.FairGame);
        Assert.False(FolderTitleTrack.HasTitleProgress(MixEnum.Phoenix, ChartType.Single, 20, charts, scores));
    }

    [Fact]
    [Trait("Verifies", "TIERS-020")]
    public void CoOpFoldersHaveNoPool()
    {
        var (charts, scores) = Folder(ChartType.Single, 20, 50, 55, 925_000, PhoenixPlate.FairGame);
        Assert.False(FolderTitleTrack.HasTitleProgress(MixEnum.Phoenix2, ChartType.CoOp, 3, charts, scores));
    }

    [Fact]
    [Trait("Verifies", "TIERS-020")]
    public void BelowLevel10ChartsScoreZeroSoThereIsNothingToPointAt()
    {
        var (charts, scores) = Folder(ChartType.Single, 9, 20, 25, 1_000_000, PhoenixPlate.PerfectGame);
        Assert.False(FolderTitleTrack.HasTitleProgress(MixEnum.Phoenix2, ChartType.Single, 9, charts, scores));
    }

    [Fact]
    [Trait("Verifies", "TIERS-020")]
    public void ALivePoolWithARungStillAboveItShowsThePointer()
    {
        var (charts, scores) = Folder(ChartType.Single, 22, 50, 55, 925_000, PhoenixPlate.FairGame);
        Assert.True(FolderTitleTrack.HasTitleProgress(MixEnum.Phoenix2, ChartType.Single, 22, charts, scores));
    }

    [Fact]
    [Trait("Verifies", "TIERS-020")]
    public void AFolderBeneathYourTop50HidesThePointer()
    {
        var (charts, scores) = Folder(ChartType.Single, 24, 50, 55, 950_000, PhoenixPlate.UltimateGame);
        Folder(ChartType.Single, 12, 20, 40, 1_000_000, PhoenixPlate.PerfectGame, charts, scores);

        Assert.False(FolderTitleTrack.HasTitleProgress(MixEnum.Phoenix2, ChartType.Single, 12, charts, scores));
    }

    [Fact]
    [Trait("Verifies", "TIERS-020")]
    public void AThinFolderFarAboveYourLevelStaysVisible()
    {
        var (charts, scores) = Folder(ChartType.Double, 10, 50, 55, 850_000, PhoenixPlate.FairGame);
        Folder(ChartType.Double, 28, 0, 1, 0, PhoenixPlate.FairGame, charts, scores);

        Assert.True(FolderTitleTrack.HasTitleProgress(MixEnum.Phoenix2, ChartType.Double, 28, charts, scores),
            "a folder above your level must not hide as 'behind your top 50'");
    }

    [Fact]
    [Trait("Verifies", "TIERS-020")]
    public void PastTheTopRungThereIsNothingLeftToChase()
    {
        var (charts, scores) = Folder(ChartType.Single, 28, 50, 55, 1_000_000, PhoenixPlate.PerfectGame);
        Assert.False(FolderTitleTrack.HasTitleProgress(MixEnum.Phoenix2, ChartType.Single, 28, charts, scores));
    }
}
