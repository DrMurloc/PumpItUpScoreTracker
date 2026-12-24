namespace ScoreTracker.Web.Components.Recaps.Parts;

public static class Glow
{
    public static IEnumerable<(double Width, double Opacity)> Strokes(double width, double reach, double strength,
        int layers)
    {
        var before = 0d;
        for (var i = 0; i < layers; i++)
        {
            var away = width / 2 + (reach - width / 2) * (1 - i / (layers - 1d));
            var here = strength * Math.Exp(-Math.Pow(away / (reach * .44), 2));
            yield return (away * 2, 1 - (1 - here) / (1 - before));
            before = here;
        }
    }
}
