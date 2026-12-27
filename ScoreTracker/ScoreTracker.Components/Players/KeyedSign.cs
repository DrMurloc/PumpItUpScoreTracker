using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;

namespace ScoreTracker.Components;

internal sealed record KeyedSign(string Mark, RenderFragment Picture, string Words)
{
    public static IEnumerable<KeyedSign> Of(IReadOnlyCollection<PlayerMark> marks, IStringLocalizer l)
    {
        if (marks.Any(mark => mark is PlayerMark.Rival or PlayerMark.Both)) yield return new KeyedSign("rival", Drawn(IconName.Rivals), l["Rival"]);
        if (marks.Any(mark => mark is PlayerMark.Community or PlayerMark.Both)) yield return new KeyedSign("community", Drawn(IconName.Communities), l["Library: In your communities"]);
    }

    public static KeyedSign ForImported(IStringLocalizer l) => new("imported", Drawn(IconName.Done), l["Imported"]);

    public static KeyedSign ForPhoto(IStringLocalizer l) => new("photo", Drawn(IconName.Photo), l["Photo proof"]);

    public static KeyedSign For(string country, string? flag) => new("country", builder =>
    {
        builder.OpenComponent<CountrySign>(0);
        builder.AddComponentParameter(1, nameof(CountrySign.Country), country);
        builder.AddComponentParameter(2, nameof(CountrySign.Flag), flag);
        builder.AddComponentParameter(3, nameof(CountrySign.Hidden), true);
        builder.CloseComponent();
    }, country);

    public static RenderFragment Drawn(IEnumerable<KeyedSign> signs, IStringLocalizer l, IReadOnlyDictionary<string, object>? more = null) => builder =>
    {
        builder.OpenElement(0, "div");
        builder.AddMultipleAttributes(1, more!);
        builder.AddAttribute(2, "class", "piu-marks");
        builder.AddAttribute(3, "role", "group");
        builder.AddAttribute(4, "aria-label", l["What the signs mean"].Value);
        foreach (var sign in signs)
        {
            builder.OpenElement(5, "span");
            builder.AddAttribute(6, "data-mark", sign.Mark);
            builder.AddContent(7, sign.Picture);
            builder.AddContent(8, sign.Words);
            builder.CloseElement();
        }

        builder.CloseElement();
    };

    private static RenderFragment Drawn(IconName picture) => builder => builder.AddContent(0, IconArt.Draw(picture));
}
