using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace ScoreTracker.Tests.E2E.Storybook.Lab;

public abstract class LabPart : ComponentBase
{
    [Inject]
    private protected NavigationManager Site { get; set; } = null!;

    protected int Redraws { get; private set; }

    protected RenderFragment Drawn => Draw.Box("b id=redraws", Draw.Words(Redraws));

    private Server Server => Server.Behind(new Uri(Site.BaseUri));

    [JSInvokable]
    public static bool HearsYou() => true;

    protected override void OnAfterRender(bool firstRender)
    {
        if (firstRender) Server.HasUp(this);
    }

    protected Task AnswerAsync() => Server.AnswerAsync();

    internal async Task<int> RedrawAsync()
    {
        await InvokeAsync(() =>
        {
            Redraws++;
            StateHasChanged();
        });
        return Redraws;
    }
}
