using ScoreTracker.Web.Components.Recaps.Parts;
using static ScoreTracker.Web.Components.Recaps.Year2026.Years.Strokes;
using static ScoreTracker.Web.Components.Recaps.Year2026.Years.Stage;

namespace ScoreTracker.Web.Components.Recaps.Year2026.Years;

public static class ComebackShape
{
    public static YearDrawing Draw(Stage s, double? shareOfTheYear)
    {
        var (u, top, floor) = (s.U, s.Board.Top, s.Board.Floor);
        var first = s.Lead();
        var (bend, foot) = s.FallAfter(first);
        var x = foot + 31 * u;
        var word = Row(s.Main, x, floor - 16 * u, s.SizeOf(s.Main, s.Board.Right - x));
        var seam = s.Seam > 0 ? s.Seam : SeamAt(word.Count, shareOfTheYear ?? .5);
        for (var i = 0; i < word.Count; i++)
        {
            word[i].IsOff = i < seam;
            word[i].StandsUpAt = i < seam ? .22 : .54 + (i - seam) * .035;
        }

        var on = word[seam].X - 9 * u;
        return new YearDrawing(
        [
            s.Dark(Line([new Spot(bend, top), new Spot(foot, floor), new Spot(on - 14 * u, floor)])),
            s.Tube(Line([new Spot(-20, top), new Spot(bend - 12 * u, top)]), Green, 7, top, takes: .16),
            s.Tube($"M{N(on)} {N(floor)}H{N(s.Width + 20)}", Gold, 10, right: [floor], from: .56, takes: .2)
        ], [.. first, .. word]);
    }

    private static int SeamAt(int letters, double share)
    {
        return letters > 1
            ? (int)Math.Max(Math.Min(2, letters - 1), Math.Min(Math.Max(1, letters - 3), Rounded(letters * share)))
            : 0;
    }
}
