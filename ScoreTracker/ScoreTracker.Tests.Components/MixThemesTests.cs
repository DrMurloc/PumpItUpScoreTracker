using ScoreTracker.Catalog.Contracts;
using ScoreTracker.Components.Theming;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Web.Services;
using ScoreTracker.Web.Services.Theming;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class MixThemesTests
{
    [Theory]
    [InlineData(MixEnum.Rise, "theme-rise", "#FFC61A")]
    [InlineData(MixEnum.RiseArcade, "theme-rise-arcade", "#5AC5DE")]
    [Trait("Verifies", "THEME-001")]
    public void TheRiseMixesCarryTheirOwnPalettes(MixEnum mix, string cssClass, string primary)
    {
        Assert.Contains(mix, MixThemes.ThemedMixes);
        Assert.Equal(cssClass, MixThemes.CssClassFor(mix));
        Assert.Equal(primary, MixThemes.PaletteFor(mix).Primary);
        Assert.Equal(primary, MixThemes.HueHex(mix, 2));
        Assert.NotSame(MixThemes.PaletteFor(MixEnum.Phoenix), MixThemes.PaletteFor(mix));
        Assert.NotNull(MixThemes.ThemeFor(mix));
    }

    [Fact]
    [Trait("Verifies", "THEME-003")]
    public void TheAccountOverrideAcceptsARiseMix()
    {
        Assert.Equal(MixEnum.RiseArcade, MixThemes.ResolveThemeMix("RiseArcade", MixEnum.Phoenix));
        Assert.Equal(MixEnum.Phoenix2, MixThemes.ResolveThemeMix("Prime2", MixEnum.Phoenix2));
    }

    [Fact]
    [Trait("Verifies", "THEME-001")]
    public void AnUnthemedLegacyMixStillFallsBackToPhoenix()
    {
        Assert.Same(MixThemes.PaletteFor(MixEnum.Phoenix), MixThemes.PaletteFor(MixEnum.Prime2));
        Assert.Equal("theme-phoenix", MixThemes.CssClassFor(MixEnum.Prime2));
    }

    [Fact]
    [Trait("Verifies", "THEME-016")]
    public void EverySkillFamilyHasAColorInTheLibrary()
    {
        Assert.All(Enum.GetValues<BadgeCategory>(),
            family => Assert.NotNull(MixThemes.SkillClassHex(BadgeCategoryClasses.For(family))));
    }

    [Fact]
    public void TheWordsOnXXsPinkAreDarkInTheLibraryAndWhiteOnTodaysPages()
    {
        Assert.Equal([("--mix-primary-contrast: #0B0714;", "--mix-primary-contrast: #FFFFFF;")], Differences(MixEnum.XX));
    }

    [Theory]
    [InlineData(MixEnum.Phoenix)]
    [InlineData(MixEnum.Phoenix2)]
    [InlineData(MixEnum.Rise)]
    [InlineData(MixEnum.RiseArcade)]
    public void NoOtherMixLooksDifferentInTheLibrary(MixEnum mix)
    {
        Assert.Empty(Differences(mix));
    }

    private static IEnumerable<(string Library, string TodaysPages)> Differences(MixEnum mix)
    {
        return Lines(Palettes.CssVariablesFor(mix)).Zip(Lines(MixThemes.CssVariablesFor(mix)))
            .Where(line => line.First != line.Second);
    }

    private static string[] Lines(string css)
    {
        return css.ReplaceLineEndings("\n").Split('\n', StringSplitOptions.TrimEntries);
    }
}
