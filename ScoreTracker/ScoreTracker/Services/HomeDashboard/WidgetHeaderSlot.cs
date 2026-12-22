using Microsoft.AspNetCore.Components;

namespace ScoreTracker.Web.Services.HomeDashboard;

public sealed class WidgetHeaderSlot
{
    private readonly Action _notify;
    private readonly Action? _refresh;

    public WidgetHeaderSlot(Action notify, Action? refresh = null)
    {
        _notify = notify;
        _refresh = refresh;
    }

    public RenderFragment? Content { get; private set; }

    public void Set(RenderFragment? content)
    {
        if (Content == null && content == null) return;
        Content = content;
        _notify();
    }

    public void Refresh()
    {
        _refresh?.Invoke();
    }
}
