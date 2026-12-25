using Microsoft.AspNetCore.Components;

namespace ScoreTracker.Components;

[EventHandler("onopenchanged", typeof(OpenChangedEventArgs), true, true)]
[EventHandler("onfolderpicked", typeof(FolderPickedEventArgs), true, true)]
public static class EventHandlers;
