namespace ScoreTracker.Components;

internal static class Letters
{
    private const char FirstOfAsia = '\u2e80';
    private const double AsWideAs = 2.5;

    public static double In(string? words) => words?.Sum(letter => letter < FirstOfAsia ? 1 : AsWideAs) ?? 0;
}
