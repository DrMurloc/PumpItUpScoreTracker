using ScoreTracker.Web.Components.Recaps.Words;

namespace ScoreTracker.Web.Components.Recaps.Year2026.Years;

public sealed class StandingLetter(string text, double x, double y, double width, double size, bool isForeign = false)
{
    public string Text { get; } = text;

    public double Size { get; } = size;

    public bool IsForeign { get; } = isForeign;

    public double X { get; set; } = x;

    public double Y { get; set; } = y;

    public double Width { get; } = width;

    public double End => X + Width;

    public double Turn { get; set; }

    public double StandsUpAt { get; set; }

    public double ThrownFrom { get; set; }

    public bool IsOff { get; set; }

    public TitleLetter Glyph => new(Text, 0, Width / Size * 100, IsForeign);
}
