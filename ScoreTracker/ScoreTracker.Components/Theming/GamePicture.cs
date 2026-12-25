using System.Globalization;
using Microsoft.AspNetCore.Components;

namespace ScoreTracker.Components.Theming;

internal sealed record GamePicture(string Class, string Src, double Wide, double UsuallyWide)
{
    public string Says { get; init; } = "";

    public string Words { get; init; } = "";

    public string? InACircleFor { get; init; }

    public string? Style { get; init; }

    public IReadOnlyDictionary<string, object>? More { get; init; }

    public IReadOnlyDictionary<string, string?> Marks { get; init; } = new Dictionary<string, string?>();

    public RenderFragment Drawn => builder =>
    {
        builder.OpenElement(0, "img");
        builder.AddMultipleAttributes(1, More!);
        builder.AddAttribute(2, "class", Class);
        builder.AddAttribute(3, "src", Src);
        builder.AddAttribute(4, "alt", Says);
        builder.AddMultipleAttributes(5, Marked);
        builder.AddAttribute(6, "style", Room);
        builder.CloseElement();
        builder.OpenElement(7, "span");
        builder.AddAttribute(8, "class", Class);
        builder.AddAttribute(9, InACircleFor == null ? "data-words" : "data-none", InACircleFor ?? "");
        builder.AddAttribute(10, "data-instead", "");
        builder.AddAttribute(11, "role", IsRead ? "img" : null);
        builder.AddAttribute(12, "aria-label", IsRead ? Says : null);
        builder.AddAttribute(13, "aria-hidden", IsRead ? null : "true");
        builder.AddMultipleAttributes(14, Marked);
        builder.AddAttribute(15, "style", Room);
        if (InACircleFor != null) builder.OpenElement(16, "b");
        builder.AddContent(17, Words);
        if (InACircleFor != null) builder.CloseElement();
        builder.CloseElement();
    };

    private bool IsRead => Says.Length > 0;

    private IEnumerable<KeyValuePair<string, object>> Marked => Marks.Where(mark => mark.Value != null).Select(mark => new KeyValuePair<string, object>(mark.Key, mark.Value!));

    private string? Room => Math.Abs(Wide - UsuallyWide) < .001
        ? Style
        : string.Create(CultureInfo.InvariantCulture, $"{(Style == null ? "" : Style + ";")}--wide:{Wide:0.###}");
}
