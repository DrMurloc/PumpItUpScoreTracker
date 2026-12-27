using ScoreTracker.Components;

namespace ScoreTracker.Web.Components.CommunityTools.Wires.ToolPages;

public sealed class TypedText(Func<string, string>? asKept = null)
{
    private string _typed = "";

    public string Typed
    {
        get => _typed;
        set => (_typed, Wrong) = (value, null);
    }

    public string Saved { get; private set; } = "";

    public string? Wrong { get; set; }

    public string Words => Typed.Trim();

    public string? WordsOrNothing => IsEmpty ? null : Words;

    public bool IsEmpty => Words.Length == 0;

    public bool IsChanged => AsKept(Words) != AsKept(Saved.Trim());

    public FormStepState StepOf(bool isNeeded = true) => (IsEmpty, IsChanged) switch
    {
        (true, _) => isNeeded ? FormStepState.Open : FormStepState.Optional,
        (_, true) => FormStepState.Changed,
        _ => FormStepState.Done
    };

    public void Learn(string? saved)
    {
        var now = saved ?? "";
        if (now == Saved) return;
        var isLeftAsItWas = !IsChanged;
        Saved = now;
        if (isLeftAsItWas) PutBack();
    }

    public void WasSavedAs(string words) => Saved = words;

    public void PutBack() => Typed = Saved;

    private string AsKept(string words) => asKept == null ? words : asKept(words);
}
