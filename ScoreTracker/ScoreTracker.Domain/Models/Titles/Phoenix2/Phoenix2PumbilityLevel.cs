using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Domain.Models.Titles.Phoenix2;

public readonly record struct Phoenix2PumbilityLevel
{
    public const int LevelsPerGem = 5;

    public const int CapstoneIndex = 36;

    private static readonly IReadOnlyDictionary<MixEnum, Phoenix2PumbilityLevel[]> RungsByMix =
        Enum.GetValues<MixEnum>().Where(m => m.UsesPhoenix2Pumbility()).ToDictionary(m => m, BuildRungs);

    private Phoenix2PumbilityLevel(int index, Name? gem, int? level, int threshold, int? nextThreshold)
    {
        Index = index;
        Gem = gem;
        Level = level;
        Threshold = threshold;
        NextThreshold = nextThreshold;
    }

    public int Index { get; }

    public Name? Gem { get; }

    public int? Level { get; }

    public int Threshold { get; }

    public int? NextThreshold { get; }

    public bool IsRanked => Index > 0;

    public bool IsCapstone => Index == CapstoneIndex;

    public static IReadOnlyList<Phoenix2PumbilityLevel> All(MixEnum mix) => RungsOf(mix);

    public static Phoenix2PumbilityLevel From(MixEnum mix, double totalPumbility)
    {
        var rungs = RungsOf(mix);
        for (var i = rungs.Length - 1; i >= 0; i--)
            if (totalPumbility >= rungs[i].Threshold)
                return rungs[i];
        return rungs[0];
    }

    public static Phoenix2PumbilityLevel? FromIndex(MixEnum mix, int index)
    {
        var rungs = RungsOf(mix);
        return index >= 0 && index < rungs.Length ? rungs[index] : null;
    }

    public static IReadOnlyList<Phoenix2PumbilityLevel> LevelsOf(MixEnum mix, Name gem) =>
        RungsOf(mix).Where(r => r.Gem is { } g && g == gem).ToArray();

    public double? ToNext(double totalPumbility) =>
        NextThreshold is { } next ? Math.Max(0, next - totalPumbility) : null;

    private static Phoenix2PumbilityLevel[] RungsOf(MixEnum mix)
    {
        return RungsByMix.TryGetValue(mix, out var rungs)
            ? rungs
            : throw new ArgumentOutOfRangeException(nameof(mix), mix, "This mix has no PUMBILITY level ladder");
    }

    private static Phoenix2PumbilityLevel[] BuildRungs(MixEnum mix)
    {
        var gems = PumbilityLadders.For(mix, PumbilityPool.Total)
            .Select((title, i) => (Gem: title.Name, FirstIndex: 1 + i * LevelsPerGem, Threshold: title.CompletionRequired))
            .ToArray();
        if (gems[^1].FirstIndex != CapstoneIndex)
            throw new InvalidOperationException($"{mix}'s gem ladder does not end on the capstone badge");

        var rungs = new List<Phoenix2PumbilityLevel>
        {
            new(0, null, null, 0, gems[0].Threshold)
        };

        for (var g = 0; g < gems.Length; g++)
        {
            var (gem, firstIndex, threshold) = gems[g];
            var isCapstone = g == gems.Length - 1;
            if (isCapstone)
            {
                rungs.Add(new Phoenix2PumbilityLevel(firstIndex, gem, null, threshold, null));
                continue;
            }

            var span = gems[g + 1].Threshold - threshold;
            for (var level = 1; level <= LevelsPerGem; level++)
            {
                var start = threshold + span * (level - 1) / LevelsPerGem;
                var next = threshold + span * level / LevelsPerGem;
                rungs.Add(new Phoenix2PumbilityLevel(firstIndex + level - 1, gem, level, start, next));
            }
        }

        return rungs.ToArray();
    }
}
