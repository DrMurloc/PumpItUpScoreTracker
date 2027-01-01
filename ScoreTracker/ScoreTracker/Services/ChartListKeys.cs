using System.Globalization;
using Microsoft.Extensions.Primitives;

namespace ScoreTracker.Web.Services;

internal sealed class ChartListKeys(IEnumerable<KeyValuePair<string, StringValues>> query)
{
    private readonly Dictionary<string, string> _values = query
        .Where(key => !string.IsNullOrWhiteSpace(key.Value))
        .GroupBy(key => key.Key, key => key.Value.ToString().Trim(), StringComparer.OrdinalIgnoreCase)
        .ToDictionary(key => key.Key, key => key.First(), StringComparer.OrdinalIgnoreCase);

    public bool Has(string key)
    {
        return _values.ContainsKey(key);
    }

    public string? Text(params string[] keys)
    {
        return keys.Select(key => _values.GetValueOrDefault(key)).FirstOrDefault(value => value != null);
    }

    public int? Number(params string[] keys)
    {
        return int.TryParse(Text(keys), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var number)
            ? number
            : null;
    }

    public decimal? Decimal(string key)
    {
        return decimal.TryParse(Text(key), NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint,
            CultureInfo.InvariantCulture, out var number)
            ? number
            : null;
    }

    public DateOnly? Day(string key)
    {
        return DateOnly.TryParse(Text(key), CultureInfo.InvariantCulture, out var day) ? day : null;
    }

    public IReadOnlyList<string> List(params string[] keys)
    {
        return Text(keys)?.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Distinct(StringComparer.OrdinalIgnoreCase).ToArray() ?? [];
    }

    public IReadOnlyList<T> Picks<T>(params string[] keys) where T : struct, Enum
    {
        return List(keys).Select(ReadPick<T>).OfType<T>().Distinct().Order().ToArray();
    }

    public T? Pick<T>(string key) where T : struct, Enum
    {
        return ReadPick<T>(Text(key));
    }

    private static T? ReadPick<T>(string? name) where T : struct, Enum
    {
        return Enum.TryParse<T>(name, true, out var pick) && Enum.IsDefined(pick) && !name!.Contains(',') ? pick : null;
    }
}
