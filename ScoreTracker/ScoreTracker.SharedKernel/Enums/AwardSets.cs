namespace ScoreTracker.SharedKernel.Enums;

public static class AwardSets
{
    private static readonly IReadOnlyList<PhoenixPlate> AllPlates = Enum.GetValues<PhoenixPlate>();

    private static readonly IReadOnlyList<PhoenixPlate> RiseMarks = new[]
        { PhoenixPlate.SuperbGame, PhoenixPlate.UltimateGame, PhoenixPlate.PerfectGame };

    private static readonly IReadOnlyDictionary<PhoenixPlate, (string Shorthand, string Name)> RiseMarkWords =
        new Dictionary<PhoenixPlate, (string, string)>
        {
            [PhoenixPlate.PerfectGame] = ("PG", "Perfect Game"),
            [PhoenixPlate.UltimateGame] = ("FC", "Full Combo"),
            [PhoenixPlate.SuperbGame] = ("NM", "No Miss")
        };

    private static readonly IReadOnlyDictionary<string, PhoenixPlate> RiseMarkParser =
        RiseMarkWords.ToDictionary(kv => kv.Value.Shorthand, kv => kv.Key, StringComparer.OrdinalIgnoreCase);

    public static IReadOnlyList<PhoenixPlate> PlatesOf(AwardSet set)
    {
        return set switch
        {
            AwardSet.PhoenixPlates => AllPlates,
            AwardSet.RiseMarks => RiseMarks,
            _ => Array.Empty<PhoenixPlate>()
        };
    }

    public static IReadOnlyList<PhoenixPlate> AwardsOf(this MixEnum mix)
    {
        return PlatesOf(MixProfiles.For(mix).Awards);
    }

    public static string GetShorthand(this PhoenixPlate plate, MixEnum mix)
    {
        return MixProfiles.For(mix).Awards == AwardSet.RiseMarks && RiseMarkWords.TryGetValue(plate, out var mark)
            ? mark.Shorthand
            : plate.GetShorthand();
    }

    public static string GetName(this PhoenixPlate plate, MixEnum mix)
    {
        return MixProfiles.For(mix).Awards == AwardSet.RiseMarks && RiseMarkWords.TryGetValue(plate, out var mark)
            ? mark.Name
            : plate.GetName();
    }

    public static PhoenixPlate? TryParseShorthand(string? value, MixEnum mix)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        var trimmed = value.Trim();
        var awards = mix.AwardsOf();
        if (MixProfiles.For(mix).Awards == AwardSet.RiseMarks && RiseMarkParser.TryGetValue(trimmed, out var mark))
            return mark;
        var plate = PhoenixPlateHelperMethods.TryParseShorthand(trimmed);
        return plate != null && awards.Contains(plate.Value) ? plate : null;
    }

    public static PhoenixPlate ParseShorthand(string value, MixEnum mix)
    {
        return TryParseShorthand(value, mix)
               ?? throw new ArgumentOutOfRangeException(nameof(value), value, "Not an award this mix hands out");
    }
}
