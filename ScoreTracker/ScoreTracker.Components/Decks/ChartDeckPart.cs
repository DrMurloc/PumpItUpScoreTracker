using Microsoft.AspNetCore.Components;

namespace ScoreTracker.Components;

public abstract class ChartDeckPart : DeckPart
{
    [Parameter]
    [EditorRequired]
    [Says("The charts, in the order they lie in. The parts of a deck take the same list.")]
    public IReadOnlyList<DeckKey> Keys { get; set; } = [];

    protected override IEnumerable<string> Ids => Keys.Select(key => key.Id);

    protected static string LooksOf(DeckKey key) => key.Off ? "off" : key.Players == 0 ? "none" : "some";
}
