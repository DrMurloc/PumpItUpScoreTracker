namespace ScoreTracker.Components;

internal static class InMarkup
{
    public static string? Word<T>(this T value) where T : struct, Enum =>
        value.Equals(default(T)) ? null : value.Name();

    public static string Name<T>(this T value) where T : struct, Enum =>
        string.Concat(value.ToString().Select((letter, at) => at > 0 && char.IsUpper(letter) ? $"-{char.ToLowerInvariant(letter)}" : $"{char.ToLowerInvariant(letter)}"));

    public static string? When(this bool on) => on ? string.Empty : null;

    public static string? Sign(this Tone tone) => tone switch
    {
        Tone.Good => "ok",
        Tone.Caution => "warn",
        _ => tone.Word()
    };
}
