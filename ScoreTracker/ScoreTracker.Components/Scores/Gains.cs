namespace ScoreTracker.Components;

public static class Gains
{
    private const int NoiseFloor = 6;

    private static readonly decimal[] Scales = [1m, 10m, 100m];

    public static decimal WithoutNoise(double value) => (decimal)Math.Round(Math.Abs(value), NoiseFloor, MidpointRounding.AwayFromZero);

    public static string Written(decimal value)
    {
        var size = Math.Abs(value);
        var decimals = size >= 10 ? 0 : size >= 1 ? 1 : 2;
        return (Math.Truncate(size * Scales[decimals]) / Scales[decimals]).ToString($"N{decimals}");
    }
}
