namespace ScoreTracker.Components;

internal static class InMarkup
{
    public static string? Word<T>(this T value) where T : struct, Enum =>
        value.Equals(default(T)) ? null : value.Name();

    public static string Name<T>(this T value) where T : struct, Enum => value.ToString().ToLowerInvariant();

    public static string? When(this bool on) => on ? string.Empty : null;
}
