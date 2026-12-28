namespace ScoreTracker.Catalog.Domain.Pql;

internal readonly record struct PqlSlangWord(string Filter, string Opposite);

internal static class PqlSlang
{
    public const string Players = "players";

    private static readonly IReadOnlyDictionary<string, PqlSlangWord> All = new Dictionary<PqlSlangWord, string[]>
        {
            [new("played = true and passed = false", "(played = false or passed = true)")] =
                ["failed", "fail", "broke", "broken", "stage break", "stage broken"],
            [new("played = false", "played = true")] = ["unplayed", "untried", "never played"],
            [new("passed = false", "passed = true")] =
                ["unpassed", "uncleared", "unbeaten", "never passed"],
            [new("passed = true", "passed = false")] = ["cleared", "beaten"],
            [new("savedIn = 'To Do'", "savedIn <> 'To Do'")] =
                ["todo", "to do", "to-do", "to do list", "todolist", "bookmarked"],
            [new("savedIn = 'Favorites'", "savedIn <> 'Favorites'")] =
                ["favorite", "favorites", "favourite", "favourites"],
            [new("countsIn = 'PUMBILITY'", "countsIn <> 'PUMBILITY'")] = ["top50", "top 50", "pumbility"],
            [new("level = CoOp", "level <> CoOp")] = ["co-op", "coop", "co op", "co-ops", "coops", "c", Players],
            [new("level = S", "level <> S")] = ["single", "singles", "s"],
            [new("level = D", "level <> D")] = ["double", "doubles", "d"],
            [new("debut = true", "debut = false")] = ["new"],
            [new("debut = false", "debut = true")] = ["old"],
            [new("bpmChanges = true", "bpmChanges = false")] = ["gimmick", "gimmicks"]
        }
        .SelectMany(slang => slang.Value.Select(word => (Word: word, Means: slang.Key)))
        .ToDictionary(slang => slang.Word, slang => slang.Means, StringComparer.Ordinal);

    public static PqlSlangWord? Of(string words)
    {
        return All.TryGetValue(PqlText.Same(words), out var slang) ? slang : null;
    }
}
