using ScoreTracker.Recaps.Contracts;
using ScoreTracker.Web.Components.Recaps.Parts;
using static ScoreTracker.Web.Components.Recaps.Year2026.Years.Strokes;
using static ScoreTracker.Web.Components.Recaps.Year2026.Years.Stage;

namespace ScoreTracker.Web.Components.Recaps.Year2026.Years;

public static class NewGroundShape
{
    public static YearDrawing Draw(Stage s, int wonBack, int passedForTheFirstTime)
    {
        var (u, floor) = (s.U, s.Board.Floor);
        var up = s.Board.By(184, 206, 214);
        var old = s.Words.Take(s.Words.Count > 1 ? 1 : 0).ToArray();
        var fresh = s.Words.Skip(old.Length).ToArray();
        var room = s.Board.Right - s.Board.Left - Slant * up - (old.Length > 0 ? 16 : 76) * u;
        var size = Math.Min(s.Board.BiggestLetters, room * 100 / (WidthOf(old) + WidthOf(fresh)));
        var first = Row(old, s.Board.Left, floor - 16 * u, size);
        var fork = End(first, s.Board.Left + 60 * u) + 8 * u;
        var word = Row(fresh, fork + Slant * up + 8 * u, floor - up - 16 * u, size);
        var stillOnTheOldRoad = wonBack > 0 && passedForTheFirstTime > 0
            ? Math.Clamp((double)wonBack / passedForTheFirstTime, .2, .8)
            : .5;
        var stop = fork + (s.Width - fork) * stillOnTheOldRoad;
        return new YearDrawing(
        [
            s.Dark($"M{N(stop)} {N(floor)}H{N(s.Width + 1_700)}"),
            s.Tube($"M-20 {N(floor)}H{N(stop)}", Green, 7, floor, takes: .4),
            s.Tube(Line([.. Rise(fork, floor, floor - up), new Spot(s.Width + 20, floor - up)]), Gold, 10,
                right: [floor - up], from: .24)
        ], [.. StandUp(first, .02, .2), .. StandUp(word, .4, .3)]);
    }
}
