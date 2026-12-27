using Microsoft.AspNetCore.Components;

namespace ScoreTracker.Components;

public abstract class ChartDeckPart : DeckPart
{
    [Parameter]
    [EditorRequired]
    [Says("The charts, in the order they lie in. The parts of a deck take the same list.")]
    public IReadOnlyList<DeckKey> Keys { get; set; } = [];

    [Parameter]
    [Says("The groups a page can narrow to, and the one that’s picked. What each of them sees of a chart is in its key, `InGroups`.")]
    public PlayerGroups? Groups { get; set; }

    protected override IEnumerable<string> Ids => Keys.Select(key => key.Id);

    private protected PlayerGroup? Picked => Groups?.All.FirstOrDefault(group => group.Id == Groups.Picked);

    private protected static string LooksOf(DeckKey key) => key.Off ? "off" : key.Players == 0 ? "none" : "some";
}
