using System.Globalization;

namespace ScoreTracker.Components;

public static class BoardDay
{
    internal const string Zone = "Etc/GMT+5";

    private const string EndOfADayInPortuguese = "-feira";

    private static readonly TimeSpan TurnsAt = TimeSpan.FromHours(5);

    public static string NameOf(DateTimeOffset at)
    {
        var reader = CultureInfo.CurrentUICulture;
        var language = reader.TwoLetterISOLanguageName == "en" ? CultureInfo.InvariantCulture : reader;
        var name = language.DateTimeFormat.GetDayName((at.UtcDateTime - TurnsAt).DayOfWeek);
        return name.EndsWith(EndOfADayInPortuguese, StringComparison.Ordinal) ? name[..^EndOfADayInPortuguese.Length] : name;
    }
}
