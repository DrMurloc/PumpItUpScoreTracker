using System.Globalization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using ScoreTracker.Components;

namespace ScoreTracker.Tests.E2E.Storybook.Lab;

public sealed class Numbers : ComponentBase, IDisposable
{
    private static readonly string[] Languages = ["en", "pt", "fr"];

    private readonly Dictionary<string, decimal?> _amounts = Languages.ToDictionary(language => language, _ => (decimal?)null);
    private Timer? _timer;
    private int _ticks;
    private int _told;
    private int? _cards = 7;
    private int _toldTheDay;
    private DateOnly? _day;
    private int? _below = 1;
    private int? _above = 2;

    protected override void OnAfterRender(bool firstRender)
    {
        if (firstRender) _timer = new Timer(_ => InvokeAsync(Tick), null, 400, 400);
    }

    public void Dispose() => _timer?.Dispose();

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        builder.AddContent(0, Draw.Box("div style=height:12rem;overflow:hidden", Draw.All([Draw.Box("b id=ticks", Draw.Words(_ticks)), Draw.Box("p id=page-cards", Draw.Words($"[{_cards}], told {_told}")), Draw.Box("p id=page-day", Draw.Words($"[{_day:yyyy-MM-dd}], told {_toldTheDay}")), Draw.Box("p id=page-levels", Draw.Words($"[{_below}] to [{_above}]")),
            .. Languages.Select(language => Draw.Box($"p id=page-{language}", Draw.Words($"[{_amounts[language]?.ToString(CultureInfo.InvariantCulture)}]")))])));
        builder.AddContent(1, Draw.Part<NumberField<int>>(("Label", "Cards per draw"), ("Min", 1), ("Max", 30), ("Buttons", true), ("Quick", new[] { 3, 10 }), ("Unit", "cards"), ("Value", _cards), ("id", "cards"), ("ValueChanged", EventCallback.Factory.Create<int?>(this, cards =>
        {
            _told++;
            _cards = cards;
        }))));
        builder.AddContent(2, Draw.All(Languages.Select(language => Draw.Part<NumberField<decimal>>(("Label", $"Amount in {language}"), ("Min", 0m), ("Step", 0.01m), ("lang", language), ("Value", _amounts[language]), ("id", language),
            ("ValueChanged", EventCallback.Factory.Create<decimal?>(this, amount => _amounts[language] = amount)))).ToArray()));
        builder.AddContent(3, Draw.Part<Field>(("Label", "Levels"), ("id", "levels"), ("ChildContent", Draw.All(Draw.Words("From "), Level("Levels below", _below, level => _below = level), Draw.Words(" below mine to "), Level("Levels above", _above, level => _above = level), Draw.Words(" above")))));
        builder.AddContent(4, Draw.Part<DateField>(("Label", "Expires"), ("Optional", true), ("Min", new DateOnly(2026, 10, 1)), ("Max", new DateOnly(2026, 12, 31)), ("Value", _day), ("id", "day"), ("ValueChanged", EventCallback.Factory.Create<DateOnly?>(this, day =>
        {
            _toldTheDay++;
            _day = day;
        }))));
        builder.AddMarkupContent(5, """<p><input id="own" aria-label="A box of the page" /></p><p style="height:60rem"></p>""");
    }

    private RenderFragment Level(string label, int? value, Action<int?> hears) =>
        Draw.Part<NumberField<int>>(("Label", label), ("Inline", true), ("Min", 0), ("Max", 5), ("Value", value), ("ValueChanged", EventCallback.Factory.Create(this, hears)));

    private void Tick()
    {
        _ticks++;
        StateHasChanged();
    }
}
