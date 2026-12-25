using System.Linq;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Web.Components;
using ScoreTracker.Web.Components.HomeWidgets;
using ScoreTracker.Web.Services.HomeDashboard;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class FolderLevelsDefaultsTests
{
    private static string Name(FolderLevelsTarget t) => $"{t.Type.GetShortHand()}{t.Level}";

    [Theory]
    [InlineData(1, 1)]
    [InlineData(2, 1)]
    [InlineData(2, 2)]
    [InlineData(2, 3)]
    public void EverySupportedSizeHasACapacity(int columns, int rows)
    {
        Assert.True(FolderLevelsDefaults.CapacityFor(new SizePreset(columns, rows)) > 0);
    }

    [Fact]
    [Trait("Verifies", "PROGWID-012")]
    public void SuggestionsAlternateSinglesAndDoublesFromEachDisciplinesOwnLevel()
    {
        var picks = FolderLevelsDefaults.Suggest(6, 21.34, 19.87).Select(Name).ToArray();

        Assert.Equal(new[] { "S21", "D19", "S22", "D20", "S20", "D18" }, picks);
    }

    [Fact]
    [Trait("Verifies", "PROGWID-012")]
    public void ASingleFolderWidgetLeadsWithSingles()
    {
        Assert.Equal("S21", Name(Assert.Single(FolderLevelsDefaults.Suggest(1, 21.34, 19.87))));
    }

    [Fact]
    [Trait("Verifies", "PROGWID-012")]
    public void SuggestionsNeverLeaveTheLevelsATypeActuallyHas()
    {
        var picks = FolderLevelsDefaults.Suggest(7, 26, 29);

        Assert.All(picks, p =>
        {
            var (min, max) = FolderLevels.Range(p.Type);
            Assert.InRange(p.Level, min, max);
        });
        Assert.Equal(7, picks.Count);
    }

    [Fact]
    [Trait("Verifies", "PROGWID-012")]
    public void ACellIsFilledEvenWhenOneDisciplineRunsOutOfLevels()
    {
        var picks = FolderLevelsDefaults.Suggest(7, 1, 1);

        Assert.Equal(7, picks.Count);
        Assert.Equal(7, picks.Select(Name).Distinct().Count());
    }

    [Fact]
    [Trait("Verifies", "PROGWID-012")]
    public void SuggestionsDoNotRepeatAFolder()
    {
        var picks = FolderLevelsDefaults.Suggest(7, 21.34, 19.87).Select(Name).ToArray();

        Assert.Equal(picks.Length, picks.Distinct().Count());
    }
}
