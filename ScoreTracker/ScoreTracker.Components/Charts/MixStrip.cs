using System.Globalization;
using System.Net;
using System.Text;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Components;

internal static class MixStrip
{
    private const double Mark = 10;
    private const double Gap = .8;
    private const double BetweenEras = 4;
    private const double BeforeTheOnesBeside = 8;

    private static readonly IReadOnlyList<IReadOnlyList<MixEnum>> Eras =
    [
        .. Mixes.Collections.Reverse().Select(group => Mixes.MainLine.Intersect(group.Mixes).ToArray()),
        Mixes.MainLine.Intersect(Mixes.Primary).ToArray(),
        Mixes.Beside
    ];

    public static MarkupString Drawn(SongItem item, IReadOnlyCollection<MixEnum> withSongs, IStringLocalizer l)
    {
        var mixes = item.Mixes.OrderBy(mix => mix.DisplayOrder()).ToArray();
        var words = l[mixes.Length == 1 ? "On {0} mix: {1}" : "On {0} mixes: {1}", mixes.Length, string.Join(", ", mixes.Select(mix => mix.GetShortName()))];
        var (marks, at) = (Enum.GetValues<MarkKind>().ToDictionary(kind => kind, _ => new StringBuilder()), 0d);
        foreach (var era in Eras)
        {
            var stands = era.Where(withSongs.Contains).ToArray();
            if (stands.Length == 0) continue;
            if (at > 0) at += era == Eras[^1] ? BeforeTheOnesBeside : BetweenEras;
            foreach (var mix in stands)
            {
                marks[KindOf(item, mix)].Append($"M{N(at + Gap)} 0h{N(Mark - 2 * Gap)}v6h-{N(Mark - 2 * Gap)}z");
                at += Mark;
            }
        }

        return new MarkupString($"<svg class=\"piu-mixstrip\" viewBox=\"0 0 {N(at)} 6\" preserveAspectRatio=\"none\" role=\"img\" aria-label=\"{WebUtility.HtmlEncode(words)}\">" +
            string.Concat(marks.Select(kind => $"<path class=\"{kind.Key.Name()}\" d=\"{kind.Value}\"/>")) + "</svg>");
    }

    private static MarkKind KindOf(SongItem item, MixEnum mix) =>
        !item.Mixes.Contains(mix) ? MarkKind.Off
        : item.Lit?.Contains(mix) == false ? MarkKind.Was
        : mix == item.Mix ? MarkKind.Now
        : MarkKind.On;

    private static string N(double number) => number.ToString("0.##", CultureInfo.InvariantCulture);

    private enum MarkKind
    {
        Off,
        Was,
        On,
        Now
    }
}
