using Bunit;
using MudBlazor;
using ScoreTracker.Components.Theming;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Tests.ArchitectureTests;
using ScoreTracker.Web.Services.Theming;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class JapaneseFontTests : ComponentTestBase
{
    private const string Korean = "Malgun Gothic";
    private const string AnyPage = ":root";
    private const string JapanesePage = ":root:lang(ja)";

    public static TheoryData<MixEnum> Mixes => new(Palettes.ThemedMixes);

    [Fact]
    [Trait("Verifies", "THEME-001")]
    public void WhereverTheKoreanFaceIsNamedAJapanesePageNamesItsOwnFirst()
    {
        var files = SourceTree.Files().Where(f => Path.GetExtension(f) is ".css" or ".razor" or ".cshtml")
            .Where(f => SourceTree.ReadAllText(f).Contains(Korean, StringComparison.Ordinal)).ToArray();

        Assert.NotEmpty(files);
        Assert.All(files, file =>
        {
            var css = SourceTree.ReadAllText(file);
            var lists = NamingTheKoreanFace(Rule(css, AnyPage));
            var japanese = Rule(css, JapanesePage);

            Assert.Equal(css.Split(Korean).Length - 1, lists.Length + NamingTheKoreanFace(japanese).Length);
            Assert.All(lists, list => Assert.InRange(
                japanese[list].IndexOf("Yu Gothic UI", StringComparison.Ordinal), 0, japanese[list].IndexOf(Korean, StringComparison.Ordinal)));
        });
    }

    [Theory]
    [MemberData(nameof(Mixes))]
    [Trait("Verifies", "THEME-001")]
    public void TheHeadingsMudBlazorPrintsTakeTheJapanesePagesFace(MixEnum mix)
    {
        var printed = RenderComponent<MudThemeProvider>(p => p.Add(t => t.Theme, MixThemes.ThemeFor(mix)))
            .Find("style.mud-theme-provider").TextContent;
        var japanese = Rule(SourceTree.ReadAllText("ScoreTracker/ScoreTracker/wwwroot/css/site.css"), JapanesePage);

        var headings = NamingTheKoreanFace(Rule(printed, AnyPage));

        Assert.Equal(6, headings.Length);
        Assert.All(headings, heading => Assert.Equal("var(--font-display)", japanese[heading]));
    }

    private static string[] NamingTheKoreanFace(Dictionary<string, string> rule)
    {
        return rule.Where(line => line.Value.Contains(Korean, StringComparison.Ordinal)).Select(line => line.Key).ToArray();
    }

    private static Dictionary<string, string> Rule(string css, string selector)
    {
        var text = "\n" + css.TrimStart().ReplaceLineEndings("\n").Replace(" {", "{", StringComparison.Ordinal);
        var start = text.IndexOf($"\n{selector}{{", StringComparison.Ordinal);
        Assert.True(start >= 0, $"No {selector} rule");
        start = text.IndexOf('{', start) + 1;
        return text[start..text.IndexOf('}', start)].Split(';', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
            .Select(line => line.Split(':', 2, StringSplitOptions.TrimEntries)).ToDictionary(line => line[0], line => line[1]);
    }
}
