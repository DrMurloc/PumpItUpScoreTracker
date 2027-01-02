using System.Text.Json.Serialization;
using ScoreTracker.Web.Services.Search;

namespace ScoreTracker.Web.Services.Navigation;

public sealed record PanelModel(
    ShellViewModel Shell,
    string PlayerName,
    string ImporterId,
    string ImportAddress,
    ILookup<DestinationGroup, PanelEntry> Menu,
    IReadOnlyList<SearchPage> Start,
    IReadOnlyList<PanelEntry> Slots,
    PanelFacts Facts)
{
    public string? Here { get; init; }

    public AdminAtAGlance? Admin { get; init; }

    public bool FindsEveryMix => Facts.Elsewhere != null;
}

public sealed record PanelEntry(string Id, string Name, string To, string Icon)
{
    public DestinationSection? Section { get; init; }

    public bool IsHere { get; init; }

    public bool IsSetIn { get; init; }

    public string? Note { get; init; }

    public string? AlsoAt { get; init; }
}

public sealed record PanelFacts(
    Guid? Viewer,
    bool HasFolders,
    string Songs,
    string Destinations,
    string People,
    IReadOnlyDictionary<string, string> Holes,
    IReadOnlyList<string> LeftOut,
    IReadOnlyList<string> OwnCommunities,
    IReadOnlyDictionary<string, int> Levels,
    IReadOnlyList<SearchPage> Tournaments)
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Elsewhere { get; init; }
}
