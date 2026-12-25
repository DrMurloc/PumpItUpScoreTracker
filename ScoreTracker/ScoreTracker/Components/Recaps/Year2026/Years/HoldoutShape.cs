using ScoreTracker.Recaps.Contracts;
using ScoreTracker.Web.Components.Recaps.Parts;
using static ScoreTracker.Web.Components.Recaps.Year2026.Years.Strokes;
using static ScoreTracker.Web.Components.Recaps.Year2026.Years.Stage;

namespace ScoreTracker.Web.Components.Recaps.Year2026.Years;

public static class HoldoutShape
{
    private const int Others = 5;

    public static YearDrawing Draw(Stage s, IReadOnlyList<DateOnly> played, int? daysSince)
    {
        var (u, width) = (s.U, s.Width);
        var y = s.Board.By(246, 388, 346);
        var first = s.Lead(s.Board.Top - 26 * u, s.Board.SmallLetters * .82);
        var x = first.Count > 0 ? first[^1].End - s.Board.By(40, 24, 8) : s.Board.Left;
        var word = Row(s.Main, x, y - 16 * u, s.SizeOf(s.Main, s.Board.Right - x));
        var hasDays = played.Count > 2;
        var leave = Math.Clamp(hasDays ? LeaveAt() : width * .56, width * .4, width * .76);
        var gap = 13.5 * u;
        var down = Math.Max(70 * u, s.Board.Floor - y - Others * gap);

        var light = Enumerable.Range(0, Others).Select(turn =>
        {
            var lane = Others - turn;
            var high = y + lane * gap + 2 * u;
            return (Drawn)s.Tube(Line(
            [
                new Spot(-20, high), .. Rise(leave - (lane - 1) * 40 * u, high, high + down),
                new Spot(width + 20, high + down)
            ]), Green, 5.4, high, [high + down], turn * .06, layers: 8);
        }).ToList();
        light.Add(s.Tube($"M-20 {N(y)}H{N(width + 20)}", Gold, 11, y, [y], .1) with { IsARoad = hasDays });
        if (hasDays)
            light.Add(new Dashes(string.Concat(played.Select(day => $"M{N(On(day))} {N(y)}h{N(14 * u)}")), 4 * u));
        return new YearDrawing(light, [.. first, .. StandUp(word, .1, .46)]);

        double On(DateOnly day)
        {
            return 40 * u + (width - 94 * u) * (day.DayNumber - played[0].DayNumber)
                / (played[^1].DayNumber - played[0].DayNumber);
        }

        double LeaveAt()
        {
            return daysSince is { } since and > 0 && since < played.Count
                ? On(played[^since]) - 9 * u
                : On(WhatHappened.Phoenix2CameOut);
        }
    }
}
