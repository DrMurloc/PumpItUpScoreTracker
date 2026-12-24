using ScoreTracker.Web.Components.Recaps.Parts;
using ScoreTracker.Web.Components.Recaps.Words;
using static ScoreTracker.Web.Components.Recaps.Year2026.Years.Strokes;
using static ScoreTracker.Web.Components.Recaps.Year2026.Years.Stage;

namespace ScoreTracker.Web.Components.Recaps.Year2026.Years;

public static class CameoShape
{
    public static YearDrawing Draw(Stage s, int sessions, bool wentBack)
    {
        var (u, width, top, floor) = (s.U, s.Width, s.Board.Top, s.Board.Floor);
        var first = s.Lead();
        var (bend, foot) = s.FallAfter(first);
        var x = foot + 40 * u;
        var lean = Slant * (floor - top);
        var limit = width - 34 * u - lean;
        var size = s.SizeOf(s.Main, limit - x - 18 * u);
        var waves = Math.Clamp(sessions, 2, 4);
        var to = Math.Min(limit, x + WidthOf(s.Main) * size / 100 + 34 * u);
        var word = Within(
            letters => Ride(Row(s.Main, x, 0, letters), Wave, 17 * u, TitleFace.IsInSquareLetters(s.Main[^1]) ? .12 : .5),
            size, limit - 18 * u);
        to = word[^1].End + 18 * u;

        var way = Enumerable.Range(0, waves * 8 + 1).Select(i => foot + (to - foot) * i / (waves * 8))
            .Select(at => new Spot(at, Wave(at).Height)).ToArray();
        var light = new List<Drawn> { s.Tube($"M-20 {N(top)}H{N(bend)}", Green, 7, top, takes: .16) };
        if (wentBack)
            light.Add(s.Tube($"M{N(to + lean)} {N(top)}H{N(width + 20)}", Green, 7, right: [top], from: .66, takes: .1));
        light.Add(s.Tube($"M{N(bend)} {N(top)}L{Curve(way)[1..]}L"
                         + (wentBack ? At(to + lean, top) : At(to + Slant * (floor + 200), -200)), Gold, 10, from: .14,
            takes: .54));
        return new YearDrawing(light, [.. first, .. StandUp(word, .3, .24)]);

        (double Height, double Slope) Wave(double at)
        {
            var turn = (at - foot) / (to - foot) * waves * 2 * Math.PI;
            return (floor + 6 * u - (1 - Math.Cos(turn)) * 11 * u,
                -Math.Sin(turn) * 11 * u * waves * 2 * Math.PI / (to - foot));
        }
    }
}
