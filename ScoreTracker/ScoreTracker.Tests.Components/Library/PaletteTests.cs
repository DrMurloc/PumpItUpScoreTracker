using System.Globalization;
using System.Text.RegularExpressions;
using ScoreTracker.Components.Theming;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Tests.ArchitectureTests;
using ScoreTracker.Web.Services.Theming;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class PaletteTests
{
    public static TheoryData<MixEnum> Mixes => new(Palettes.ThemedMixes);

    [Theory]
    [InlineData(MixEnum.XX, "--mix-primary-contrast --hue-1 --hue-2")]
    [InlineData(MixEnum.Phoenix, "--hue-1")]
    [InlineData(MixEnum.Phoenix2, "--hue-1")]
    [InlineData(MixEnum.Rise, "--hue-1")]
    [InlineData(MixEnum.RiseArcade, "--hue-1")]
    public void TheLibraryWearsTodaysColorsButForTheOnesNamed(MixEnum mix, string different)
    {
        var library = Shared().Concat(OfMix(mix)).ToDictionary();

        Assert.Equal(different.Split(' '), Colors(MixThemes.CssVariablesFor(mix))
            .Where(color => library[color.Key] != color.Value).Select(color => color.Key));
    }

    [Theory]
    [MemberData(nameof(Mixes))]
    [Trait("Verifies", "LIB-001")]
    public void WordsOnAMixsOwnColorCanBeRead(MixEnum mix)
    {
        var colors = OfMix(mix);

        Assert.InRange(Contrast(colors["--mix-primary"], colors["--mix-primary-contrast"]), 4.5, 21);
    }

    [Fact]
    [Trait("Verifies", "LIB-001")]
    public void AMixChangesColorsAndNothingElse()
    {
        var names = OfMix(MixEnum.Phoenix2).Keys;

        Assert.All(Palettes.ThemedMixes, mix => Assert.Equal(names, OfMix(mix).Keys));
        Assert.All(Palettes.ThemedMixes.SelectMany(OfMix), color => Assert.Matches("^(#[0-9A-F]{6}|rgba\\(.+\\))$", color.Value));
        Assert.All(SourceTree.Files().Where(f => f.StartsWith("ScoreTracker/ScoreTracker.Components/wwwroot/", StringComparison.Ordinal) && f.EndsWith(".css", StringComparison.Ordinal)),
            file => Assert.All(Regex.Matches(SourceTree.ReadAllText(file), @"\[data-mix=[^{]+\{(?<rule>[^}]*)\}"),
                rule => Assert.StartsWith("--page:", rule.Groups["rule"].Value)));
    }

    private static Dictionary<string, string> Shared()
    {
        return Colors(Block(":root"));
    }

    private static Dictionary<string, string> OfMix(MixEnum mix)
    {
        return Colors(Block($"[data-mix={Palettes.SlugFor(mix)}]"));
    }

    private static string Block(string selector)
    {
        return Palettes.LibraryVariables.Split($"{selector} {{")[1].Split('}')[0];
    }

    private static Dictionary<string, string> Colors(string css)
    {
        return Regex.Matches(css, @"(?<name>--[\w-]+): (?<color>[^;]+);")
            .ToDictionary(m => m.Groups["name"].Value, m => m.Groups["color"].Value);
    }

    private static double Contrast(string one, string other)
    {
        var (a, b) = (Light(one), Light(other));
        return (Math.Max(a, b) + .05) / (Math.Min(a, b) + .05);
    }

    private static double Light(string hex)
    {
        var parts = Enumerable.Range(0, 3)
            .Select(i => int.Parse(hex.AsSpan(1 + i * 2, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture) / 255d)
            .Select(c => c <= .04045 ? c / 12.92 : Math.Pow((c + .055) / 1.055, 2.4)).ToArray();
        return .2126 * parts[0] + .7152 * parts[1] + .0722 * parts[2];
    }
}
