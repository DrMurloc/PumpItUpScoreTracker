using System.Globalization;

namespace ScoreTracker.Components;

internal static class InCss
{
    private const int Decimals = 3;

    public static string Plain(this double number) => (Math.Round(number, Decimals) + 0.0).ToString("0.###", CultureInfo.InvariantCulture);

    public static string Percent(this double share) => $"{share.Plain()}%";

    public static string Rem(this double width) => $"{width.ToString("0.00", CultureInfo.InvariantCulture)}rem";

    public static string Color(string key) => $"var(--{key})";
}
