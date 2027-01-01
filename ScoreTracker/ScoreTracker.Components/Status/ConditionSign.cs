using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;

namespace ScoreTracker.Components;

internal static class ConditionSign
{
    private static string? PictureOf(Condition condition) => condition switch
    {
        Condition.Fine => "check-circle",
        Condition.Broken => "error",
        Condition.NeedsALook => "warning",
        Condition.GoesOn => "pause",
        Condition.WaitsForYou => "arrow-forward",
        Condition.AtItsHour => "hourglass-empty",
        Condition.Unknown => "cloud-off",
        _ => null
    };

    public static RenderFragment Draw(Condition condition, string? says = null) => builder =>
    {
        if (PictureOf(condition) is not { } picture) return;
        builder.OpenElement(0, "svg");
        builder.AddAttribute(1, "class", "piu-icon sign");
        builder.AddAttribute(2, "viewBox", "0 0 24 24");
        builder.AddAttribute(3, "data-condition", condition.Name());
        builder.AddAttribute(4, "role", says == null ? null : "img");
        builder.AddAttribute(5, "aria-label", says);
        builder.AddAttribute(6, "aria-hidden", says == null ? "true" : null);
        builder.AddContent(7, IconArt.Of(picture));
        builder.CloseElement();
    };

    public static string? AloneIn(IStringLocalizer l, Condition condition) => condition switch
    {
        Condition.Fine => l["Library: Good"].Value,
        Condition.Broken => l["Not good"].Value,
        Condition.NeedsALook => l["Look at this"].Value,
        _ => null
    };
}
