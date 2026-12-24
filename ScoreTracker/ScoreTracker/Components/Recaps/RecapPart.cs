using Microsoft.AspNetCore.Components;

namespace ScoreTracker.Web.Components.Recaps;

public abstract class RecapPart : ComponentBase
{
    [CascadingParameter] protected OpenedRecap Recap { get; set; } = null!;
}
