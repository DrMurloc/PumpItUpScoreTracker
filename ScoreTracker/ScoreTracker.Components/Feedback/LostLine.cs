using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;

namespace ScoreTracker.Components;

public static class LostLine
{
    public static RenderFragment Words(IStringLocalizer L) => builder =>
    {
        builder.OpenElement(0, "template");
        builder.AddAttribute(1, "data-waiting", true);
        builder.AddContent(2, IconArt.Draw(IconName.Offline));
        builder.OpenElement(3, "span");
        builder.AddAttribute(4, "class", "label");
        builder.AddContent(5, L["Waiting for the connection"].Value);
        builder.CloseElement();
        builder.CloseElement();
    };
}
