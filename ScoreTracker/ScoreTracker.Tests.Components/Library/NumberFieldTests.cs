using Bunit;
using Microsoft.AspNetCore.Components;
using ScoreTracker.Components;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class NumberFieldTests : ComponentTestBase
{
    private readonly List<int?> _heard = [];

    public NumberFieldTests()
    {
        this.RenderInteractive();
    }

    [Fact]
    [Trait("Verifies", "LIB-019")]
    public async Task SixtyWhereThirtyIsTheMostStaysSixtySaysWhatTheMostIsAndIsNeverTold()
    {
        var field = Draw(p => p.Add(f => f.Value, 7).Add(f => f.Min, 1).Add(f => f.Max, 30).Add(f => f.Note, "For one draw."));

        await WriteAsync(field, on: true);
        await TypeAsync(field, "60");
        Assert.Empty(field.FindAll(".error"));
        await WriteAsync(field, on: false);
        Assert.Equal(("60", "Pick 30 or fewer.", "true"), (TextIn(field), Wrong(field), field.Find("input").GetAttribute("aria-invalid")));

        await WriteAsync(field, on: true);
        await TypeAsync(field, "6");
        Assert.Empty(field.FindAll(".error"));
        Assert.Equal([6], _heard);

        await TypeAsync(field, "0");
        await WriteAsync(field, on: false);
        Assert.Equal(("0", "Pick 1 or more."), (TextIn(field), Wrong(field)));
        Assert.Equal([6], _heard);
    }

    [Fact]
    public async Task ANumberThatFitsOnlyOnceTheLimitHasMovedIsToldThen()
    {
        var field = Draw(p => p.Add(f => f.Value, 7).Add(f => f.Max, 30));
        await TypeAsync(field, "60");
        Assert.Empty(_heard);

        field.SetParametersAndRender(p => p.Add(f => f.Max, 100));

        Assert.Equal([60], _heard);
        Assert.Equal(("60", 0), (TextIn(field), field.FindAll(".error").Count));
        field.SetParametersAndRender(p => p.Add(f => f.Value, 60).Add(f => f.Max, 50));
        Assert.Equal("Pick 50 or fewer.", Wrong(field));
        Assert.Single(_heard);
    }

    [Theory]
    [Trait("Verifies", "LIB-019")]
    [InlineData("en", "17,737.55", "1,234.5")]
    [InlineData("pt-BR", "17.737,55", "1.234,5")]
    [InlineData("es-ES", "17.737,55", "1.234,5")]
    [InlineData("fr-FR", "17\u202f737,55", "1\u202f234,5")]
    [InlineData("ko-KR", "17,737.55", "1,234.5")]
    public async Task ItIsWrittenAndReadThePagesWay(string language, string written, string typed)
    {
        var heard = new List<decimal?>();
        var field = RenderComponent<NumberField<decimal>>(p => p.Add(f => f.Label, "PUMBILITY").Add(f => f.Value, 17737.55m).Add(f => f.Min, 0m).Add(f => f.Step, 0.01m).AddUnmatched("lang", language)
            .Add(f => f.ValueChanged, EventCallback.Factory.Create<decimal?>(this, heard.Add)));
        Assert.Equal((written, "decimal", "0.01", "17737.55"), (TextIn(field), field.Find("input").GetAttribute("inputmode"), field.Find("input").GetAttribute("data-by"), field.Find("input").GetAttribute("aria-valuenow")));

        await TypeAsync(field, typed);

        Assert.Equal([1234.5m], heard);
        Assert.Equal(language, field.Find(".piu-field").GetAttribute("lang"));
    }

    [Fact]
    public async Task AnEmptyBoxIsNotZeroAndDigitsOfAnotherWidthAreDigits()
    {
        var field = Draw(p => p.Add(f => f.Value, 7));

        await TypeAsync(field, "");
        await TypeAsync(field, "0");
        await TypeAsync(field, "\uff11\uff12");

        Assert.Equal([null, 0, 12], _heard);
        Assert.Equal("", TextIn(Draw(_ => { })));
        Assert.False(Draw(_ => { }).Find("input").HasAttribute("aria-valuenow"));
    }

    [Fact]
    [Trait("Verifies", "LIB-019")]
    public async Task ANumberItsTypeHasNoRoomForStaysAndIsPastTheLimit()
    {
        var field = Draw(_ => { });

        await TypeAsync(field, "123,456,789,012");
        Assert.Equal(("123,456,789,012", "Pick 2,147,483,647 or fewer."), (TextIn(field), Wrong(field)));
        await TypeAsync(field, "-123,456,789,012");
        Assert.Equal("Pick -2,147,483,648 or more.", Wrong(field));
        Assert.Empty(_heard);
    }

    [Fact]
    [Trait("Verifies", "LIB-018")]
    public async Task ThePagesAnswerToTheNumberItWasToldWritesNothingAndNewsOfItsOwnWaits()
    {
        var field = Draw(p => p.Add(f => f.Value, 7));
        await WriteAsync(field, on: true);
        await TypeAsync(field, "1,234");
        field.SetParametersAndRender(p => p.Add(f => f.Value, 1234));
        Assert.Equal(("1,234", "1"), (TextIn(field), field.Find("input").GetAttribute("data-put")));

        field.SetParametersAndRender(p => p.Add(f => f.Value, 1000));
        Assert.Equal("1,234", TextIn(field));
        await WriteAsync(field, on: false);
        Assert.Equal(("1,000", "2"), (TextIn(field), field.Find("input").GetAttribute("data-put")));
        Assert.Equal([1234], _heard);
    }

    [Fact]
    public async Task WhatThePageFindsWrongIsSaidToo()
    {
        var field = Draw(p => p.Add(f => f.Value, 958).Add(f => f.Max, 9999));

        await WriteAsync(field, on: true);
        field.SetParametersAndRender(p => p.Add(f => f.Error, "This play has 987 notes."));
        Assert.Empty(field.FindAll(".error"));
        await WriteAsync(field, on: false);
        Assert.Equal("This play has 987 notes.", Wrong(field));
        await TypeAsync(field, "10,000");
        Assert.Equal("Pick 9,999 or fewer.", Wrong(field));
    }

    [Theory]
    [InlineData(1, true, false)]
    [InlineData(7, false, false)]
    [InlineData(30, false, true)]
    public void PlusAndMinusGoGreyAtTheirEndAndTheKeyboardUsesUpAndDown(int value, bool hasNoLess, bool hasNoMore)
    {
        var field = Draw(p => p.Add(f => f.Value, value).Add(f => f.Min, 1).Add(f => f.Max, 30).Add(f => f.Buttons, true));
        var buttons = field.FindAll("[data-nudge]");

        Assert.Equal(["-1", "1"], buttons.Select(button => button.GetAttribute("data-nudge")));
        Assert.Equal([hasNoLess, hasNoMore], buttons.Select(button => button.HasAttribute("data-end")));
        Assert.Equal([hasNoLess ? "true" : null, hasNoMore ? "true" : null], buttons.Select(button => button.GetAttribute("aria-disabled")));
        Assert.All(buttons, button => Assert.Equal("-1", button.GetAttribute("tabindex")));
        Assert.Equal("buttons", field.Find(".piu-box").GetAttribute("data-number-box"));
        Assert.Empty(Draw(_ => { }).FindAll("[data-nudge]"));
    }

    [Fact]
    public async Task ThePickedOneAmongTheQuickOnesIsTheNumberInTheBox()
    {
        var field = Draw(p => p.Add(f => f.Value, 7).Add(f => f.Quick, [3, 7, 1000]));
        Assert.Equal(["3", "7", "1,000"], field.FindAll("[data-quick]").Select(button => button.TextContent));
        Assert.Equal(["false", "true", "false"], Pressed());

        await TypeAsync(field, "1,000");

        Assert.Equal(["false", "false", "true"], Pressed());
        Assert.Equal("Cards per draw", field.Find(".quick").GetAttribute("aria-label"));
        return;

        IEnumerable<string?> Pressed() => field.FindAll("[data-quick]").Select(button => button.GetAttribute("aria-pressed"));
    }

    [Fact]
    [Trait("Verifies", "LIB-002")]
    public void ItIsDescribedByItsUnitAndByWhatIsWrong()
    {
        var field = Draw(p => p.Add(f => f.Value, 5).Add(f => f.Min, 10).Add(f => f.Unit, "sec"));

        Assert.Equal(["sec", "Pick 10 or more."], field.Find("input").GetAttribute("aria-describedby")!.Split(' ').Select(id => field.Find($"#{id}").TextContent.Trim()));
        Assert.Equal(("10", "5", null), (field.Find("input").GetAttribute("aria-valuemin"), field.Find("input").GetAttribute("aria-valuenow"), field.Find("input").GetAttribute("aria-valuemax")));
    }

    [Fact]
    [Trait("Verifies", "LIB-019")]
    public async Task InASentenceTheFieldAroundSaysWhatIsWrongOneAfterTheOther()
    {
        var sentence = RenderComponent<Field>(p => p.Add(f => f.Label, "Levels").Add(f => f.Note, "Follows your level.").AddChildContent(builder =>
        {
            foreach (var (label, value) in new[] { ("Levels below", 1), ("Levels above", 2) })
            {
                builder.OpenComponent<NumberField<int>>(0);
                builder.SetKey(label);
                builder.AddComponentParameter(1, "Inline", true);
                builder.AddComponentParameter(2, "Label", label);
                builder.AddComponentParameter(3, "Value", (int?)value);
                builder.AddComponentParameter(4, "Max", (int?)(value == 1 ? 5 : 3));
                builder.CloseComponent();
            }
        }));
        Assert.Equal(["Levels below", "Levels above"], Boxes().Select(box => box.GetAttribute("aria-label")));
        Assert.Empty(sentence.FindAll(".piu-field .piu-field, .error"));

        await Boxes()[0].ChangeAsync(new ChangeEventArgs { Value = "9" });
        await Boxes()[1].ChangeAsync(new ChangeEventArgs { Value = "9" });
        Assert.Equal("Pick 5 or fewer.", Wrong(sentence));
        Assert.All(Boxes(), box => Assert.Equal((sentence.Find(".error").Id, "true"), (box.GetAttribute("aria-describedby"), box.GetAttribute("aria-invalid"))));

        await Boxes()[0].ChangeAsync(new ChangeEventArgs { Value = "4" });
        Assert.Equal(("Pick 3 or fewer.", null), (Wrong(sentence), Boxes()[0].GetAttribute("aria-invalid")));
        await Boxes()[1].ChangeAsync(new ChangeEventArgs { Value = "3" });
        Assert.Empty(sentence.FindAll(".error"));
        return;

        IRefreshableElementCollection<AngleSharp.Dom.IElement> Boxes() => sentence.FindAll("input");
    }

    [Fact]
    [Trait("Verifies", "LIB-019")]
    public async Task InASentenceWithoutAFieldAroundItSaysItItself()
    {
        var number = Draw(p => p.Add(f => f.Inline, true).Add(f => f.Value, 3).Add(f => f.Min, 1).Add(f => f.Max, 99));
        Assert.Empty(number.FindAll(".wrong"));

        await TypeAsync(number, "0");

        Assert.Equal(("Pick 1 or more.", number.Find(".wrong").Id), (number.Find(".wrong").TextContent.Trim(), number.Find("input").GetAttribute("aria-describedby")));
        Assert.Empty(_heard);
    }

    [Fact]
    [Trait("Verifies", "LIB-021")]
    public async Task TakenBackItHoldsWhatThePageHasAgain()
    {
        var field = Draw(p => p.Add(f => f.Value, 7).Add(f => f.Max, 30));
        await TypeAsync(field, "60");
        Assert.Equal(("Pick 30 or fewer.", "itself"), (Wrong(field), field.Find(".piu-field").GetAttribute("data-error")));

        await field.Find("input").TriggerEventAsync("onwriting", new WritingEventArgs { IsTakenBack = true });

        Assert.Equal(("7", 0), (TextIn(field), field.FindAll(".error").Count));
        Assert.Empty(_heard);
    }

    [Fact]
    public async Task WhatThePageFindsWrongIsNotCountedAsItsOwn()
    {
        var field = Draw(p => p.Add(f => f.Value, 7).Add(f => f.Max, 30).Add(f => f.Error, "Too many for this format."));
        Assert.Equal("", field.Find(".piu-field").GetAttribute("data-error"));

        await TypeAsync(field, "60");

        Assert.Equal("itself", field.Find(".piu-field").GetAttribute("data-error"));
    }

    [Fact]
    public void InAPageThatArrivesWholeTheNumberIsThere()
    {
        this.RenderStatic();

        var field = Draw(p => p.Add(f => f.Value, 1234));

        Assert.Equal(("1,234", null), (TextIn(field), field.Find("input").GetAttribute("data-put")));
    }

    private IRenderedComponent<NumberField<int>> Draw(Action<ComponentParameterCollectionBuilder<NumberField<int>>> more) => RenderComponent<NumberField<int>>(p =>
    {
        p.Add(f => f.Label, "Cards per draw").Add(f => f.ValueChanged, EventCallback.Factory.Create<int?>(this, _heard.Add));
        more(p);
    });

    private static Task TypeAsync(IRenderedFragment field, string text) => field.Find("input").ChangeAsync(new ChangeEventArgs { Value = text });

    private static Task WriteAsync(IRenderedFragment field, bool on) => field.Find("input").TriggerEventAsync("onwriting", new WritingEventArgs { On = on });

    private static string? TextIn(IRenderedFragment field) => field.Find("input").GetAttribute("value");

    private static string Wrong(IRenderedFragment field) => field.Find(".error").TextContent.Trim();
}
