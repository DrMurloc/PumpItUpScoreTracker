namespace ScoreTracker.Randomizer.Domain
{
    internal static class Typed
    {
        public static string? In(string? words, int mostLetters)
        {
            return words?.Trim() is { Length: > 0 } typed ? typed[..Math.Min(typed.Length, mostLetters)] : null;
        }
    }
}
