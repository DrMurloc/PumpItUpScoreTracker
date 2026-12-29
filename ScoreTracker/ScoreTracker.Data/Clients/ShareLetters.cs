using SkiaSharp;

namespace ScoreTracker.Data.Clients;

public sealed class ShareLetters(SKColor color, float size, bool bold, SKTypeface? whatTheServerGave) : IDisposable
{
    private readonly SKPaint _paint = new() { Color = color, TextSize = size, IsAntialias = true, Typeface = whatTheServerGave };

    private readonly RecapLettering? _ours = whatTheServerGave is { FamilyName: "Arial" }
        ? null
        : bold ? RecapLettering.Bold : RecapLettering.Plain;

    public float TextSize
    {
        get => _paint.TextSize;
        set => _paint.TextSize = value;
    }

    public float MeasureText(string text)
    {
        return _ours is null ? _paint.MeasureText(text) : _ours.WidthOf(text) * TextSize;
    }

    public void Draw(SKCanvas canvas, string text, float x, float y)
    {
        if (_ours is null) canvas.DrawText(text, x, y, _paint);
        else _ours.Draw(canvas, text, x, y, TextSize, _paint.Color);
    }

    public void Dispose()
    {
        _paint.Dispose();
    }
}
