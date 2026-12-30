using System.Text.Json;
using Bunit;
using MudBlazor;
using ScoreTracker.Domain.Models;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.SharedKernel.ValueTypes;
using ScoreTracker.Web.Components;
using Xunit;
using ChartType = ScoreTracker.SharedKernel.Enums.ChartType;

namespace ScoreTracker.Tests.Components;

public sealed class ScoreBreakdownDialogTests : ComponentTestBase
{
    private readonly Chart _chart = new(Guid.NewGuid(), MixEnum.Phoenix2,
        new Song("Sarabande", SongType.Arcade, new Uri("https://piu.test/art.png"),
            TimeSpan.FromMinutes(2), "MAX", Bpm.From(180, 180)),
        ChartType.Double, 23, MixEnum.Phoenix2, null, 900);

    public ScoreBreakdownDialogTests()
    {
        this.RenderInteractive();
    }

    private IRenderedFragment RenderDialog(int? score, JudgementCounts? judgements,
        string? sourceLabel = null, MixEnum mix = MixEnum.Phoenix2)
    {
        return Render(builder =>
        {
            builder.OpenComponent<MudDialogProvider>(0);
            builder.CloseComponent();
            builder.OpenComponent<ScoreBreakdownDialog>(1);
            builder.AddComponentParameter(2, nameof(ScoreBreakdownDialog.Visible), true);
            builder.AddComponentParameter(3, nameof(ScoreBreakdownDialog.Chart), _chart);
            builder.AddComponentParameter(4, nameof(ScoreBreakdownDialog.Mix), mix);
            builder.AddComponentParameter(5, nameof(ScoreBreakdownDialog.Score), score);
            builder.AddComponentParameter(6, nameof(ScoreBreakdownDialog.Judgements), judgements);
            builder.AddComponentParameter(7, nameof(ScoreBreakdownDialog.PlayedAt),
                (DateTimeOffset?)new DateTimeOffset(2026, 8, 23, 23, 41, 0, TimeSpan.Zero));
            builder.AddComponentParameter(8, nameof(ScoreBreakdownDialog.SourceLabel), sourceLabel);
            builder.CloseComponent();
        });
    }

    [Fact]
    [Trait("Verifies", "PSCALC-022")]
    public void AFilledPlayRendersItsIdentityCountsAndTheModuleContainers()
    {
        var cut = RenderDialog(923166, new JudgementCounts(731, 74, 11, 4, 18, 214), "Official Import");

        cut.WaitForAssertion(() =>
        {
            var dialog = cut.Find("[data-testid=score-breakdown-dialog]");
            Assert.Contains("Sarabande", dialog.TextContent);
            Assert.Contains("Official Import", dialog.TextContent);
            Assert.NotNull(cut.Find("[data-testid=judgement-strip]"));
            Assert.NotNull(cut.Find(".sbdlg-bars"));
            Assert.NotNull(cut.Find(".sbdlg-next"));
        });
    }

    [Theory]
    [InlineData(MixEnum.Phoenix2, "/PhoenixCalculator/phoenix-2?")]
    [InlineData(MixEnum.Phoenix, "/PhoenixCalculator/phoenix?")]
    [Trait("Verifies", "PSCALC-022")]
    public void TheCalculatorLinkCarriesThePlaysCounts(MixEnum mix, string page)
    {
        var cut = RenderDialog(923166, new JudgementCounts(731, 74, 11, 4, 18, 214), mix: mix);

        cut.WaitForAssertion(() =>
        {
            var link = cut.FindAll("a").Single(a => a.GetAttribute("href")!.Contains("perfects="));
            var href = link.GetAttribute("href")!;
            Assert.StartsWith(page, href);
            Assert.Contains("perfects=731", href);
            Assert.Contains("greats=74", href);
            Assert.Contains("goods=11", href);
            Assert.Contains("bads=4", href);
            Assert.Contains("misses=18", href);
            Assert.Contains("combo=214", href);
        });
    }

    [Theory]
    [InlineData(MixEnum.Rise)]
    [InlineData(MixEnum.RiseArcade)]
    [Trait("Verifies", "PSCALC-022")]
    public void AMixWithNoCalculatorPageOffersCloseAlone(MixEnum mix)
    {
        var cut = RenderDialog(962_400, RisePlay, mix: mix);

        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll("[data-testid=score-breakdown-dialog]")));
        Assert.Empty(cut.FindAll("a"));
        Assert.Equal("Close", Assert.Single(cut.FindAll(".mud-dialog-actions button")).TextContent.Trim());
    }

    [Theory]
    [InlineData(MixEnum.Rise,
        "SSS 990000, SS 970000, S 950000, AA 900000, A 750000, B 650000, C 550000, D 500000, F 0")]
    [InlineData(MixEnum.RiseArcade,
        "SSS+ 995000, SSS 990000, SS+ 985000, SS 980000, S+ 975000, S 970000, AAA+ 960000, AAA 950000, " +
        "AA+ 940000, AA 920000, A+ 900000, A 800000, B 700000, C 600000, D 500000, F 0")]
    [Trait("Verifies", "PSCALC-008")]
    [Trait("Verifies", "PSCALC-022")]
    public void TheScriptIsHandedTheMixesOwnCutoffs(MixEnum mix, string cutoffs)
    {
        var (_, constants, mixName) = OpenAndCatchWhatTheScriptIsHanded(mix);

        Assert.Equal(mix.ToString(), mixName);
        Assert.Equal(cutoffs, string.Join(", ", constants.GetProperty("floors").GetProperty(mix.ToString())
            .EnumerateArray().Select(c => $"{c.GetProperty("grade").GetString()} {c.GetProperty("floor").GetInt32()}")));
    }

    [Fact]
    [Trait("Verifies", "PSCALC-022")]
    public void ARisePlaysLettersAreRisesOwnPictures()
    {
        var (dialog, constants, _) = OpenAndCatchWhatTheScriptIsHanded(MixEnum.Rise);

        Assert.EndsWith("/letters/Rise/s.png", dialog.Find(".sbdlg-score img").GetAttribute("src"));
        var pictures = constants.GetProperty("gradeImages").EnumerateObject().ToArray();
        Assert.Equal(new[] { "F", "D", "C", "B", "A", "AA", "S", "SS", "SSS" }, pictures.Select(p => p.Name));
        Assert.All(pictures, p => Assert.Contains("/letters/Rise/", p.Value.GetString()));
    }

    [Fact]
    [Trait("Verifies", "PSCALC-008")]
    public void TheScriptIsHandedThePlayAndTheWordsForItsNextLetter()
    {
        var (dialog, _, _) = OpenAndCatchWhatTheScriptIsHanded(MixEnum.Rise);

        dialog.WaitForAssertion(() => Assert.Single(Engine.Invocations["renderNextLetter"]));
        var handed = Engine.Invocations["renderNextLetter"].Single().Arguments;
        Assert.Equal("""{"p":789,"gr":29,"gd":10,"bd":3,"m":7,"c":367,"score":962400}""", JsonSerializer.Serialize(handed[1]));
        Assert.Equal(
            """{"label":"How close were you to the next letter?","points":"{0} points","best":"This is the best grade there is.","get":"Get a {0} with","morePerfects":"{0} more Perfects","fewerMisses":"{0} fewer Misses","fewerBads":"{0} fewer Bads","fewerGoods":"{0} fewer Goods","fewerGreats":"{0} fewer Greats","moreCombo":"{0} more Combo"}""",
            JsonSerializer.Serialize(handed[2], JsonSerializerOptions.Web));
    }

    private static readonly JudgementCounts RisePlay = new(789, 29, 10, 3, 7, 367);

    private BunitJSModuleInterop Engine { get; set; } = null!;

    private (IRenderedFragment Dialog, JsonElement Constants, object? Mix) OpenAndCatchWhatTheScriptIsHanded(MixEnum mix)
    {
        var script = JSInterop.SetupModule("./js/score-breakdown.js");
        Engine = script.SetupModule("createScoreBreakdown", _ => true);
        Engine.Mode = JSRuntimeMode.Loose;

        var dialog = RenderDialog(962_400, RisePlay, mix: mix);

        dialog.WaitForAssertion(() => Assert.Single(script.Invocations["createScoreBreakdown"]));
        var handed = script.Invocations["createScoreBreakdown"].Single().Arguments;
        return (dialog, (JsonElement)handed[0]!, handed[1]);
    }

    [Fact]
    [Trait("Verifies", "PSCALC-022")]
    public void APlayWithoutAScoreRendersNothing()
    {
        var cut = RenderDialog(null, new JudgementCounts(500, 40, 9, 6, 22));

        cut.WaitForAssertion(() =>
            Assert.Empty(cut.FindAll("[data-testid=score-breakdown-dialog]")));
    }
}
