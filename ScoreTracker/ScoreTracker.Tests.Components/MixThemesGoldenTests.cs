using Bunit;
using MudBlazor;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Web.Services.Theming;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class MixThemesGoldenTests : ComponentTestBase
{
    [Theory]
    [InlineData(MixEnum.XX)]
    [InlineData(MixEnum.Phoenix)]
    [InlineData(MixEnum.Phoenix2)]
    [InlineData(MixEnum.Rise)]
    [InlineData(MixEnum.RiseArcade)]
    [Trait("Verifies", "THEME-001")]
    public void EveryColorAPagePrintsMatchesTheCopyLetterForLetter(MixEnum mix)
    {
        var printed = new[] { MixThemes.CssVariablesFor(mix), PrintedByMudBlazor(mix, false), PrintedByMudBlazor(mix, true) }
            .SelectMany(css => css.ReplaceLineEndings("\n").Split('\n')).ToArray();
        var golden = Path.Combine("Goldens", "Themes", $"{mix}.txt");

        if (Environment.GetEnvironmentVariable("REGENERATE_GOLDENS") == "1")
        {
            File.WriteAllLines(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", golden), printed);
            return;
        }

        Assert.Equal(File.ReadAllLines(Path.Combine(AppContext.BaseDirectory, golden)), printed);
    }

    private string PrintedByMudBlazor(MixEnum mix, bool deviceIsDark)
    {
        return RenderComponent<MudThemeProvider>(p => p
            .Add(t => t.Theme, MixThemes.ThemeFor(mix))
            .Add(t => t.IsDarkMode, deviceIsDark)).Find("style.mud-theme-provider").TextContent;
    }
}
