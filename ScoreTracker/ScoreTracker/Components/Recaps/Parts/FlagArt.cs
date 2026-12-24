namespace ScoreTracker.Web.Components.Recaps.Parts;

public static class FlagArt
{
    private static readonly IReadOnlyDictionary<string, string> Drawn =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["Argentina"] = "ar", ["Australia"] = "au", ["Brazil"] = "br", ["Canada"] = "ca", ["Chile"] = "cl",
            ["Colombia"] = "co", ["Finland"] = "fi", ["France"] = "fr", ["Germany"] = "de", ["Hongkong"] = "hk",
            ["Indonesia"] = "id", ["Italy"] = "it", ["Korea"] = "kr", ["Mexico"] = "mx", ["Netherlands"] = "nl",
            ["New Zealand"] = "nz", ["Peru"] = "pe", ["Philippines"] = "ph", ["Singapore"] = "sg", ["Spain"] = "es",
            ["Switzerland"] = "ch", ["Thailand"] = "th", ["Ukraine"] = "ua", ["United States of America"] = "us",
            ["Vietnam"] = "vn"
        };

    private static readonly IReadOnlySet<string> LostOnAStrip = new HashSet<string> { "au", "br", "cl", "fi", "kr", "nz" };

    public static string? AddressOf(string country, bool onAStrip = false)
    {
        return Drawn.TryGetValue(country, out var flag)
            ? $"/img/recap/flags/{flag}{(onAStrip && LostOnAStrip.Contains(flag) ? "-strip" : string.Empty)}.svg"
            : null;
    }

    public static IEnumerable<string> Countries => Drawn.Keys;
}
