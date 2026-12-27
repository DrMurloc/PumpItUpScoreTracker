using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;

namespace ScoreTracker.Components;

internal static class PlayerSigns
{
    public static RenderFragment Of(PlayerMark mark, IStringLocalizer l, string you = "piu-sign", PlayerCard? player = null) => builder =>
    {
        if (mark == PlayerMark.You)
        {
            builder.OpenElement(0, "span");
            builder.AddAttribute(1, "class", you);
            builder.AddAttribute(2, "style", "--m:var(--you)");
            builder.AddContent(3, l["You"]);
            builder.CloseElement();
        }

        if (mark is PlayerMark.Rival or PlayerMark.Both) builder.AddContent(4, Sign("--m:var(--rival)", l["Rival"], IconName.Rivals));
        if (mark is PlayerMark.Community or PlayerMark.Both) builder.AddContent(5, Sign("--m:var(--community)", l["In your communities"], IconName.Communities));
        if (mark != PlayerMark.Country || player?.Country == null) return;
        builder.OpenComponent<CountrySign>(6);
        builder.AddComponentParameter(7, nameof(CountrySign.Country), player.Country);
        builder.AddComponentParameter(8, nameof(CountrySign.Flag), player.Flag);
        builder.CloseComponent();
    };

    private static RenderFragment Sign(string color, string says, IconName picture) => builder =>
    {
        builder.OpenElement(0, "span");
        builder.AddAttribute(1, "class", "piu-sign");
        builder.AddAttribute(2, "style", color);
        builder.OpenElement(3, "svg");
        builder.AddAttribute(4, "class", "piu-icon");
        builder.AddAttribute(5, "viewBox", "0 0 24 24");
        builder.AddAttribute(6, "role", "img");
        builder.AddAttribute(7, "aria-label", says);
        builder.AddContent(8, IconArt.Of(picture));
        builder.CloseElement();
        builder.CloseElement();
    };
}
