namespace ScoreTracker.Web.Components.Recaps.Year2026.Years;

public enum ScreenShape
{
    Tall,
    Square,
    Wide
}

public sealed record Board(ScreenShape Shape, double Width, double Height, double Left, double Right, double Top,
    double SmallLetters, double Floor, double BiggestLetters, double Unit)
{
    public static readonly IReadOnlyList<Board> All = new[]
    {
        new Board(ScreenShape.Tall, 390, 450, 18, 372, 118, 84, 430, 150, .64),
        new Board(ScreenShape.Square, 750, 600, 30, 716, 246, 140, 558, 236, 1),
        new Board(ScreenShape.Wide, 1240, 520, 40, 1196, 214, 190, 500, 330, 1.25)
    };

    public double By(double tall, double square, double wide)
    {
        return Shape switch { ScreenShape.Tall => tall, ScreenShape.Square => square, _ => wide };
    }
}
