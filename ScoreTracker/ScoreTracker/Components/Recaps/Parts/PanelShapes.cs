namespace ScoreTracker.Web.Components.Recaps.Parts;

public readonly record struct Spot(double X, double Y, double Z = 0);

public static class PanelShapes
{
    public const int LowerLeft = 0;
    public const int UpperLeft = 1;
    public const int Middle = 2;
    public const int UpperRight = 3;
    public const int LowerRight = 4;

    public const string ArrowPath =
        "M0 0H77L80 3V9.5L67.5 22V34.5L100 67V70L85 85L70 100H67L34.5 67.5H22L9.5 80H3L0 77Z";

    public static readonly IReadOnlyList<Spot> HalfAnArrow = new Spot[]
    {
        new(0, 0), new(77, 0), new(80, 3), new(80, 9.5), new(67.5, 22), new(67.5, 34.5), new(100, 67), new(100, 70),
        new(85, 85)
    };

    public static readonly IReadOnlyList<Spot> Arrow = Whole(HalfAnArrow);

    public static IReadOnlyList<Spot> HalfAnArrowInside(double by)
    {
        var tip = 89.5 - by * Math.Sqrt(2);
        var notch = 33 - by * Math.Sqrt(2);
        var tail = 170 - by * Math.Sqrt(2);
        var shaft = 67.5 - by;
        return new Spot[]
        {
            new(by, by), new(tip - by, by), new(shaft, tip - shaft), new(shaft, shaft - notch),
            new((tail + notch) / 2, (tail - notch) / 2), new(tail / 2, tail / 2)
        };
    }

    public static IReadOnlyList<Spot> ArrowInside(double by)
    {
        return Whole(HalfAnArrowInside(by));
    }

    public static IReadOnlyList<Spot> Octagon(double margin, double corner)
    {
        var (near, far) = (margin + corner, 100 - margin - corner);
        return new Spot[]
        {
            new(near, margin), new(far, margin), new(100 - margin, near), new(100 - margin, far),
            new(far, 100 - margin), new(near, 100 - margin), new(margin, far), new(margin, near)
        };
    }

    public static IReadOnlyList<Spot> Chevron(double top)
    {
        return new Spot[]
        {
            new(150, top), new(174, top + 24), new(174, top + 38), new(150, top + 14), new(126, top + 38),
            new(126, top + 24)
        };
    }

    public static IReadOnlyList<Spot> OtherHalf(IReadOnlyList<Spot> half)
    {
        return half.Select(s => new Spot(X: s.Y, Y: s.X)).ToArray();
    }

    public static IReadOnlyList<Spot> Turned(IEnumerable<Spot> shape, int panel)
    {
        return shape.Select(s => new Spot(panel is UpperRight or LowerRight ? 100 - s.X : s.X,
            panel is LowerLeft or LowerRight ? 100 - s.Y : s.Y)).ToArray();
    }

    private static IReadOnlyList<Spot> Whole(IReadOnlyList<Spot> half)
    {
        return half.Concat(OtherHalf(half.SkipLast(1).ToArray()).Reverse()).ToArray();
    }
}
