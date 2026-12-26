using System.Globalization;
using System.Xml.Linq;
using SkiaSharp;

namespace ScoreTracker.Data.Clients;

internal sealed class RecapSignPainter(SKColor sign, SKColor shade, SKColor cut)
{
    private static readonly char[] BetweenNumbers = [' ', ','];

    private readonly IReadOnlyDictionary<string, SKColor?> _colors = new Dictionary<string, SKColor?>
    {
        ["none"] = null, ["white"] = null, ["black"] = SKColors.Black, ["--c"] = sign, ["--sh"] = shade, ["--k"] = cut
    };

    public void Draw(SKCanvas canvas, string art)
    {
        var drawing = XElement.Parse($"<g>{art}</g>");
        var masks = drawing.Elements("mask").ToDictionary(mask => (string)mask.Attribute("id")!);
        foreach (var part in drawing.Elements().Where(part => part.Name != "mask"))
            Draw(canvas, part, new Look(sign, null, 1, false), masks, SKBlendMode.SrcOver);
    }

    private void Draw(SKCanvas canvas, XElement part, Look around, IReadOnlyDictionary<string, XElement> masks,
        SKBlendMode blend)
    {
        var look = LookOf(part, around);
        using var _ = new SKAutoCanvasRestore(canvas);
        if ((string?)part.Attribute("transform") is { } moves) Move(canvas, moves);

        var mask = (string?)part.Attribute("mask") is { } address ? masks[address["url(#".Length..^1]] : null;
        if (mask != null) canvas.SaveLayer();
        foreach (var inner in part.Elements()) Draw(canvas, inner, look, masks, blend);
        using (var shape = ShapeOf(part))
        {
            if (shape != null) Draw(canvas, shape, look, blend);
        }

        if (mask == null) return;

        foreach (var hole in mask.Elements())
            Draw(canvas, hole, new Look(SKColors.Black, null, 1, false), masks, SKBlendMode.DstOut);
        canvas.Restore();
    }

    private static void Draw(SKCanvas canvas, SKPath shape, Look look, SKBlendMode blend)
    {
        if (look.Fill is { } fill)
        {
            using var paint = new SKPaint { Color = fill, IsAntialias = true, BlendMode = blend };
            canvas.DrawPath(shape, paint);
        }

        if (look.Stroke is { } stroke)
        {
            using var paint = new SKPaint
            {
                Color = stroke, IsAntialias = true, BlendMode = blend, Style = SKPaintStyle.Stroke, StrokeWidth = look.StrokeWidth,
                StrokeCap = look.IsRound ? SKStrokeCap.Round : SKStrokeCap.Butt,
                StrokeJoin = look.IsRound ? SKStrokeJoin.Round : SKStrokeJoin.Miter
            };
            canvas.DrawPath(shape, paint);
        }
    }

    private Look LookOf(XElement part, Look around)
    {
        var says = part.Attributes().ToDictionary(attribute => attribute.Name.LocalName, attribute => attribute.Value);
        foreach (var rule in (says.GetValueOrDefault("style") ?? string.Empty).Split(';', StringSplitOptions.RemoveEmptyEntries))
            says[rule[..rule.IndexOf(':')]] = rule[(rule.IndexOf(':') + 1)..];
        return new Look(says.TryGetValue("fill", out var fill) ? ColorOf(fill) : around.Fill,
            says.TryGetValue("stroke", out var stroke) ? ColorOf(stroke) : around.Stroke,
            says.TryGetValue("stroke-width", out var width) ? Number(width) : around.StrokeWidth,
            around.IsRound || says.ContainsKey("stroke-linecap") || says.ContainsKey("stroke-linejoin"));
    }

    private SKColor? ColorOf(string value)
    {
        return _colors[value.Split("var(").Select(name => name.TrimEnd(')', ',')).First(_colors.ContainsKey)];
    }

    private static SKPath? ShapeOf(XElement part)
    {
        if (part.Name == "g") return null;

        var shape = part.Name == "path" ? SKPath.ParseSvgPathData((string)part.Attribute("d")!) : new SKPath();
        if (part.Name == "circle") shape.AddCircle(In(part, "cx"), In(part, "cy"), In(part, "r"));
        if (part.Name == "ellipse")
            shape.AddOval(new SKRect(In(part, "cx") - In(part, "rx"), In(part, "cy") - In(part, "ry"),
                In(part, "cx") + In(part, "rx"), In(part, "cy") + In(part, "ry")));
        shape.FillType = SKPathFillType.EvenOdd;
        return shape;
    }

    private static void Move(SKCanvas canvas, string moves)
    {
        foreach (var move in moves.Split(')', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var (name, by) = (move[..move.IndexOf('(')], move[(move.IndexOf('(') + 1)..]
                .Split(BetweenNumbers, StringSplitOptions.RemoveEmptyEntries).Select(Number).ToArray());
            if (name == "translate") canvas.Translate(by[0], by[1]);
            else if (name == "scale") canvas.Scale(by[0]);
            else canvas.RotateDegrees(by[0], by[1], by[2]);
        }
    }

    private static float In(XElement part, string name)
    {
        return Number((string)part.Attribute(name)!);
    }

    private static float Number(string value)
    {
        return float.Parse(value, CultureInfo.InvariantCulture);
    }

    private readonly record struct Look(SKColor? Fill, SKColor? Stroke, float StrokeWidth, bool IsRound);
}
