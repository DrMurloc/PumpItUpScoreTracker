namespace ScoreTracker.Domain.Records
{
    [ExcludeFromCodeCoverage]
    public readonly record struct StepArrow(int Panel, decimal Time, string Limb);

    [ExcludeFromCodeCoverage]
    public sealed record StanceProfile(
        bool IsDoubles,
        decimal PadShareMid4,
        decimal PadShareMid6,
        decimal Diagonal,
        decimal SideOn,
        decimal Crossed,
        decimal BracketRowShare,
        decimal RepeatedPanelShare);
}
