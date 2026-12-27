using System.Globalization;

namespace ScoreTracker.Components;

[Says("How a number on an axis is written: `Write = Written.Place`. A function of your own does as well.")]
public static class Written
{
    private const int Minute = 60;
    private const int Hour = 3600;

    [Says("As it is, with its thousands: “17,800”, “21.6”.")]
    public static string Number(double amount) => amount.ToString("#,0.###", CultureInfo.CurrentCulture);

    [Says("Two decimals, the last ones quiet: “17,737.55”.")]
    public static string Cents(double amount) => amount.ToString("N2", CultureInfo.CurrentCulture);

    [Says("Two decimals: “21.80”.")]
    public static string Level(double amount) => amount.ToString("F2", CultureInfo.CurrentCulture);

    [Says("“#" + "754”.")]
    public static string Place(double amount) => $"#{amount.ToString("N0", CultureInfo.CurrentCulture)}";

    [Says("Seconds as a length: “4:26”, “1:45:00”.")]
    public static string Time(double seconds)
    {
        var whole = (int)Math.Round(seconds);
        return whole < Hour ? $"{whole / Minute}:{whole % Minute:00}" : $"{whole / Hour}:{whole % Hour / Minute:00}:{whole % Minute:00}";
    }
}
