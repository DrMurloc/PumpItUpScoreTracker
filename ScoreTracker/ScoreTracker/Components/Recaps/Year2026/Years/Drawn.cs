namespace ScoreTracker.Web.Components.Recaps.Year2026.Years;

public abstract record Drawn;

public sealed record Tube(string Path, string Color, double Width, int Layers, string Beyond, double From, double Takes)
    : Drawn
{
    public bool IsARoad { get; init; }
}

public sealed record DarkTube(string Path, double Width) : Drawn;

public sealed record Dashes(string Path, double Width) : Drawn
{
    public int? Days { get; init; }

    public string? Pattern { get; init; }
}

public sealed record Dot(double X, double Y, double Radius, string Color, double From) : Drawn;

public sealed record Wall(string Path, IReadOnlyList<(string Color, double Width)> Layers, bool IsRubble) : Drawn;

public sealed record YearDrawing(IReadOnlyList<Drawn> Light, IReadOnlyList<StandingLetter> Letters);
