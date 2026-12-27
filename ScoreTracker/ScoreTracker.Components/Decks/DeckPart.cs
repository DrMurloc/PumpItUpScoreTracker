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
    [Says("The `Id` of the one that’s open. Without one it’s the first.")]
    public string? Open { get; set; }

    [Parameter]
    [Says("Another one has come to rest. A page without a connection hears it as the event `chartopened`, with `detail.open`.")]
    public EventCallback<string> OpenChanged { get; set; }

    [Parameter(CaptureUnmatchedValues = true)]
    public IReadOnlyDictionary<string, object>? More { get; set; }

    protected abstract IEnumerable<string> Ids { get; }

    protected string? Shown => Ids.FirstOrDefault(id => id == Open) ?? Ids.FirstOrDefault();

    protected int? HeardOf => RendererInfo.IsInteractive ? _heard : null;

    protected string SelectedOf(string id) => id == Shown ? "true" : "false";

    protected int StopOf(string id) => id == Shown ? 0 : -1;

    protected Task Heard(ChartOpenedEventArgs e)
    {
        _heard = e.Number;
        return OpenChanged.InvokeAsync(e.Open);
    }
}
