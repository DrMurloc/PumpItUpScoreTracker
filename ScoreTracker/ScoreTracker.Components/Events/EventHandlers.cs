using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;

namespace ScoreTracker.Components;

[EventHandler("onopenchanged", typeof(OpenChangedEventArgs), true, true)]
[EventHandler("onfolderpicked", typeof(FolderPickedEventArgs), true, true)]
[EventHandler("onwriting", typeof(WritingEventArgs), true, true)]
[EventHandler("ontickasked", typeof(TickAskedEventArgs), true, true)]
[EventHandler("onpicked", typeof(PickedEventArgs), true, true)]
[EventHandler("onfilegiven", typeof(FileGivenEventArgs), true, true)]
[EventHandler("onsavestopped", typeof(SaveStoppedEventArgs), true, true)]
[EventHandler("onsavetouched", typeof(SaveTouchedEventArgs), true, true)]
[EventHandler("onchartopened", typeof(ChartOpenedEventArgs), true, true)]
[EventHandler("onswitched", typeof(SwitchedEventArgs), true, true)]
[EventHandler("onlightpicked", typeof(LightPickedEventArgs), true, true)]
[EventHandler("onlevelspicked", typeof(LevelsPickedEventArgs), true, true)]
[EventHandler("onoddspicked", typeof(OddsPickedEventArgs), true, true)]
[EventHandler("onfilterasked", typeof(FilterAskedEventArgs), true, true)]
[EventHandler("onauxclick", typeof(MouseEventArgs), true, true)]
public static class EventHandlers;
