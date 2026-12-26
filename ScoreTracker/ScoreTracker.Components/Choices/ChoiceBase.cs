using Microsoft.AspNetCore.Components;

namespace ScoreTracker.Components;

public abstract class ChoiceBase : FieldBase
{
    private int _heard;
    private int _drawings;

    private protected int? Heard => RendererInfo.IsInteractive ? _heard : null;

    private protected int? Drawings => RendererInfo.IsInteractive ? _drawings : null;

    private protected EventCallback<PickedEventArgs> Hearing => EventCallback.Factory.Create<PickedEventArgs>(this, Hear);

    protected override bool ShouldRender()
    {
        _drawings++;
        return true;
    }

    private protected void Hear(PickedEventArgs pick) => _heard = pick.Number;

    private protected async Task TellAsync<T>(Pick<T> pick, T picked, EventCallback<T> to)
    {
        try
        {
            await pick.TellAsync(picked, to);
        }
        catch (Exception error)
        {
            await DispatchExceptionAsync(error);
        }
    }
}
