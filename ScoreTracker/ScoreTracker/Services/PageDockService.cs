using Microsoft.AspNetCore.Components;

namespace ScoreTracker.Web.Services
{
    public sealed class PageDockService
    {
        public RenderFragment? DockContent { get; private set; }
        public bool FocusMode { get; private set; }

        public event Action? Changed;

        public void Set(RenderFragment? dockContent, bool focusMode)
        {
            DockContent = dockContent;
            FocusMode = focusMode;
            Changed?.Invoke();
        }

        public void Clear()
        {
            Set(null, false);
        }
    }
}
