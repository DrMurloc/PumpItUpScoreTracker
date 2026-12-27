using Bunit;
using Microsoft.AspNetCore.Components;
using ScoreTracker.Components;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.Storybook.Pages.Scores;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class ScoreFieldTests : ComponentTestBase
{
    private readonly List<int?> _heard = [];

    public ScoreFieldTests()
    {
        this.RenderInteractive();
    }

    [Theory]
    [InlineData(MixEnum.Phoenix2, 986_540, "986,540", "SS+", "3,460 to SSS (next grade)")]
    [InlineData(MixEnum.Phoenix2, 945_000, "945,000", "AA+", "5,000 to AAA (next grade)")]
    [InlineData(MixEnum.Phoenix, 910_000, "910,000", "AA", "15,000 to AA+ (next grade)")]
    [InlineData(MixEnum.Rise, 945_000, "945,000", "AA", "5,000 to S (next grade)")]
    [InlineData(MixEnum.Phoenix2, 998_000, "998,000", "SSS+", "2,000 to a Perfect Game")]
    [InlineData(MixEnum.Phoenix2, 1_000_000, "1,000,000", "SSS+", "")]
    [InlineData(MixEnum.Phoenix2, 986, "986", "F", "499,014 to D (next grade)")]
    [InlineData(MixEnum.Phoenix2, 0, "0", "F", "500,000 to D (next grade)")]
    public void TheGradeIsBesideTheNumberAndUnderItWhatTheNextOneTakes(MixEnum mix, int score, string text, string grade, string line)
    {
        var field = Draw(p => p.Add(f => f.Value, score), mix);

        Assert.Equal((text, grade, line), (TextIn(field), GradeOf(field), LineOf(field)));
        Assert.Empty(field.Find(".rest").Children);
    }

    [Theory]
    [InlineData("", null, "", "000,000", null)]
    [InlineData("98", null, "4 more digitsOnly \u206098", "980,000", null)]
    [InlineData("986", "SS+", "986,000\u2060?Only \u2060986", "986,000", "986000")]
    [InlineData("98612", "SS+", "1 more digitOnly \u206098,612", "986,120", null)]
    [InlineData("1000", "SSS+", "1,000,000\u2060?Only \u20601,000", "1,000,000", "1000000")]
    [InlineData("099", "F", "3 more digitsOnly \u206099", "099,000", null)]
    public void ANumberThatIsNotWholeShowsThePlacesStillToComeAndOffersTheZerosOnlyForThreeDigits(string typed, string? grade, string line, string places, string? offer)
    {
        var field = RenderComponent<HalfTypedScoreField>(p => p.Add(f => f.Label, "Score").Add(f => f.Mix, MixEnum.Phoenix2).Add(f => f.Typed, typed));

        Assert.Equal((grade, line, places, offer), (GradeOf(field), LineOf(field), field.Find(".rest").TextContent, field.FindAll("[data-fill]").SingleOrDefault()?.GetAttribute("data-fill")));
        Assert.Equal((typed.Length > 2, offer != null), (field.Find(".piu-scorefield").HasAttribute("data-guess"), field.Find(".piu-scorefield").HasAttribute("data-offer")));
    }

    [Fact]
    public async Task ThePageHearsAWholeNumberWithAndWithoutCommasAndNothingForAPartOfOne()
    {
        var field = Draw(_ => { });

        foreach (var text in new[] { "9", "986", "986,54", "986,540", "986540", "986,54", "", "1,000,000", "1,000,001" }) await TypeAsync(field, text);

        Assert.Equal([986_540, null, 1_000_000, null], _heard);
        Assert.Equal("9", field.Find("input").GetAttribute("data-heard"));
    }

    [Fact]
    public void OverTheLimitTheBoxSaysWhatAScoreCanBe()
    {
        var field = Draw(p => p.Add(f => f.Value, 1_000_001));

        Assert.Equal(("A score is a number from 0 to 1,000,000.", null), (LineOf(field), GradeOf(field)));
        Assert.Equal("itself", field.Find(".piu-scorefield").GetAttribute("data-error"));
        Assert.Equal(("true", field.Find(".line").Id), (field.Find("input").GetAttribute("aria-invalid"), field.Find("input").GetAttribute("aria-describedby")));
    }

    [Fact]
    public async Task AShortNumberCountsOnceTheReaderSaysThatItIsAllAndNoLongerWhenTheyTypeOn()
    {
        var field = Draw(_ => { });
        await TypeAsync(field, "986");
        Assert.Empty(_heard);

        await field.Find("input").TriggerEventAsync("onwriting", new WritingEventArgs { ThatIsAll = true });
        Assert.Equal([986], _heard);
        Assert.Equal("986", field.Find(".piu-scorefield").GetAttribute("data-exact"));

        await TypeAsync(field, "986,5");
        await TypeAsync(field, "986");
        Assert.Equal([986, null], _heard);
        Assert.False(field.Find(".piu-scorefield").HasAttribute("data-exact"));
    }

    [Fact]
    [Trait("Verifies", "LIB-018")]
    public async Task WhatIsTypedStaysWhenThePageHandsItBackAndAnotherNumberWaitsUntilTheReaderHasStopped()
    {
        var field = Draw(p => p.Add(f => f.Value, 986_540));
        await WriteAsync(field, on: true);
        await TypeAsync(field, "986,54");
        field.SetParametersAndRender(p => p.Add(f => f.Value, null));
        Assert.Equal(("986,54", "1"), (TextIn(field), field.Find("input").GetAttribute("data-put")));

        field.SetParametersAndRender(p => p.Add(f => f.Value, 990_000));
        Assert.Equal("986,54", TextIn(field));

        await WriteAsync(field, on: false);
        Assert.Equal(("990,000", "2", "5,000 to SSS+ (next grade)"), (TextIn(field), field.Find("input").GetAttribute("data-put"), LineOf(field)));
    }

    [Fact]
    public async Task ANumberThatIsTakenBackMakesWayForTheOneThePageHas()
    {
        var field = Draw(p => p.Add(f => f.Value, 986_540));
        await TypeAsync(field, "1,000,001");

        await field.Find("input").TriggerEventAsync("onwriting", new WritingEventArgs { IsTakenBack = true });

        Assert.Equal(("986,540", "2", "3,460 to SSS (next grade)"), (TextIn(field), field.Find("input").GetAttribute("data-put"), LineOf(field)));
    }

    [Fact]
    public async Task WhatTheScriptPaintsIsLeftAloneWhileTheReaderTypes()
    {
        var field = Draw(p => p.Add(f => f.Value, 986_540));
        var before = (field.Find(".line").InnerHtml, field.Find(".rest").InnerHtml);

        await TypeAsync(field, "990,00");
        await TypeAsync(field, "990,000");

        Assert.Equal(before, (field.Find(".line").InnerHtml, field.Find(".rest").InnerHtml));
    }

    [Fact]
    public void ItTakesTheWordsOfEveryField()
    {
        var field = Draw(p => p.Add(f => f.Note, "From the result screen.").Add(f => f.Optional, true).Add(f => f.Error, "That chart has no such score.").Add(f => f.Disabled, true));

        Assert.Equal(("Score optional", "From the result screen.", "That chart has no such score."), (field.Find("label").TextContent, field.Find(".help").TextContent, LineOf(field)));
        Assert.Equal($"{field.Find(".line").Id} {field.Find(".help").Id}", field.Find("input").GetAttribute("aria-describedby"));
        Assert.True(field.Find("input").HasAttribute("disabled"));
        Assert.Equal("", field.Find(".piu-scorefield").GetAttribute("data-error"));
    }

    private IRenderedComponent<ScoreField> Draw(Action<ComponentParameterCollectionBuilder<ScoreField>> more, MixEnum mix = MixEnum.Phoenix2) => RenderComponent<ScoreField>(p =>
    {
        p.Add(f => f.Label, "Score").Add(f => f.Mix, mix).Add(f => f.ValueChanged, EventCallback.Factory.Create<int?>(this, _heard.Add));
        more(p);
    });

    private static Task TypeAsync(IRenderedFragment field, string text) => field.Find("input").ChangeAsync(new ChangeEventArgs { Value = text });

    private static Task WriteAsync(IRenderedFragment field, bool on) => field.Find("input").TriggerEventAsync("onwriting", new WritingEventArgs { On = on });

    private static string? TextIn(IRenderedFragment field) => field.Find("input").GetAttribute("value");

    private static string? GradeOf(IRenderedFragment field) => field.FindAll(".grade > :not([hidden])").SingleOrDefault()?.GetAttribute("data-of");

    private static string LineOf(IRenderedFragment field) => field.Find(".line").TextContent;
}
