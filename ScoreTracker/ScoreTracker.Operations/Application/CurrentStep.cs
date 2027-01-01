using ScoreTracker.Operations.Domain;

namespace ScoreTracker.Operations.Application;

internal sealed class CurrentStep
{
    private readonly AsyncLocal<Step?> _step = new();

    public Step? Value
    {
        get => _step.Value;
        set => _step.Value = value;
    }
}
