using ScoreTracker.Domain.Models.Titles.Phoenix2;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.ChartIntelligence.Domain;

internal sealed record PumbilityPoolBand(string Key, string? Title, double Floor, double? Ceiling)
{
    public bool Contains(double total)
    {
        return total >= Floor && (Ceiling == null || total < Ceiling);
    }
}

internal static class PumbilityPoolBands
{
    public const int MinimumPlayers = Contracts.PumbilityPoolCompositionRecord.MinimumPlayersToDraw;

    public const string Phoenix2Unranked = "unranked";

    private static readonly IReadOnlyList<PumbilityPoolBand> PhoenixBands = BuildPhoenixBands();

    private static readonly IReadOnlyDictionary<MixEnum, IReadOnlyList<PumbilityPoolBand>> GemBands =
        Enum.GetValues<MixEnum>().Where(m => m.UsesPhoenix2Pumbility()).ToDictionary(m => m, BuildGemBands);

    public static IReadOnlyList<PumbilityPoolBand> For(MixEnum mix)
    {
        return MixProfiles.For(mix).Pumbility switch
        {
            PumbilityRules.Phoenix => PhoenixBands,
            PumbilityRules.Phoenix2 => GemBands[mix],
            _ => Array.Empty<PumbilityPoolBand>()
        };
    }

    public static PumbilityPoolBand? BandFor(MixEnum mix, double total)
    {
        return For(mix).FirstOrDefault(b => b.Contains(total));
    }

    private static IReadOnlyList<PumbilityPoolBand> BuildPhoenixBands()
    {
        var bands = new List<PumbilityPoolBand> { new("lt20k", null, 0, 20_000) };
        for (var floor = 20_000; floor < 80_000; floor += 10_000)
            bands.Add(new PumbilityPoolBand($"{floor / 1000}k", null, floor, floor + 10_000));
        bands.Add(new PumbilityPoolBand("80k+", null, 80_000, null));
        return bands;
    }

    private static IReadOnlyList<PumbilityPoolBand> BuildGemBands(MixEnum mix)
    {
        var gems = Phoenix2PumbilityLevel.All(mix)
            .Where(r => r.IsRanked && (r.Level == 1 || r.IsCapstone))
            .ToArray();
        var bands = new List<PumbilityPoolBand>
        {
            new(Phoenix2Unranked, null, 0, gems[0].Threshold)
        };
        for (var i = 0; i < gems.Length; i++)
        {
            var name = gems[i].Gem!.Value.ToString();
            bands.Add(new PumbilityPoolBand(name, name, gems[i].Threshold,
                i + 1 < gems.Length ? gems[i + 1].Threshold : null));
        }

        return bands;
    }
}
