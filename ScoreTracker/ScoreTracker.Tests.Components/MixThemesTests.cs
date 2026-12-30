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
    [Trait("Verifies", "THEME-003")]
    public void AMixsClassOnThePageIsNamedAsTheScriptOfTheAccountPageNamesIt()
    {
        Assert.All(MixThemes.ThemedMixes, mix => Assert.Equal($"theme-{Palettes.SlugFor(mix)}", MixThemes.CssClassFor(mix)));
    }

    [Fact]
    [Trait("Verifies", "THEME-016")]
    public void EverySkillFamilyHasAColorInTheLibrary()
    {
        Assert.All(Enum.GetValues<BadgeCategory>(),
            family => Assert.NotNull(MixThemes.SkillClassHex(BadgeCategoryClasses.For(family))));
    }
}
