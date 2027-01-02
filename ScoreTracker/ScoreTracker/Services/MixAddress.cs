using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Primitives;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Web.Services;

public sealed record MixAddress(MixEnum Mix)
{
    private static readonly IReadOnlyDictionary<MixChange, string> Kinds = new Dictionary<MixChange, string>
    {
        [MixChange.Uprated] = "up", [MixChange.Downrated] = "down", [MixChange.NewSongs] = "songs", [MixChange.NewCharts] = "charts",
        [MixChange.Back] = "back", [MixChange.Left] = "left", [MixChange.Restepped] = "steps"
    };

    public MixEnum? ComparedWith { get; init; }

    public MixChange? Show { get; init; }

    public string Written => QueryHelpers.AddQueryString(Mix.PagePath(), new Dictionary<string, string?>
    {
        ["From"] = ComparedWith is { } other && other != Mix.GetMixToCompareWith() ? ChartSlugs.MixSlug(other) : null,
        ["Show"] = Show is { } kind ? Kinds[kind] : null
    }.Where(key => key.Value != null));

    public static MixAddress Read(MixEnum mix, IEnumerable<KeyValuePair<string, StringValues>> query)
    {
        var keys = new ChartListKeys(query);
        return new MixAddress(mix)
        {
            ComparedWith = ChartSlugs.TryParseMixSlug(keys.Text("From"), out var other) && other != mix ? other : null,
            Show = Kinds.Where(kind => kind.Value.Equals(keys.Text("Show"), StringComparison.OrdinalIgnoreCase)).Select(kind => (MixChange?)kind.Key).FirstOrDefault()
        };
    }
}
