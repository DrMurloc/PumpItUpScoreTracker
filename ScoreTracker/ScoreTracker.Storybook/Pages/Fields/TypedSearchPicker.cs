using Microsoft.AspNetCore.Components;
using ScoreTracker.Components;

namespace ScoreTracker.Storybook.Pages.Fields;

public sealed class TypedSearchPicker<T> : SearchPicker<T>
{
    [Parameter]
    public string? Typed { get; set; }

    [Parameter]
    public bool TakesLong { get; set; }

    protected override void OnParametersSet()
    {
        base.OnParametersSet();
        if (TakesLong) TakeTooLong();
        if (Typed != null) _ = TypeAsync(Typed);
    }

    protected override void Report(Exception problem)
    {
    }
}
