using ScoreTracker.Web.Components.Recaps.Words;

namespace ScoreTracker.Web.Components.Recaps.Year2026.Numbers;

public sealed class RoomForNumbers
{
    public const double Between = .4;

    private const double LettersOfAColumn = 15.7;
    private const double WiderDigits = .05;
    private const double SizeOfAName = 1.36;
    private const double SizeOfASmallHeading = .88;
    private const double BetweenWords = .22;

    private double _letters = LettersOfAColumn;

    public static double LettersOf(IEnumerable<GroupOfNumbers> groups)
    {
        var room = new RoomForNumbers();
        foreach (var group in groups) group.TakeRoom(room);
        return room._letters;
    }

    public void Take(double share, params double[] widths)
    {
        _letters = Math.Max(_letters, (widths.Sum() + Between * widths.Length) / share);
    }

    public static double WidthOf(string text)
    {
        return TextFace.WidthOf(string.Concat(text.Select(letter => char.IsAsciiDigit(letter) ? '0' : letter)))
            + text.Count(char.IsAsciiDigit) * WiderDigits;
    }

    public static double WidthOfASmallHeading(string text)
    {
        return WidthOf(text) * SizeOfASmallHeading;
    }

    public static double WidthOfTheName(string group)
    {
        return TitleFace.WidthOf(TitleFace.WordsOf(group), BetweenWords) * SizeOfAName;
    }
}
