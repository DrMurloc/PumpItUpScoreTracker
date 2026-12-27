using ScoreTracker.Components;

namespace ScoreTracker.Web.Components.CommunityTools.Wires.ToolPages;

public sealed record ToolLine(string Id, ToolAddress Address, string Name, LineKind Kind, Said? State, Said Note)
{
    public Tone Tone { get; init; }

    public IReadOnlyList<SmallBar> Bars { get; init; } = Array.Empty<SmallBar>();

    public string? Last4 { get; init; }

    public string? InShort { get; init; }

    public static ToolLine MostUrgent(IEnumerable<ToolLine> lines) => lines.MinBy(line => (line.Kind, line.Tone) switch
    {
        (LineKind.Broken, Tone.Danger) => 0,
        (LineKind.Picked, Tone.Caution) => 1,
        (LineKind.Broken, _) => 2,
        (LineKind.Waiting, _) => 3,
        (LineKind.Careful, _) => 4,
        (LineKind.Picked, _) => 5,
        _ => 6
    })!;
}
