using ScoreTracker.Components;

namespace ScoreTracker.Web.Services;

public static class PumbilityFormat
{
    public static string Gain(double value) => Gains.Written(Gains.WithoutNoise(value));

    public static string Gain(decimal value) => Gains.Written(value);
}
