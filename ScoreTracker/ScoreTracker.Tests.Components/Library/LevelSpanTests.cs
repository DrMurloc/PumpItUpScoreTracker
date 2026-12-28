using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using ScoreTracker.Components;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Storybook;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class LevelSpanTests : ComponentTestBase
{
    [Fact]
    [Trait("Verifies", "CHOOSE-011")]
    public void AStretchIsItsEndsAndOneThatReachesTheTopHasAPlus()
    {
        var span = Draw(SampleLevels.S(18, 20).And(SampleLevels.D(24, 29)));

        Assert.Equal(["s18", "s20", "d24"], Bubbles(span));
        Assert.Equal(["S18S20", "D24+"], span.FindAll(".stretch").Select(stretch => stretch.TextContent));
        Assert.Equal("S18–S20 and D24+", span.Find("[role=img]").GetAttribute("aria-label"));
    }

    [Theory]
    [Trait("Verifies", "CHOOSE-011")]
    [InlineData("", "any level", "any level", "any level")]
    [InlineData("s21", "S21", "S21", "S21")]
    [InlineData("s26", "S26", "S26", "S26")]
    [InlineData("s25 s26", "S25+", "S25+", "S25+")]
    [InlineData("s1-26", "Singles", "Singles", "Singles")]
    [InlineData("coop2 coop3", "×2×3", "Co-op ×2–×3", "Co-op ×2–×3")]
    [InlineData("coop4 coop5", "×4×5", "Co-op ×4–×5", "Co-op ×4–×5")]
    [InlineData("coop2 coop3 coop4 coop5", "Co-op", "Co-op", "Co-op")]
    [InlineData("s12 s15 d20", "S12S15D20", "S12, S15 and D20", "S12, S15 and D20")]
    [InlineData("s12 s15 s18 d20", "S12S15S18D20", "S12, S15, S18 and D20", "4 levels")]
    [InlineData("s12 s15 s18 d20 d21 d24", "S12S15S18+3", "S12, S15, S18, D20–D21 and D24", "6 levels")]
    public void ItIsSaidAsShortAsItCanBe(string levels, string drawn, string aloud, string inShort)
    {
        var those = Read(levels);

        var span = Draw(those);

        Assert.Equal(drawn, string.Concat(span.Find("[role=img]").TextContent.Where(letter => !char.IsWhiteSpace(letter) || drawn == "any level")).Trim());
        Assert.Equal(aloud, span.Find("[role=img]").GetAttribute("aria-label"));
        Assert.Equal(inShort, LevelWords.InShort(those, SampleLevels.Folders(MixEnum.Phoenix2), Services.GetRequiredService<IStringLocalizer>()));
    }

    [Fact]
    [Trait("Verifies", "CHOOSE-011")]
    public void ALevelTheMixDoesNotHaveIsNoGap()
    {
        var folders = SampleLevels.Folders(MixEnum.Phoenix2).Where(folder => folder != new Folder(ChartType.Double, 22)).ToArray();

        var span = RenderComponent<LevelSpan>(p => p.Add(s => s.Mix, MixEnum.Phoenix2).Add(s => s.Of, folders).Add(s => s.Levels, new HashSet<Folder> { new(ChartType.Double, 21), new(ChartType.Double, 23) }));

        Assert.Equal("D21–D23", span.Find("[role=img]").GetAttribute("aria-label"));
    }

    [Fact]
    [Trait("Verifies", "CHOOSE-011")]
    public void TheHighestLevelIsTheMixsOwn()
    {
        var span = RenderComponent<LevelSpan>(p => p.Add(s => s.Mix, MixEnum.Rise).Add(s => s.Of, SampleLevels.Folders(MixEnum.Rise)).Add(s => s.Levels, SampleLevels.D(26, 28, MixEnum.Rise)));

        Assert.Equal("HD26+", span.Find("[role=img]").GetAttribute("aria-label"));
    }

    private IRenderedComponent<LevelSpan> Draw(IReadOnlySet<Folder> levels) => RenderComponent<LevelSpan>(p => p.Add(s => s.Mix, MixEnum.Phoenix2).Add(s => s.Levels, levels).Add(s => s.Of, SampleLevels.Folders(MixEnum.Phoenix2)));

    private static IEnumerable<string> Bubbles(IRenderedFragment span) => span.FindAll("img").Select(bubble => Path.GetFileNameWithoutExtension(bubble.GetAttribute("src")!));

    private static HashSet<Folder> Read(string levels) => levels == "s1-26" ? SampleLevels.S(1, 26).ToHashSet() : levels.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(level => SampleLevels.Folders(MixEnum.Phoenix2).Single(folder => folder.ToString().Equals(level, StringComparison.OrdinalIgnoreCase))).ToHashSet();
}
