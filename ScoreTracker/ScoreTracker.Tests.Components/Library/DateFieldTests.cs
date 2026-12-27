using System.Globalization;
using Bunit;
using Microsoft.AspNetCore.Components;
using ScoreTracker.Components;
using Xunit;

namespace ScoreTracker.Tests.Components.Library;

public sealed class DateFieldTests : ComponentTestBase
{
    private static readonly DateOnly Today = new(2026, 10, 21);

    private readonly List<DateOnly?> _heard = [];

    public DateFieldTests()
    {
        this.RenderInteractive();
    }

    [Fact]
    public async Task AWholeDayIsToldAndTheLineUnderTheBoxSaysItInWords()
    {
        var field = Draw(p => p.Add(f => f.Note, "Without a day the invite never expires."));
        Assert.Equal(("", "Without a day the invite never expires.", true), (InTheBox(field), Under(field), field.Find("input").HasAttribute("data-empty")));

        await PickAsync(field, "2026-10-28");

        Assert.Equal([new DateOnly(2026, 10, 28)], _heard);
        Assert.Equal(("2026-10-28", "Wednesday, 28 Oct 2026", false), (InTheBox(field), Under(field), field.Find("input").HasAttribute("data-empty")));
        await PickAsync(field, "");
        Assert.Equal([new DateOnly(2026, 10, 28), null], _heard);
        Assert.Equal("Without a day the invite never expires.", Under(field));
    }

    [Theory]
    [Trait("Verifies", "LIB-019")]
    [InlineData("2026-09-30", "Pick 1 Oct 2026 or later.")]
    [InlineData("2026-10-22", "Pick 21 Oct 2026 or earlier.")]
    public async Task ADayPastItsLimitsStaysAndIsSaidOnLeaving(string day, string says)
    {
        var field = Draw(p => p.Add(f => f.Min, new DateOnly(2026, 10, 1)).Add(f => f.Max, Today).Add(f => f.Value, Today));
        Assert.Equal(("2026-10-01", "2026-10-21"), (field.Find("input").GetAttribute("min"), field.Find("input").GetAttribute("max")));

        await WriteAsync(field, on: true);
        await PickAsync(field, day);
        Assert.Empty(field.FindAll(".error"));
        await WriteAsync(field, on: false);

        Assert.Equal((day, says, "true"), (InTheBox(field), Wrong(field), field.Find("input").GetAttribute("aria-invalid")));
        Assert.Equal([DateOnly.Parse(day, CultureInfo.InvariantCulture)], _heard);
        await PickAsync(field, "2026-10-15");
        Assert.Empty(field.FindAll(".error"));
    }

    [Fact]
    [Trait("Verifies", "LIB-019")]
    public void WhenItsFirstDayMovesPastItItSaysSoAtOnce()
    {
        var to = Draw(p => p.Add(f => f.Value, new DateOnly(2026, 10, 5)).Add(f => f.Min, new DateOnly(2026, 10, 1)));

        to.SetParametersAndRender(p => p.Add(f => f.Min, new DateOnly(2026, 10, 12)));

        Assert.Equal("Pick 12 Oct 2026 or later.", Wrong(to));
        Assert.Empty(_heard);
    }

    [Theory]
    [Trait("Verifies", "LIB-019")]
    [InlineData(null)]
    [InlineData("20266-10-21")]
    public async Task HalfADayIsNeverToldAndLeavingSaysWhatIsMissing(string? typed)
    {
        var field = Draw(p => p.Add(f => f.Value, Today));
        await WriteAsync(field, on: true, isHalfTyped: typed == null);
        if (typed != null) await PickAsync(field, typed);
        Assert.Empty(field.FindAll(".error"));

        await WriteAsync(field, on: false, isHalfTyped: typed == null);
        Assert.Equal("Type the whole day, or clear the box.", Wrong(field));
        Assert.Empty(_heard);

        await WriteAsync(field, on: true, isHalfTyped: typed == null);
        Assert.Single(field.FindAll(".error"));
        await PickAsync(field, "2026-10-20");
        Assert.Empty(field.FindAll(".error"));
        Assert.Equal([new DateOnly(2026, 10, 20)], _heard);
    }

    [Theory]
    [InlineData("en-US", "Thursday, 1 Oct 2026")]
    [InlineData("en-ZW", "Thursday, 1 Oct 2026")]
    [InlineData("es-ES", "jueves, 1 de octubre de 2026")]
    [InlineData("fr-FR", "jeudi 1 octobre 2026")]
    [InlineData("it-IT", "giovedì 1 ottobre 2026")]
    [InlineData("ja-JP", "2026年10月1日木曜日")]
    [InlineData("ko-KR", "2026년 10월 1일 목요일")]
    [InlineData("pt-BR", "quinta-feira, 1 de outubro de 2026")]
    public void TheWordsAreThePagesWhateverTheBrowserWritesInTheBox(string language, string says)
    {
        var before = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(language);
            Assert.Equal(("2026-10-01", says), (InTheBox(Draw(p => p.Add(f => f.Value, new DateOnly(2026, 10, 1)))), Under(Draw(p => p.Add(f => f.Value, new DateOnly(2026, 10, 1))))));
        }
        finally
        {
            CultureInfo.CurrentUICulture = before;
        }
    }

    [Fact]
    [Trait("Verifies", "LIB-018")]
    public async Task NewsFromThePageWaitsUntilTheReaderHasLeft()
    {
        var field = Draw(p => p.Add(f => f.Value, Today));
        await WriteAsync(field, on: true);
        field.SetParametersAndRender(p => p.Add(f => f.Value, new DateOnly(2026, 9, 22)));
        Assert.Equal(("2026-10-21", "1"), (InTheBox(field), field.Find("input").GetAttribute("data-put")));

        await WriteAsync(field, on: false);
        Assert.Equal(("2026-09-22", "2"), (InTheBox(field), field.Find("input").GetAttribute("data-put")));

        await PickAsync(field, "2026-10-01");
        field.SetParametersAndRender(p => p.Add(f => f.Value, new DateOnly(2026, 10, 1)));
        Assert.Equal("2", field.Find("input").GetAttribute("data-put"));
    }

    [Fact]
    [Trait("Verifies", "LIB-021")]
    public async Task HalfADayTakenBackIsTheDayThePageHas()
    {
        var field = Draw(p => p.Add(f => f.Value, Today));
        await WriteAsync(field, on: true);
        await WriteAsync(field, on: false, isHalfTyped: true);
        Assert.Equal("Type the whole day, or clear the box.", Wrong(field));

        await field.Find("input").TriggerEventAsync("onwriting", new WritingEventArgs { IsTakenBack = true });

        Assert.Equal(("2026-10-21", 0, "2"), (InTheBox(field), field.FindAll(".error").Count, field.Find("input").GetAttribute("data-put")));
        Assert.Empty(_heard);
    }

    [Fact]
    public void OnlyWhatMayStayEmptyHasAnXAndWhatIsOffSaysWhy()
    {
        Assert.Empty(Draw(_ => { }).FindAll("[data-clear]"));
        Assert.Equal("Clear", Draw(p => p.Add(f => f.Optional, true)).Find("[data-clear]").GetAttribute("aria-label"));

        var off = Draw(p => p.Add(f => f.Optional, true).Add(f => f.Value, Today).Add(f => f.Disabled, true).Add(f => f.Why, "The week has started."));
        Assert.Empty(off.FindAll("[data-clear]"));
        Assert.Equal("The week has started.", Under(off));
        Assert.Equal("Wednesday, 21 Oct 2026", Under(Draw(p => p.Add(f => f.Value, Today).Add(f => f.Disabled, true))));
    }

    [Fact]
    [Trait("Verifies", "LIB-002")]
    public async Task AScreenReaderHearsTheDayInWordsAndNothingWhereNothingIsSaid()
    {
        var field = Draw(_ => { });
        Assert.Null(field.Find("input").GetAttribute("aria-describedby"));
        Assert.Equal("\u00a0", field.Find(".help").TextContent);

        await PickAsync(field, "2026-10-21");

        Assert.Equal("Wednesday, 21 Oct 2026", field.Find($"#{field.Find("input").GetAttribute("aria-describedby")}").TextContent);
        Assert.Equal("9999-12-31", field.Find("input").GetAttribute("max"));
    }

    private IRenderedComponent<DateField> Draw(Action<ComponentParameterCollectionBuilder<DateField>> more) => RenderComponent<DateField>(p =>
    {
        p.Add(f => f.Label, "Expires").Add(f => f.ValueChanged, EventCallback.Factory.Create<DateOnly?>(this, _heard.Add));
        more(p);
    });

    private static Task PickAsync(IRenderedFragment field, string day) => field.Find("input").ChangeAsync(new ChangeEventArgs { Value = day });

    private static Task WriteAsync(IRenderedFragment field, bool on, bool isHalfTyped = false) => field.Find("input").TriggerEventAsync("onwriting", new WritingEventArgs { On = on, IsHalfTyped = isHalfTyped });

    private static string? InTheBox(IRenderedFragment field) => field.Find("input").GetAttribute("value");

    private static string Under(IRenderedFragment field) => field.Find(".help").TextContent;

    private static string Wrong(IRenderedFragment field) => field.Find(".error").TextContent.Trim();
}
