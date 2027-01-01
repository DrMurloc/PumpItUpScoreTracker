using System.Globalization;
using System.Net;
using System.Text;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.Localization;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Components;

internal sealed record TrailLine(Trail Trail, Size Size)
{
    private const double Width = 180;
    private const double Before = 20;
    private const double OldEnds = Before - 5;
    private const double Air = 5;
    private const double LettersToAPlace = 2.6;
    private const int LateFrom = 8;
    private const double Apart = 14;

    private static readonly double Place = (Width - Before) / Trail.Scale.Count;

    private readonly double _lowest = Trail.Places.Min(stop => stop?.Level) ?? 0;
    private readonly double _highest = Trail.Places.Max(stop => stop?.Level) ?? 0;

    private bool IsBare => Size == Size.Small;

    private double Tall => IsBare ? 30 : 56;

    private double Ground => Tall - (IsBare ? 9 : 20);

    private double Step => _highest > _lowest ? Math.Min(IsBare ? 4 : 6, (IsBare ? 15 : 20) / (_highest - _lowest)) : 0;

    public MarkupString Drawn(IStringLocalizer l)
    {
        var (fill, lit, top, edge, marks) = (new StringBuilder(), new StringBuilder(), new StringBuilder(), new StringBuilder(), new StringBuilder());
        TrailStop? before = null;
        foreach (var (stop, at) in Trail.Places.Select((stop, at) => (stop, at)))
        {
            if (stop != null)
            {
                var (from, to, high) = (X(at), X(at) + Place - (at == Trail.Places.Count - 1 || Trail.Places[at + 1] != null ? 0 : 1), Y(stop));
                var box = $"M{N(from)} {N(Tall)}V{N(high)}H{N(to)}V{N(Tall)}z";
                fill.Append(box);
                if (DrawnBest.Of(stop) is { } best)
                {
                    lit.Append($"<path class=\"{(best.IsPassed ? "lit" : "dim")}\" style=\"{best.Style}\" d=\"{box}\"/>");
                    if (best.IsPassed) edge.Append($"<path class=\"edge\" style=\"{best.Style}\" d=\"M{N(from)} {N(high)}H{N(to)}\"/>");
                }

                if (before == null || before.Level != stop.Level) top.Append($"M{N(from)} {N(high)}");
                top.Append($"H{N(to)}");
            }

            before = stop;
        }

        foreach (var (from, to, at, afterAGap) in Trail.Moves())
        {
            var way = to.Level > from.Level ? 1 : -1;
            if (!afterAGap) marks.Append($"<path class=\"{WayOf(from, to)}\" d=\"M{N(X(at))} {N(Y(from) + way)}V{N(Y(to) - way)}\"/>");
        }

        var old = Trail.Old.Count == 0 ? "" : $"<path class=\"was\" d=\"M0 {N(Tall)}V{N(Ground)}H{N(OldEnds)}V{N(Tall)}z\"/><path class=\"then\" d=\"M0 {N(Ground)}H{N(OldEnds)}\"/>";
        return new MarkupString($"<svg viewBox=\"0 0 {N(Width)} {N(Tall)}\" aria-hidden=\"true\">{old}<path class=\"fill\" d=\"{fill}\"/>{lit}<path class=\"top\" d=\"{top}\"/>{edge}{marks}{(IsBare ? "" : Levels() + From(l))}</svg>");
    }

    private string Levels()
    {
        var moves = Trail.Moves().Select(move => (At: move.Place, move.To, Way: WayOf(move.From, move.To))).ToArray();
        if (moves.Length == 0) return "";
        var start = Trail.Places.Select((stop, at) => (stop, at)).First(each => each.stop != null);
        var levels = moves.Prepend((At: start.at, To: start.stop!, Way: "at")).ToArray();
        var said = new List<(int At, TrailStop To, string Way)>();
        foreach (var level in levels[..1].Append(levels[^1]).Concat(levels[1..^1]))
            if (said.TrueForAll(other => Math.Abs(X(other.At) - X(level.At)) >= Apart)) said.Add(level);
        return string.Concat(said.Select(level => $"<text class=\"{level.Way}\" text-anchor=\"middle\" x=\"{N(X(level.At) + Place / 2)}\" y=\"{N(Y(level.To) - Air)}\">{level.To.Level}</text>"));
    }

    private string From(IStringLocalizer l)
    {
        var first = Trail.Stops[0];
        var at = Trail.Old.Count > 0 ? -1 : Enumerable.Range(0, Trail.Places.Count).FirstOrDefault(place => Trail.Places[place] != null, -1);
        var words = Trail.Old.Count > 0 ? $"{first.Mix.GetShortName()}, {TrailWords.ThenOf(Trail.Chart, first, l)}"
            : Trail.Stops.Count > 1 ? first.Mix.GetShortName()
            : first.Mix == Trail.Scale[^1] ? l["Charts: New"].Value : l["Only on {0}", first.Mix.GetShortName()].Value;
        var standsBefore = at > LateFrom || at + Letters.In(words) / LettersToAPlace > Trail.Places.Count;
        return $"<text class=\"from\" x=\"{N(at < 0 ? Air + 1 : standsBefore ? X(at) - Air : X(at) + Air - 1)}\" y=\"{N(Tall - Air - 1)}\"{(at >= 0 && standsBefore ? " text-anchor=\"end\"" : "")}>{WebUtility.HtmlEncode(words)}</text>";
    }

    private double Y(TrailStop stop) => Ground - (stop.Level - _lowest) * Step;

    private static double X(int place) => Before + place * Place;

    private static string WayOf(TrailStop from, TrailStop to) => to.Level > from.Level ? "up" : "dn";

    private static string N(double number) => Math.Round(number, 2).ToString("0.##", CultureInfo.InvariantCulture);
}
