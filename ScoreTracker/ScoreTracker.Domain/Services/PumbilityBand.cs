using ScoreTracker.Domain.Models.Titles.Phoenix2;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.ValueTypes;

namespace ScoreTracker.Domain.Services;

public sealed record PumbilityBand(PumbilityPool Pool, Name Name, double Floor, double? Ceiling, Name? Gem = null,
    int? Level = null)
{
    public const int MinimumForLevel = 25;

    private static readonly IReadOnlyDictionary<MixEnum, Tables> ByMix = Enum.GetValues<MixEnum>()
        .Where(m => m.UsesPhoenix2Pumbility())
        .ToDictionary(m => m, m => new Tables(BuildMergedLevels(m), BuildMergedGems(m),
            BuildTyped(m, PumbilityPool.Singles), BuildTyped(m, PumbilityPool.Doubles)));

    public bool Holds(double pool)
    {
        return pool >= Floor && (Ceiling is not { } top || pool < top);
    }

    public static IReadOnlyList<PumbilityBand> Levels(MixEnum mix, PumbilityPool pool)
    {
        var tables = TablesOf(mix);
        return pool switch
        {
            PumbilityPool.Singles => tables.SinglesRungs,
            PumbilityPool.Doubles => tables.DoublesRungs,
            _ => tables.MergedLevels
        };
    }

    public static IReadOnlyList<PumbilityBand> Gems(MixEnum mix)
    {
        return TablesOf(mix).MergedGems;
    }

    public static PumbilityBand? LevelOf(MixEnum mix, PumbilityPool pool, double value)
    {
        return Levels(mix, pool).LastOrDefault(b => b.Holds(value));
    }

    public static PumbilityBand? GemOf(MixEnum mix, double value)
    {
        return Gems(mix).LastOrDefault(b => b.Holds(value));
    }

    public static PumbilityBand? ByName(MixEnum mix, PumbilityPool pool, Name name)
    {
        return Levels(mix, pool).FirstOrDefault(b => b.Name == name)
               ?? (pool == PumbilityPool.Total ? Gems(mix).FirstOrDefault(b => b.Name == name) : null);
    }

    private static Tables TablesOf(MixEnum mix)
    {
        return ByMix.TryGetValue(mix, out var tables)
            ? tables
            : throw new ArgumentOutOfRangeException(nameof(mix), mix, "This mix has no PUMBILITY title bands");
    }

    private static IReadOnlyList<PumbilityBand> BuildMergedLevels(MixEnum mix)
    {
        return Phoenix2PumbilityLevel.All(mix)
            .Where(rung => rung.IsRanked)
            .Select(rung => new PumbilityBand(PumbilityPool.Total, NameOf(rung), rung.Threshold,
                rung.NextThreshold, rung.Gem, rung.Level))
            .ToArray();
    }

    private static Name NameOf(Phoenix2PumbilityLevel rung)
    {
        return rung.Level is { } level && rung.Gem is { } gem ? Name.From($"{gem} LV.{level}") : rung.Gem!.Value;
    }

    private static IReadOnlyList<PumbilityBand> BuildMergedGems(MixEnum mix)
    {
        var gems = Phoenix2PumbilityLevel.All(mix).Where(rung => rung.IsRanked && rung.Gem is { })
            .GroupBy(rung => rung.Gem!.Value)
            .Select(g => (Gem: g.Key, Floor: g.Min(rung => rung.Threshold)))
            .OrderBy(g => g.Floor)
            .ToArray();
        return gems.Select((g, i) => new PumbilityBand(PumbilityPool.Total, g.Gem, g.Floor,
            i + 1 < gems.Length ? gems[i + 1].Floor : null)).ToArray();
    }

    private static IReadOnlyList<PumbilityBand> BuildTyped(MixEnum mix, PumbilityPool pool)
    {
        var rungs = PumbilityLadders.For(mix, pool);
        return rungs.Select((title, i) => new PumbilityBand(pool, title.Name, title.CompletionRequired,
            i + 1 < rungs.Count ? rungs[i + 1].CompletionRequired : null)).ToArray();
    }

    private sealed record Tables(IReadOnlyList<PumbilityBand> MergedLevels, IReadOnlyList<PumbilityBand> MergedGems,
        IReadOnlyList<PumbilityBand> SinglesRungs, IReadOnlyList<PumbilityBand> DoublesRungs);
}
