using System.Globalization;
using System.Text.RegularExpressions;
using Bunit;
using ScoreTracker.Components;
using ScoreTracker.SharedKernel.Enums;
using Xunit;
using static ScoreTracker.SharedKernel.Enums.MixEnum;

namespace ScoreTracker.Tests.Components.Library;

public sealed class LevelTrailTests : ComponentTestBase
{
    private static readonly ChartTrail Bee = Trails.S("Bee", (Nx, Nx2, 18, null), (NxAbsolute, Phoenix2, 19, null));

    private static readonly ChartTrail Storm = Trails.S("Storm", (Zero, Nx2, 2, null), (NxAbsolute, Fiesta2, 3, null), (Phoenix, Phoenix2, 2, null));

    private static readonly ChartTrail OldBee = Trails.S("Bee", (Premiere3, Prex3, 9, LegacySlot.Crazy), (Exceed, Exceed, 12, null), (Exceed2, Phoenix2, 13, null));

    [Fact]
    [Trait("Verifies", "MIXKIT-001")]
    public void OneStepUpIsOneStepWhereItHappenedAndSaysFromWhichMixOnItHadEachLevel()
    {
        var trail = Draw(Bee);

        var step = Assert.Single(trail.FindAll("path.up, path.dn"));
        Assert.Equal("up", step.ClassName);
        Assert.Equal(PlaceOf(NxAbsolute), Starts(step.GetAttribute("d")!).Single(), 2);
        Assert.Equal(["18", "19", "NX"], trail.FindAll("text").Select(text => text.TextContent));
        Assert.Equal("First on NX. 18 on NX, 19 on NXA", trail.Find(".piu-hide").TextContent);
    }

    [Fact]
    [Trait("Verifies", "MIXKIT-001")]
    public void AGapIsWhereNoMixHadItAndNothingIsDrawnPastTheLast()
    {
        var trail = Draw(Storm);
        var gone = Draw(Trails.S("Gone", (Nx, Prime2, 20, null)));

        Assert.Equal([Zero, Nx, Nx2, NxAbsolute, Fiesta, FiestaEx, Fiesta2, Phoenix, Phoenix2], Drawn(trail, "fill"));
        Assert.Equal("First on Zero. 2 on Zero, 3 on NXA, 2 on Phoenix. Missing on Prime, Prime 2 and XX", trail.Find(".piu-hide").TextContent);
        Assert.Empty(trail.FindAll("path.dn"));
        Assert.Equal(Prime2, Drawn(gone, "fill")[^1]);
        Assert.Equal("First on NX. Last on Prime 2", gone.Find(".piu-hide").TextContent);
    }

    [Fact]
    [Trait("Verifies", "MIXKIT-001")]
    public void YourPassesAreLitInTheColorOfTheirGradeAndABrokenBestIsOnlyShaded()
    {
        var trail = Draw(Bee.With(XX, new ScoreEntry(XXLetterGrade.SS)).With(Phoenix, new ScoreEntry(861_904, ScoreResult.Broken)));

        Assert.Equal([XX], Drawn(trail, "lit"));
        Assert.Equal("--best:var(--plate-eg)", trail.Find("path.lit").GetAttribute("style"));
        Assert.Equal([Phoenix], Drawn(trail, "dim"));
        Assert.EndsWith(". Your best: SS on XX, 861,904, broken, on Phoenix", trail.Find(".piu-hide").TextContent);
    }

    [Fact]
    [Trait("Verifies", "MIXKIT-001")]
    public void OneMixAloneIsAShortPieceWithItsNameAndOneThatWasNeverOnTheMainLineIsWordsAlone()
    {
        var alone = Draw(Trails.S("1950", (Prime, Prime, 16, null)));
        var beside = Draw(Trails.Of("1948", ChartType.Single, (RiseArcade, RiseArcade, 20, null), (Rise, Rise, 21, null)));

        Assert.Equal([Prime], Drawn(alone, "fill"));
        Assert.Equal("Only on Prime", alone.Find("text").TextContent);
        Assert.Equal("Only on Prime", alone.Find(".piu-hide").TextContent);
        Assert.Empty(beside.FindAll("svg"));
        Assert.Equal(["Only on Rise Arcade and Rise", "Only on Rise Arcade and Rise"], beside.FindAll("span > span").Select(words => words.TextContent));
    }

    [Fact]
    [Trait("Verifies", "MIXKIT-001")]
    public void EveryChartHasTheSamePlaceForAMix()
    {
        Assert.Equal(Starts(Draw(Storm).Find("path.fill").GetAttribute("d")!)[^2..], Starts(Draw(Bee).Find("path.fill").GetAttribute("d")!)[^2..]);
    }

    [Fact]
    [Trait("Verifies", "MIXKIT-005")]
    public void ALevelFromBeforeExceedStandsApartWithItsNameAndNothingGoesUpFromIt()
    {
        var trail = Draw(OldBee);
        var unnamed = Draw(Trails.Of("Will-O-The-Wisp", ChartType.Double, (Premiere2, Prex3, 6, null)));

        Assert.Equal("Premiere 3, Crazy 9", trail.Find("text.from").TextContent);
        Assert.Equal(Exceed, Drawn(trail, "fill")[0]);
        Assert.Equal(PlaceOf(Exceed2), Starts(Assert.Single(trail.FindAll("path.up, path.dn")).GetAttribute("d")!).Single(), 2);
        Assert.Equal("M0 36H15", trail.Find("path.then").GetAttribute("d"));
        Assert.Equal("First on Premiere 3 as Crazy 9. 12 on Exceed, 13 on Exceed 2", trail.Find(".piu-hide").TextContent);
        Assert.Equal("First on Premiere 2 as Double 6. Last on Prex 3", unnamed.Find(".piu-hide").TextContent);
        Assert.Equal("Premiere 2, Double 6", unnamed.Find("text.from").TextContent);
    }

    [Fact]
    public void OnAJacketItIsTheLineAloneAndWithAnAddressItLeadsToTheSong()
    {
        var small = RenderComponent<LevelTrail>(p => p.Add(t => t.Chart, Bee.Chart).Add(t => t.Stops, Bee.Stops).Add(t => t.Size, Size.Small));
        var link = RenderComponent<LevelTrail>(p => p.Add(t => t.Chart, Bee.Chart).Add(t => t.Stops, Bee.Stops).Add(t => t.Href, "/Songs/bee"));

        Assert.Empty(small.FindAll("text, a"));
        Assert.Equal("First on NX. 18 on NX, 19 on NXA", small.Find(".piu-hide").TextContent);
        Assert.Equal(("/Songs/bee", "Bee: First on NX. 18 on NX, 19 on NXA. Open the song"), (link.Find("a").GetAttribute("href"), link.Find("a > .piu-hide").TextContent));
    }

    private IRenderedComponent<LevelTrail> Draw(ChartTrail trail) => RenderComponent<LevelTrail>(p => p.Add(t => t.Chart, trail.Chart).Add(t => t.Stops, trail.Stops));

    private static readonly MixEnum[] Scale = Mixes.MainLine.SkipWhile(mix => mix != Exceed).ToArray();

    private static double PlaceOf(MixEnum mix) => 20 + Array.IndexOf(Scale, mix) * 160.0 / Scale.Length;

    private static MixEnum[] Drawn(IRenderedFragment trail, string kind) =>
        trail.FindAll($"path.{kind}").SelectMany(path => Starts(path.GetAttribute("d")!)).Select(at => Scale.MinBy(mix => Math.Abs(PlaceOf(mix) - at))).ToArray();

    private static double[] Starts(string path) => Regex.Matches(path, @"M([\d.]+)").Select(at => double.Parse(at.Groups[1].Value, CultureInfo.InvariantCulture)).ToArray();
}
