using ScoreTracker.Web.Components.Recaps.Parts;
using ScoreTracker.Web.Components.Recaps.Words;
using static ScoreTracker.Web.Components.Recaps.Year2026.Years.Strokes;
using static ScoreTracker.Web.Components.Recaps.Year2026.Years.Stage;

namespace ScoreTracker.Web.Components.Recaps.Year2026.Years;

public static class CrossoverShape
{
    public static YearDrawing Draw(Stage s)
    {
        var (u, width) = (s.U, s.Width);
        var isWide = s.Board.Shape == ScreenShape.Wide;
        var words = isWide ? s.Words : s.Main;
        var first = isWide ? [] : s.Lead();
        var hole = 84 * u;
        var key = 20 * u;
        var letters = TitleFace.LettersOf(string.Concat(words)).Count;
        var word = Row(words, s.Board.Left + 2 * u, 0, s.SizeOf(words,
            s.Board.Right - s.Board.Left - hole - 6 * u * letters, s.Board.By(150, 236, 250)));
        var before = isWide ? s.First.Sum(one => TitleFace.LettersOf(one).Count) : 0;
        var seam = word.Count > 1 ? before + (s.Seam > 0 ? s.Seam : (word.Count - before + 1) / 2) : 1;
        var low = s.Board.Floor - 8 * u;
        var high = low - Math.Max(s.Board.By(164, 160, 200), word[0].Size * .74 + 42 * u + key);
        for (var i = 0; i < word.Count; i++)
        {
            word[i].X += (i < seam ? 0 : hole) + i * 6 * u;
            word[i].Y = (i < seam ? low : high) - key - 13 * u;
        }

        var middle = (word[seam - 1].End + (seam < word.Count ? word[seam].X : s.Board.Right) - 2 * u) / 2;
        IEnumerable<Spot> afterTheHole = seam < word.Count
            ? Keys(word.Skip(seam), high).Skip(1)
            : [new Spot(middle + 42 * u, high)];
        return new YearDrawing(
        [
            s.Tube(Line(
            [
                new Spot(-20, high), new Spot(middle - 60 * u, high), new Spot(middle + 48 * u, low),
                new Spot(width + 20, low)
            ]), Green, 7, high, [low], takes: .6),
            s.Tube(Line(
            [
                new Spot(-20, low), .. Keys(word.Take(seam), low), new Spot(middle - 45 * u, low), .. afterTheHole,
                new Spot(width + 20, high)
            ]), Gold, 9, low, [high], takes: .6)
        ], [.. first, .. StandUp(word, .04, .5)]);

        IEnumerable<Spot> Keys(IEnumerable<StandingLetter> row, double y)
        {
            return row.SelectMany(letter => new[]
            {
                new Spot(letter.X - 6 * u, y), new Spot(letter.X - u, y - key), new Spot(letter.End - 7 * u, y - key),
                new Spot(letter.End - 6 * u, y)
            });
        }
    }
}
