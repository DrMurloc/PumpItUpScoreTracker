namespace ScoreTracker.Components;

internal static class Keyed
{
    public static IReadOnlyList<(Choice<T> Choice, string Key)> By<T>(IReadOnlyList<Choice<T>> choices)
    {
        var taken = new HashSet<string>();
        return choices.Select(choice => (choice, FreeKeyOf(choice.Words, taken))).ToArray();
    }

    private static string FreeKeyOf(string words, HashSet<string> taken)
    {
        var key = words;
        for (var again = 2; !taken.Add(key); again++) key = $"{words} {again}";
        return key;
    }
}
