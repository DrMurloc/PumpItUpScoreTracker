using ScoreTracker.Components;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Storybook;

public sealed class SampleDeletion(params MixEnum[] picked)
{
    private const string BestScores = "Best scores";
    private const int MostNamed = 3;

    private static readonly MixEnum[] WithScores = [MixEnum.Phoenix2, MixEnum.Phoenix, MixEnum.XX];

    private static readonly Dictionary<string, string> Shorter = new()
    {
        ["Session roundups and highlights"] = "roundups", ["Chart difficulty ratings"] = "difficulty ratings", ["Chart preference ratings"] = "preference ratings", ["Community memberships"] = "memberships"
    };

    private readonly Dictionary<MixEnum, int> _scores = new() { [MixEnum.Phoenix2] = 1_204, [MixEnum.Phoenix] = 718, [MixEnum.XX] = 388 };
    private readonly HashSet<string> _what = [BestScores];

    public static IReadOnlyList<string> Kinds { get; } = [BestScores, "Play history", "Rating history", "Session roundups and highlights", "Milestones"];

    public static IReadOnlyList<string> Given { get; } = ["Chart difficulty ratings", "Chart preference ratings", "Co-op ratings", "Weekly and daily entries", "Tournament results", "Community memberships"];

    public bool ShowsEveryMix { get; set; }

    public IReadOnlySet<MixEnum> Mixes { get; private set; } = picked.ToHashSet();

    public IReadOnlyList<Choice<MixEnum>> Choices => WithScores.Concat(ShowsEveryMix ? Components.Mixes.All.Except(WithScores) : [])
        .Select(mix => new Choice<MixEnum>(mix, mix.GetName()) { Count = _scores.GetValueOrDefault(mix) }).ToArray();

    public IReadOnlyList<string> Goes => Lines(
    [
        .. Best.Select(mix => $"{Many(mix)} {mix.GetName()} scores"),
        HasScores ? $"{(Best.Any(mix => mix.HasPumbility()) ? "PUMBILITY, titles" : "Titles")} and folder progress made from them" : null,
        Said(Kinds.Skip(1).Where(Has)) is { } history ? $"{Capital(history)} in {(Mixes.Count > MostNamed ? $"{Mixes.Count} mixes" : InWords(Mixes.Order().Reverse().Select(mix => mix.GetName())))}" : null,
        Said(Given.Where(Has)) is { } given ? $"Your {given}, on every mix" : null
    ]);

    public IReadOnlyList<string> Stays => Lines(
    [
        Left.Length == WithScores.Length ? $"All {Left.Sum(mix => _scores[mix]):N0} scores and their history" : Left.Length > 0 ? $"{InWords(Left.Select(Each))} scores and their history" : null,
        !HasScores && WithScores.Any(Mixes.Contains) ? $"{InWords(WithScores.Where(Mixes.Contains).Select(Each))} scores" : null,
        Mixes.Count > 0 && Said(Kinds.Skip(1).Where(kind => !Has(kind))) is { } kept ? Capital(kept) : null,
        Given.Any(Has) ? Said(Given.Where(kind => !Has(kind))) is { } others ? $"Your {others}" : null : "Your ratings, entries and memberships"
    ]);

    public string Yes => Everything switch
    {
        [] => "Delete",
        [var one] => $"Delete {one}",
        [var one, var two] => $"Delete {one} and {two}",
        [var one, .. var more] => $"Delete {one} and {more.Length} more"
    };

    public string Deleted => HasScores ? $"{Capital(Scores)} deleted" : "Deleted";

    public string WhatIsLeft
    {
        get
        {
            var others = Kinds.Skip(1).Concat(Given).Where(Has).ToArray();
            var gone = Said(others) is { } said ? $"Your {said} {(others.Length > 1 || said.EndsWith('s') ? "are" : "is")} gone{(HasScores ? " too" : "")}." : null;
            var left = HasScores && Left.Length > 0 ? $"Your {InWords(Left.Select(Each))} scores are still here." : null;
            return string.Join(' ', Lines([gone, left])) is { Length: > 0 } words ? words : "Your play history is still here.";
        }
    }

    private MixEnum[] Best => Has(BestScores) ? WithScores.Where(Mixes.Contains).ToArray() : [];

    private MixEnum[] Left => WithScores.Where(mix => !Mixes.Contains(mix)).ToArray();

    private bool HasScores => Best.Length > 0;

    private string Scores => $"{(Best.Length == WithScores.Length ? "all " : "")}{Best.Sum(mix => _scores[mix]):N0} scores";

    private string[] Everything => [.. HasScores ? [Scores] : Array.Empty<string>(), .. Kinds.Skip(1).Concat(Given).Where(Has).Select(Short)];

    public bool Has(string kind) => _what.Contains(kind);

    public void Pick(IReadOnlySet<MixEnum> mixes)
    {
        Mixes = mixes;
        if (mixes.Count == 0) _what.ExceptWith(Kinds);
    }

    public void Turn(string kind, bool on) => _ = on ? _what.Add(kind) : _what.Remove(kind);

    public void Import(int scores) => _scores[MixEnum.Phoenix2] += scores;

    private string Many(MixEnum mix) => _scores[mix].ToString("N0");

    private string Each(MixEnum mix) => $"{Many(mix)} {mix.GetName()}";

    private static string[] Lines(IEnumerable<string?> lines) => lines.OfType<string>().ToArray();

    private static string? Said(IEnumerable<string> kinds) => InWords(kinds.Select(Short)) is { Length: > 0 } words ? words : null;

    private static string Short(string kind) => Shorter.TryGetValue(kind, out var words) ? words : $"{char.ToLowerInvariant(kind[0])}{kind[1..]}";

    private static string Capital(string words) => $"{char.ToUpperInvariant(words[0])}{words[1..]}";

    private static string InWords(IEnumerable<string> all) => all.ToArray() switch
    {
        [] => "",
        [var one] => one,
        [.. var first, var last] => $"{string.Join(", ", first)} and {last}"
    };
}
