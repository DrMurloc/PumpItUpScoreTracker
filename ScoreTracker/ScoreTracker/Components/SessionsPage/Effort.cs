using ScoreTracker.SharedKernel.Models;

namespace ScoreTracker.Web.Components.SessionsPage;

public enum EffortKind
{
    FurtherThanEver,
    AnotherTry,
    NewPass,
    OnceMore
}

public sealed record Effort(EffortKind Kind, Chart Chart)
{
    public int Tries { get; init; }

    public int Far { get; init; }

    public int FarBefore { get; init; }

    public int PlaceInFolder { get; init; }

    public int UnderTheBest { get; init; }
}
