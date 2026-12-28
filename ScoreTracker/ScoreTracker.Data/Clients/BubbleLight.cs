using SkiaSharp;

namespace ScoreTracker.Data.Clients;

internal static class BubbleLight
{
    private const float Rim = 1 / 28f;
    private const float Reach = 5.6f / 28f;

    public static SKPaint? Around(string? hex, float height, float reach = Reach)
    {
        if (hex == null) return null;
        var color = SKColor.Parse(hex);
        var rim = Shadow(Rim, Shadow(Rim, null));
        return new SKPaint { IsAntialias = true, ImageFilter = Shadow(reach, rim) };

        SKImageFilter Shadow(float spread, SKImageFilter? around) => SKImageFilter.CreateDropShadow(0, 0, height * spread, height * spread, color, around);
    }
}
