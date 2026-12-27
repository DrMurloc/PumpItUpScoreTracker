using static System.FormattableString;

namespace ScoreTracker.Web.Components.Recaps.Parts;

public sealed class Lens(double far = 1.62, double near = 2.52, double back = 398, double front = 752, double raisedBy = 0)
{
    private const int Ground = 300;

    public static readonly Lens OnAStep = new(.86, 1.02, 8, 92) { Width = 330, Height = 96 };

    public static readonly Lens InFrontOfTheMachine = new(1.07, 1.27, 6, 80) { Width = 400, Height = 84 };

    public static Lens OnTheFloor(int width, double far, double near)
    {
        return new Lens(far, near, 20, 438) { Width = width, Height = 372 };
    }

    private readonly double _depth = Ground / (1 / far - 1 / near);
    private readonly double _drop = (front - back) / (near - far);

    public int Width { get; private init; } = 750;

    public int Height { get; private init; } = 740;

    public double ScaleAt(double y)
    {
        return _depth / (_depth / near + Ground - y);
    }

    public Spot See(Spot spot)
    {
        var scale = ScaleAt(spot.Y);
        return new Spot(Width / 2d + (spot.X - Ground / 2d) * scale,
            back - _drop * far + raisedBy * far + (_drop - spot.Z) * scale);
    }

    public string Points(IEnumerable<Spot> shape)
    {
        return string.Join(' ', shape.Select(See).Select(s => Invariant($"{s.X:0.0},{s.Y:0.0}")));
    }

    public string LyingAt(Spot spot, double tall)
    {
        var scale = ScaleAt(spot.Y);
        var lean = scale * scale / _depth;
        var seen = See(spot);
        return Invariant(
            $"matrix({scale:0.000} 0.000 {(spot.X - Ground / 2d) * lean:0.000} {(_drop - spot.Z) * lean * tall:0.000} {seen.X:0.000} {seen.Y:0.000})");
    }
}
