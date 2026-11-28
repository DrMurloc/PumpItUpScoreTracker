using ScoreTracker.Domain.Models.Titles.Phoenix2;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Web.Services;

public static class PumbilityLevelMarkers
{
    public sealed record Tick(Phoenix2PumbilityLevel Level, double Fraction, bool Current);

    private static readonly IReadOnlyDictionary<MixEnum, IReadOnlyDictionary<string, (int Floor, int Required)>>
        GemSpans = Enum.GetValues<MixEnum>().Where(m => m.UsesPhoenix2Pumbility())
            .ToDictionary(m => m, m => (IReadOnlyDictionary<string, (int Floor, int Required)>)PumbilityLadders
                .For(m, PumbilityPool.Total)
                .ToDictionary(t => t.Name.ToString(), t => (t.CompletionFloor, t.CompletionRequired),
                    StringComparer.OrdinalIgnoreCase));

    public static IReadOnlyList<Tick> TicksFor(MixEnum mix, double floor, double ceiling, double pool)
    {
        if (ceiling <= floor || !mix.UsesPhoenix2Pumbility()) return Array.Empty<Tick>();
        var standing = Phoenix2PumbilityLevel.From(mix, pool).Index;
        return Phoenix2PumbilityLevel.All(mix)
            .Where(r => r.Threshold > floor && r.Threshold < ceiling)
            .Select(r => new Tick(r, (r.Threshold - floor) / (ceiling - floor), r.Index == standing))
            .ToArray();
    }

    public static (int Floor, int Required)? GemSpanFor(MixEnum mix, string title)
    {
        return GemSpans.TryGetValue(mix, out var spans) && spans.TryGetValue(title, out var span) ? span : null;
    }
}
