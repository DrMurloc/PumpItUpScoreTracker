using Microsoft.AspNetCore.Components;

namespace ScoreTracker.Components;

public abstract class DeckPart : ComponentBase
{
    private int _heard;

    [Parameter]
    [EditorRequired]
    [Says("The deck’s name. Parts of a page with the same one are one deck: what one of them opens is open in all of them.")]
    public string Deck { get; set; } = "";

    [Parameter]
    [EditorRequired]
    [Says("The charts, in the order they lie in. The parts of a deck take the same list.")]
    public IReadOnlyList<DeckKey> Keys { get; set; } = [];

    [Parameter]
    [EditorRequired]
    [Says("The `Id` of the chart that’s open. Without one it’s the first.")]
    public string? Open { get; set; }

    [Parameter]
    [Says("Another chart has come to rest. A page without a connection hears it as the event `chartopened`, with `detail.open`.")]
    public EventCallback<string> OpenChanged { get; set; }

    [Parameter(CaptureUnmatchedValues = true)]
    public IReadOnlyDictionary<string, object>? More { get; set; }

    protected string? Shown => Keys.FirstOrDefault(key => key.Id == Open)?.Id ?? Keys.FirstOrDefault()?.Id;

    protected int? HeardOf => RendererInfo.IsInteractive ? _heard : null;

    protected string SelectedOf(DeckKey key) => key.Id == Shown ? "true" : "false";

    protected int StopOf(DeckKey key) => key.Id == Shown ? 0 : -1;

    protected static string LooksOf(DeckKey key) => key.Off ? "off" : key.Players == 0 ? "none" : "some";

    protected Task Heard(ChartOpenedEventArgs e)
    {
        _heard = e.Number;
        return OpenChanged.InvokeAsync(e.Open);
    }
}
