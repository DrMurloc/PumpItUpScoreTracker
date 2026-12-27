using Microsoft.AspNetCore.Components;

namespace ScoreTracker.Components;

public abstract class FieldBase : ComponentBase
{
    [CascadingParameter]
    private protected NameBeside? Beside { get; set; }

    [Parameter]
    [Says("The name, above the box. Checkbox and Switch put it beside theirs. Where a part doesn’t draw it, a screen reader still says it.")]
    public string Label { get; set; } = "";

    [Parameter]
    [Says("One muted line under the box.")]
    public string? Note { get; set; }

    [Parameter]
    [Says("A longer explanation behind a “?” after the label.")]
    public HelpText? Help { get; set; }

    [Parameter]
    [Says("What’s wrong, in the Note’s place. The box turns red, and it’s read aloud.")]
    public string? Error { get; set; }

    [Parameter]
    [Says("Adds the word “optional”.")]
    public bool Optional { get; set; }

    [Parameter]
    [Says("It can’t be changed. The words stay readable.")]
    public bool Disabled { get; set; }

    [Parameter]
    [Says("Why it’s disabled, in the Note’s place.")]
    public string? Why { get; set; }

    internal string? OwnName => Label.Length > 0 ? Label : null;

    internal virtual RenderFragment Name => builder => builder.AddContent(0, Label);

    internal string? NamedBy => Label.Length > 0 ? null : Beside?.Id;

    protected internal virtual string? Wrong => Error;

    internal virtual bool IsWrongByItself => Wrong != null && Wrong != Error;

    internal virtual string? Under => Disabled && Why != null ? Why : Note;

    internal virtual string? SaidBy(string id) => Wrong != null ? $"{id}-e" : Under != null ? $"{id}-n" : null;
}
