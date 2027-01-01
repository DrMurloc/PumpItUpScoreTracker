using Microsoft.AspNetCore.Components;

namespace ScoreTracker.Components;

internal static class InASentence
{
    public static RenderFragment Bold(string sentence, string part, string? name = null) => builder =>
    {
        var known = Place(sentence, name, 0);
        var bold = Place(sentence, part, 0);
        if (bold is { } first && known is { } taken && first.From < taken.To && taken.From < first.To) bold = Place(sentence, part, taken.To);
        var at = 0;
        foreach (var ((from, to), isBold) in new[] { (Is: bold, IsBold: true), (Is: known, IsBold: false) }.Where(each => each.Is != null).Select(each => (each.Is!.Value, each.IsBold)).OrderBy(each => each.Value.From))
        {
            builder.AddContent(0, sentence[at..from]);
            builder.OpenElement(1, isBold ? "b" : "span");
            if (!isBold) builder.AddAttribute(2, "translate", "no");
            builder.AddContent(3, sentence[from..to]);
            builder.CloseElement();
            at = to;
        }

        builder.AddContent(4, sentence[at..]);
    };

    public static RenderFragment Names(string sentence, params string[] names) => builder =>
    {
        var at = 0;
        foreach (var (from, to, name) in names.Select((name, number) => (Place: Place(sentence, $"{{{number}}}", 0), Name: name)).Where(each => each.Place != null).Select(each => (each.Place!.Value.From, each.Place.Value.To, each.Name)).OrderBy(each => each.From))
        {
            builder.AddContent(0, sentence[at..from]);
            builder.OpenElement(1, "b");
            builder.AddAttribute(2, "translate", "no");
            builder.AddContent(3, name);
            builder.CloseElement();
            at = to;
        }

        builder.AddContent(4, sentence[at..]);
    };

    public static RenderFragment With(string sentence, params RenderFragment?[] parts) => builder =>
    {
        var at = 0;
        foreach (var (from, to, part) in parts.Select((part, number) => (Place: Place(sentence, $"{{{number}}}", 0), Part: part)).Where(each => each.Place != null).Select(each => (each.Place!.Value.From, each.Place.Value.To, each.Part)).OrderBy(each => each.From))
        {
            builder.AddContent(0, sentence[at..from]);
            builder.AddContent(1, part);
            at = to;
        }

        builder.AddContent(2, sentence[at..]);
    };

    private static (int From, int To)? Place(string sentence, string? part, int after) =>
        string.IsNullOrEmpty(part) || sentence.IndexOf(part, after, StringComparison.Ordinal) is not (>= 0 and var from) ? null : (from, from + part.Length);
}
