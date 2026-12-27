using Microsoft.AspNetCore.Components;

namespace ScoreTracker.Components;

public abstract class GraphBase : ComponentBase, IDisposable
{
    [CascadingParameter]
    private protected GraphCard? Card { get; set; }

    private protected GraphNumbers? InACard { get; private set; }

    private protected bool Waits => Card is { Waits: true };

    internal abstract GraphNumbers NumbersWith(IReadOnlyList<GraphKey> keys);

    protected override void OnParametersSet() => InACard = Card?.Take(this);

    internal void DrawAgain()
    {
        OnParametersSet();
        StateHasChanged();
    }

    public void Dispose()
    {
        Card?.LetGo(this);
        GC.SuppressFinalize(this);
    }
}
