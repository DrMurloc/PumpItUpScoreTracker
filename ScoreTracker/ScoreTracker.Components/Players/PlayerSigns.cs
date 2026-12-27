using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;

namespace ScoreTracker.Components;

internal static class PlayerSigns
{
    private static readonly PlayerMark[] Each = [PlayerMark.You, PlayerMark.Rival, PlayerMark.Community, PlayerMark.Country];

    public static RenderFragment In(PlayerGroups? groups, Func<PlayerGroup?, PlayerMark> markIn, IStringLocalizer l, PlayerCard player, string you = "piu-sign") => builder =>
    {
        foreach (var sign in Each)
        {
            var having = groups?.All.Where(group => Has(markIn(group), sign)).Select(group => group.Id).ToArray();
            if (having == null ? !Has(markIn(null), sign) : having.Length == 0) continue;
            builder.AddContent(0, Of(sign, l, you, player, having == null || having.Length == groups!.All.Count ? null : groups.Only(having)));
        }
    };

    public static RenderFragment Of(PlayerMark mark, IStringLocalizer l, string you = "piu-sign", PlayerCard? player = null, IReadOnlyDictionary<string, object>? whose = null) => builder =>
    {
        if (mark == PlayerMark.You)
        {
            builder.OpenElement(0, "span");
            builder.AddAttribute(1, "class", you);
            builder.AddAttribute(2, "style", "--m:var(--you)");
            builder.AddContent(3, l["You"]);
            builder.CloseElement();
        }

        if (mark is PlayerMark.Rival or PlayerMark.Both) builder.AddContent(4, Sign("--m:var(--rival)", l["Rival"], IconName.Rivals, whose));
        if (mark is PlayerMark.Community or PlayerMark.Both) builder.AddContent(5, Sign("--m:var(--community)", l["Library: In your communities"], IconName.Communities, whose));
        if (mark != PlayerMark.Country || player?.Country == null) return;
        builder.OpenComponent<CountrySign>(6);
        builder.AddComponentParameter(7, nameof(CountrySign.Country), player.Country);
        builder.AddComponentParameter(8, nameof(CountrySign.Flag), player.Flag);
        builder.AddComponentParameter(9, nameof(CountrySign.More), whose);
        builder.CloseComponent();
    };

    private static bool Has(PlayerMark mark, PlayerMark sign) => mark == sign || (mark == PlayerMark.Both && sign is PlayerMark.Rival or PlayerMark.Community);

    private static RenderFragment Sign(string color, string says, IconName picture, IReadOnlyDictionary<string, object>? whose) => builder =>
    {
        builder.OpenElement(0, "span");
        builder.AddMultipleAttributes(1, whose!);
        builder.AddAttribute(2, "class", "piu-sign");
        builder.AddAttribute(3, "style", color);
        builder.OpenElement(4, "svg");
        builder.AddAttribute(5, "class", "piu-icon");
        builder.AddAttribute(6, "viewBox", "0 0 24 24");
        builder.AddAttribute(7, "role", "img");
        builder.AddAttribute(8, "aria-label", says);
        builder.AddContent(9, IconArt.Of(picture));
        builder.CloseElement();
        builder.CloseElement();
    };
}
