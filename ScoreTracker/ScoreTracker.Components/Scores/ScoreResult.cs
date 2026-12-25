using ScoreTracker.SharedKernel.Enums;

namespace ScoreTracker.Components;

public readonly record struct ScoreResult
{
    public static readonly ScoreResult Broken = new(null, true);

    private ScoreResult(PhoenixPlate? plate, bool isBroken)
    {
        Plate = plate;
        IsBroken = isBroken;
    }

    public PhoenixPlate? Plate { get; }

    public bool IsBroken { get; }

    public static implicit operator ScoreResult(PhoenixPlate? plate) => new(plate, false);
}
