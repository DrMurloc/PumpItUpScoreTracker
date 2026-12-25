namespace ScoreTracker.Web.Components.Recaps.Parts;

public sealed record Pose(Spot Head, IReadOnlyList<Spot> Trunk, IReadOnlyList<IReadOnlyList<Spot>> Arms,
    IReadOnlyList<IReadOnlyList<Spot>> Legs)
{
    public const double Ground = 40.3;
    public const double Width = 32;
    private const double HeadRadius = 9;

    public IReadOnlyList<IReadOnlyList<Spot>> Boots { get; init; } = Array.Empty<IReadOnlyList<Spot>>();

    public string? Holds { get; init; }

    public double TrunkWidth { get; init; } = 7.4;

    public double? Top { get; init; }

    public double? MovedToTheMiddleBy { get; init; }

    public double OffTheMiddle => MovedToTheMiddleBy ?? Math.Min(0, Width / 2 - 4 - Head.X);

    public double HighestPoint => Math.Min(Head.Y - HeadRadius, Top ?? double.MaxValue);

    public double Height => Ground - HighestPoint + .4;

    public double HeadAboveGround => Ground - Head.Y;
}
