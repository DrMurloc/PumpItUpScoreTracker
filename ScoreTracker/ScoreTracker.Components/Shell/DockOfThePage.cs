using Microsoft.AspNetCore.Components;

namespace ScoreTracker.Components;

internal sealed class DockOfThePage
{
    private Action? _drawDock;
    private Action? _drawList;
    private object? _list;

    public RenderFragment? Buttons { get; private set; }

    public bool Holds(object list) => _drawDock != null && _list == list;

    public void Came(Action draw)
    {
        _drawDock = draw;
        _drawList?.Invoke();
    }

    public void Went()
    {
        _drawDock = null;
        _drawList?.Invoke();
    }

    public void Take(object list, RenderFragment buttons, Action draw)
    {
        if (_list != null && _list != list) return;
        (_list, Buttons, _drawList) = (list, buttons, draw);
        _drawDock?.Invoke();
    }

    public void GiveBack(object list)
    {
        if (_list != list) return;
        (_list, Buttons, _drawList) = (null, null, null);
        _drawDock?.Invoke();
    }
}
