namespace ScoreTracker.Web.Services;

public static class PumbilityFormat
{
    private const int NoiseFloor = 6;

    private static readonly decimal[] Scales = { 1m, 10m, 100m };

    public static string Gain(double value)
    {
        return Gain((decimal)Math.Round(Math.Abs(value), NoiseFloor, MidpointRounding.AwayFromZero));
    }

    public static string Gain(decimal value)
    {
        var magnitude = Math.Abs(value);
        return magnitude >= 10 ? Truncated(magnitude, 0)
            : magnitude >= 1 ? Truncated(magnitude, 1)
            : Truncated(magnitude, 2);
    }

    private static string Truncated(decimal magnitude, int decimals)
    {
        var scale = Scales[decimals];
        return (Math.Truncate(magnitude * scale) / scale).ToString("N" + decimals);
    }
}
