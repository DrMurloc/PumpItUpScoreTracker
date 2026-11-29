using System.ComponentModel;
using System.Reflection;

namespace ScoreTracker.SharedKernel.Enums;

public enum LegacySlot
{
    Easy,
    Normal,
    Hard,
    Crazy,
    Freestyle,
    Nightmare,
    Practice,
    Another,
    [Description("Another Normal")] AnotherNormal,
    [Description("Another Hard")] AnotherHard,
    [Description("Another Crazy")] AnotherCrazy,
    [Description("Another Freestyle")] AnotherFreestyle,
    [Description("Another Nightmare")] AnotherNightmare
}

[ExcludeFromCodeCoverage]
public static class LegacySlotHelperMethods
{
    public static string GetName(this LegacySlot enumValue)
    {
        return typeof(LegacySlot).GetField(enumValue.ToString())?.GetCustomAttribute<DescriptionAttribute>()
            ?.Description ?? enumValue.ToString();
    }

    public static LegacySlot ParseLegacySlot(string value)
    {
        var collapsed = value.Replace(" ", "");
        if (Enum.TryParse<LegacySlot>(collapsed, true, out var parsed)) return parsed;
        throw new ArgumentException($"Invalid legacy slot {value}", nameof(value));
    }

    public static bool TryParseLegacySlot(string? value, out LegacySlot slot)
    {
        slot = default;
        return value is not null && Enum.TryParse(value.Replace(" ", ""), true, out slot);
    }

    public static LegacySlot? ToNullableLegacySlot(string? value)
    {
        return TryParseLegacySlot(value, out var slot) ? slot : null;
    }
}
