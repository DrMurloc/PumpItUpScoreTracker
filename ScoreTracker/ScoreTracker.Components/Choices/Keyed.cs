namespace ScoreTracker.Components;

internal static class Keyed
{
    public static IReadOnlyList<(Choice<T> Choice, string Key)> By<T>(IReadOnlyList<Choice<T>> choices) => By(choices, choice => choice.Words);

    public static IReadOnlyList<(T Item, string Key)> By<T>(IReadOnlyList<T> items, Func<T, string> wordsOf)
    {
        var taken = new HashSet<string>();
        return items.Select(item => (item, FreeKeyOf(wordsOf(item), taken))).ToArray();
    }

    private static string FreeKeyOf(string words, HashSet<string> taken)
    {
        var key = words;
        for (var again = 2; !taken.Add(key); again++) key = $"{words} {again}";
        return key;
    }
}
