using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Xunit;

namespace ScoreTracker.Tests.ArchitectureTests;

/// <summary>
///     Every chart's difficulty bubble glows, everywhere, unless the reader switched the glow off (the owner's hard rule,
///     2026-12-28). Nobody passes a glow along and nobody has to remember it: a bubble asks for its own.
///     <para>
///         So a chart's bubble is drawn in one of these ways and in no other. In markup it's a <c>DifficultyBubble</c>
///         with its <c>Chart</c>. As an address, for a script or a picture, it's
///         <c>ShareCardImages.DifficultyBubble(chart, glows)</c>, which hands back the glow with it. On Discord it's
///         <c>EmojiTokens.Difficulty(chart)</c>, and the bot finds the glow.
///     </para>
///     <para>
///         A bubble drawn from a type and a level alone can't glow. That's right for a folder and wrong for a chart, and
///         it gives no error: the open board, the Sessions page and the Recap all went without a glow that way.
///     </para>
/// </summary>
public sealed class EveryBubbleGlowsTests
{
    private const string Library = "ScoreTracker/ScoreTracker.Components/";

    /// <summary>The only file that may know where the pictures of the bubbles are.</summary>
    private const string WhereThePicturesAre = Library + "Theming/GamePictures.cs";

    /// <summary>The files that may ask for a picture's address, each with the reason.</summary>
    private static readonly IReadOnlyDictionary<string, string> MayAskForThePicture = new Dictionary<string, string>
    {
        [WhereThePicturesAre] = "It makes the address.",
        [Library + "Charts/Bubble.cs"] = "It draws the bubble, with the glow it's given.",
        [Library + "Charts/FolderPicker.razor"] = "A folder's bubble. No chart is behind it.",
        [Library + "Levels/LevelMap.razor"] = "A folder's bubble. No chart is behind it.",
        ["ScoreTracker/ScoreTracker/Services/ShareCardImages.cs"] = "It hands the glow back with a chart's address."
    };

    private static readonly Regex Picture = new(@"arroweclip\.se/difficulty|[""'`/]difficulty/", RegexOptions.Compiled);
    private static readonly Regex Asks = new(@"GamePictures\.Bubble\s*\(|\bBubble\(MixEnum\?|DifficultyBubble\([^()]*[Cc]hart\w*(?:\[[^\]]*\])?[!?]?\.Type\b", RegexOptions.Compiled);
    private static readonly Regex TypeOfAChart = new(@"\bType=""[^""]*[Cc]hart\w*(?:\[[^\]]*\])?[!?]?(?:\.Value)?\.Type\b", RegexOptions.Compiled);
    private static readonly Regex HasItsChart = new(@"\bChart(?:Id)?=""", RegexOptions.Compiled);
    private static readonly Regex DiscordMark = new(@"#DIFFICULTY\|\{(?:\w+\.)*(?:DifficultyString|[Cc]hart)", RegexOptions.Compiled);

    [Fact]
    public void OnlyOneFileKnowsWhereThePicturesOfTheBubblesAre()
    {
        var others = Source(".cs", ".razor", ".cshtml", ".js").Where(file => file != WhereThePicturesAre && Picture.IsMatch(SourceTree.ReadAllText(file))).ToArray();

        Assert.True(others.Length == 0, Say("An address of a bubble's picture is written out here, so it can't glow. Ask ShareCardImages.DifficultyBubble(chart, glows) for it", others));
    }

    [Fact]
    public void WhoeverAsksForABubblesPictureGetsItsGlowWithIt()
    {
        var others = Source(".cs", ".razor", ".cshtml").Where(file => !MayAskForThePicture.ContainsKey(file) && Asks.IsMatch(SourceTree.ReadAllText(file))).ToArray();

        Assert.True(others.Length == 0, Say("GamePictures.Bubble gives an address without its glow. Use ShareCardImages.DifficultyBubble(chart, glows), or a DifficultyBubble", others));
    }

    [Fact]
    public void ABubbleOfAChartIsGivenTheChart()
    {
        var without = Source(".razor").SelectMany(file => new[] { "<DifficultyBubble", "<ScoreTracker.Components.DifficultyBubble" }
                .SelectMany(open => UiSource.OpenTags(SourceTree.ReadAllText(file), open)).Where(tag => TypeOfAChart.IsMatch(tag.Tag) && !HasItsChart.IsMatch(tag.Tag)).Select(tag => $"{file}:{tag.Line}"))
            .ToArray();

        Assert.True(without.Length == 0, Say("This bubble is drawn from its chart's type and level, so it can't glow. Give it the Chart, or its ChartId", without));
    }

    [Fact]
    public void OnDiscordAChartsBubbleSaysWhichChartItIs()
    {
        var others = Source(".cs").Where(file => file != "ScoreTracker/ScoreTracker.Domain/Services/EmojiTokens.cs" && DiscordMark.IsMatch(SourceTree.ReadAllText(file))).ToArray();

        Assert.True(others.Length == 0, Say("The bot can't tell which chart this mark is for, so its bubble can't glow. Write EmojiTokens.Difficulty(chart)", others));
    }

    [Fact]
    public void TheScanSeesWhatItIsAbout()
    {
        Assert.Contains(WhereThePicturesAre, Source(".cs"));
        Assert.Matches(Picture, SourceTree.ReadAllText(WhereThePicturesAre));
        Assert.All(MayAskForThePicture.Keys, file => Assert.Matches(Asks, SourceTree.ReadAllText(file)));
        Assert.All(new[] { "Chart.Type", "_chart.Type", "Chart!.Type", "charts[id].Type", "@row.Chart.Type", "_todaysChart?.Type" }, type => Assert.Matches(TypeOfAChart, $"<DifficultyBubble Type=\"{type}\" />"));
        Assert.DoesNotMatch(TypeOfAChart, "<DifficultyBubble Type=\"ChartType.Single\" Level=\"22\" />");
        Assert.Matches(Asks, "ShareCardImages.DifficultyBubble(chart.Mix, chart.Type, chart.Level)");
        Assert.DoesNotMatch(Asks, "ShareCardImages.DifficultyBubble(chart, glows)");
        Assert.Matches(DiscordMark, "$\"#DIFFICULTY|{chart.DifficultyString}#\"");
    }

    private static IReadOnlyList<string> Source(params string[] extensions)
    {
        return SourceTree.Files().Where(file => file.StartsWith("ScoreTracker/", StringComparison.Ordinal) && !file.Contains(".Tests", StringComparison.Ordinal) && !file.Contains("ExplorationTests", StringComparison.Ordinal)
                                                && !file.Contains("/lib/", StringComparison.Ordinal) && extensions.Any(extension => file.EndsWith(extension, StringComparison.Ordinal))).ToArray();
    }

    private static string Say(string why, IEnumerable<string> where)
    {
        return $"Every chart's bubble glows. {why}:{Environment.NewLine}  {string.Join(Environment.NewLine + "  ", where)}";
    }
}
