using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Primitives;
using ScoreTracker.Catalog.Contracts;
using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Web.Services;

public sealed record ArtistAddress(string Path)
{
    public IReadOnlyList<MixEnum>? Mixes { get; init; }

    public string? Filter { get; init; }

    public WayToLook? Way { get; init; }

    public string Written => QueryHelpers.AddQueryString(Path, new Dictionary<string, string?>
    {
        ["Mixes"] = ChartListMixes.Write(Mixes), ["Filter"] = Filter, ["Show"] = Way?.ToString()
    }.Where(key => !string.IsNullOrWhiteSpace(key.Value)));

    public static ArtistAddress Read(string path, IEnumerable<KeyValuePair<string, StringValues>> query)
    {
        var keys = new ChartListKeys(query);
        return new ArtistAddress(path) { Mixes = ChartListMixes.Read(keys.Text("Mixes")), Filter = keys.Text("Filter"), Way = keys.Pick<WayToLook>("Show") };
    }
}
