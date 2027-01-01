using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;
using ScoreTracker.Components.Theming;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Components;

internal sealed record Bubble(ChartType Type, int? Level, LegacySlot? Slot, int? Players, MixEnum Mix)
{
    public string Says { get; init; } = "";

    public BubbleGlow Glow { get; init; }

    public bool IsOff { get; init; }

    public bool IsNamed { get; init; }

    public string? Style { get; init; }

    public IReadOnlyDictionary<string, object>? More { get; init; }

    public static Bubble Of(Chart chart, MixEnum mix, BubbleGlow glow) => Unlit(chart, mix) with { Glow = glow };

    public static string AloudOf(Chart chart, MixEnum mix, IStringLocalizer l) => Unlit(chart, mix).Aloud(l);

    public static double RowWidthOf(ChartItem item) => (Unlit(item.Chart, item.Mix) with { IsNamed = item.IsOneOfManyMixes }).RowWidth;

    public string Aloud(IStringLocalizer l)
    {
        string side = Type switch
        {
            ChartType.Double => l["Double"],
            ChartType.HalfDouble => l["Half-Double"],
            ChartType.SinglePerformance => l["Single Performance"],
            ChartType.DoublePerformance => l["Double Performance"],
            _ => l["Single"]
        };
        return Players is { } players ? l["Co-op, {0} players, level {1}", players, Level ?? 0]
            : Slot is { } name ? $"{name.GetName()} {Level}, {side}"
            : Type == ChartType.CoOp ? l["Co-op, {0} players", Level ?? 0]
            : Level is { } level ? $"{side} {level}"
            : l["{0}, no level yet", side];
    }

    public RenderFragment Drawn(IStringLocalizer l) =>
        IsAnOldNumber ? Written("data-slot", ThemeScales.SlotSlug(null), TrailWords.SideOf(Type, l), Level?.ToString() ?? "?")
        : GamePictures.IsLabel(Mix, Type, Slot, Players) ? Written("data-slot", Color, Players is { } players ? l["Co-op ×{0}", players] : Slot?.GetName() ?? ChartType.HalfDouble.GetShortHand(), Level?.ToString() ?? "?")
        : Level is not { } level ? Written("data-none", Circle, Short, null)
        : new GamePicture("piu-bubble", GamePictures.Bubble(Mix, Type, $"{Type.GetShortHand()}{level}"), PictureShapes.Of(Mix, Type), PictureShapes.Bubble)
        {
            Says = Says, Words = Short, InACircleFor = Circle, Style = Style, More = More,
            Marks = new Dictionary<string, string?> { ["data-off"] = IsOff.When(), ["data-glow"] = Mix.HasHardmode() ? Glow.Word() : null }
        }.Drawn;

    private static Bubble Unlit(Chart chart, MixEnum mix) => new(chart.Type, chart.Level, chart.Slot, GamePictures.PlayersBesideItsLevel(chart), mix);

    private bool IsAnOldNumber => IsNamed && Slot == null && Mix.HasTheOldScale();

    private double RowWidth => IsAnOldNumber || Slot != null || Players != null ? 7.5 : GamePictures.IsLabel(Mix, Type, Slot, Players) ? 4.125 : 2.875;

    private string Circle => Type switch
    {
        ChartType.CoOp => "coop",
        ChartType.Double or ChartType.HalfDouble or ChartType.DoublePerformance => "d",
        _ => "s"
    };

    private string Short => Type == ChartType.CoOp ? $"×{Level}" : $"{Type.GetShortHand()}{Level?.ToString() ?? "?"}";

    private string Color => Players != null ? "coop" : Slot != null ? ThemeScales.SlotSlug(Slot) : "hd";

    private RenderFragment Written(string look, string kind, string words, string? level) => builder =>
    {
        builder.OpenElement(0, "span");
        builder.AddMultipleAttributes(1, More!);
        builder.AddAttribute(2, "class", "piu-bubble");
        builder.AddAttribute(3, "role", Says.Length > 0 ? "img" : null);
        builder.AddAttribute(4, "aria-label", Says.Length > 0 ? Says : null);
        builder.AddAttribute(5, "aria-hidden", Says.Length > 0 ? null : "true");
        builder.AddAttribute(6, look, kind);
        builder.AddAttribute(7, "data-off", IsOff.When());
        builder.AddAttribute(8, "style", Style);
        builder.OpenElement(9, "b");
        builder.AddContent(10, words);
        builder.CloseElement();
        if (level != null)
        {
            builder.OpenElement(11, "i");
            builder.AddContent(12, level);
            builder.CloseElement();
        }

        builder.CloseElement();
    };
}
