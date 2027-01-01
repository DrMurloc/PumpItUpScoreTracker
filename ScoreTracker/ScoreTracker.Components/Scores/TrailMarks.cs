using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;
using ScoreTracker.Components.Theming;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Components;

internal static class TrailMarks
{
    public static RenderFragment? From(ChartItem item, IStringLocalizer l) => item.Debut is not { } debut ? null : builder =>
    {
        builder.OpenElement(0, "span");
        builder.AddAttribute(1, "class", "piu-from");
        builder.AddAttribute(2, "data-new", (debut == item.Mix).When());
        builder.AddContent(3, TrailWords.From(debut, item.Mix, l));
        builder.CloseElement();
    };

    public static RenderFragment Elsewhere(TrailStop stop, IStringLocalizer l) => builder =>
    {
        builder.OpenElement(0, "span");
        builder.AddAttribute(1, "class", "elsewhere");
        builder.AddAttribute(2, "data-broken", (!new DrawnBest(stop).IsPassed).When());
        builder.OpenElement(3, "small");
        builder.AddAttribute(4, "translate", "no");
        builder.AddContent(5, stop.Mix.GetShortName());
        builder.CloseElement();
        builder.AddContent(6, Best(stop, l));
        builder.CloseElement();
    };

    public static RenderFragment Best(TrailStop stop, IStringLocalizer l) => builder =>
    {
        var best = new DrawnBest(stop);
        if (best.Number is { } number)
        {
            builder.OpenElement(0, "b");
            builder.AddAttribute(1, "style", best.Style);
            builder.AddContent(2, number.ToString("N0"));
            builder.CloseElement();
        }
        else if (best.Letter is { } letter)
        {
            builder.AddContent(3, GameMarks.Letter(letter, stop.Mix, !best.IsPassed));
        }
        else
        {
            builder.OpenElement(4, "b");
            builder.AddAttribute(5, "style", best.Style);
            builder.AddContent(6, best.IsPassed ? l["Passed"] : l["Broken"]);
            builder.CloseElement();
        }

        if (best.IsPassed || best.Number == null && best.Letter == null) return;
        builder.OpenElement(7, "span");
        builder.AddAttribute(8, "class", "piu-hide");
        builder.AddContent(9, $", {l["Broken"]}");
        builder.CloseElement();
    };
}
