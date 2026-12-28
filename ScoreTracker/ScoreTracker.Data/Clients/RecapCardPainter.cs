using ScoreTracker.Domain.Records;
using SkiaSharp;

namespace ScoreTracker.Data.Clients;

internal sealed class RecapCardPainter(SKCanvas canvas, RecapShareCard card,
    IReadOnlyDictionary<RecapShareCard.Picture, SKBitmap> pictures)
{
    public const int Width = 1200;
    public const int Height = 630;
    private const float Bar = 500;
    private const float BetweenWords = .2f;
    private const float LeansOver = .14f;
    private const string Tails = "fgjpqyQç";
    private const string Tall = "bdfhijklt";

    private static readonly char[] BetweenParts = [' ', '\u00a0', RecapShareCard.LineMayEnd];

    private static readonly SKColor Ground = SKColor.Parse("#060D08");
    private static readonly SKColor Pit = SKColor.Parse("#030604");
    private static readonly SKColor Well = SKColor.Parse("#0B1710");
    private static readonly SKColor Tile = SKColor.Parse("#14241B");
    private static readonly SKColor Soft = SKColor.Parse("#BDD0C3");
    private static readonly SKColor Ink = SKColor.Parse("#EAF5EC");
    private static readonly SKColor White = SKColor.Parse("#FFFFFF");
    private static readonly SKColor Black = SKColor.Parse("#120D00");
    private static readonly SKColor Gold = SKColor.Parse("#FFC72E");
    private static readonly SKColor PaleGold = SKColor.Parse("#FFE27A");
    private static readonly SKColor Straw = SKColor.Parse("#FFF0B4");
    private static readonly SKColor Cream = SKColor.Parse("#FFFBE6");
    private static readonly SKColor Bronze = SKColor.Parse("#7A4B00");
    private static readonly SKColor Cloth = SKColor.Parse("#2F8A47");
    private static readonly SKColor DarkCloth = SKColor.Parse("#1C5C2E");
    private static readonly SKColor Leaf = SKColor.Parse("#0F3016");

    private static readonly SKColor[] Rim =
        [SKColor.Parse("#FFF1B0"), SKColor.Parse("#FFC72E"), SKColor.Parse("#D98F00"), SKColor.Parse("#F5BB28")];

    private static readonly RecapSignPainter InBlack = new(Black, Mixed(Black, Gold, .74f), Gold);
    private static readonly RecapSignPainter InGold = new(Gold, Mixed(Gold, Well, .62f), Well);

    public void Draw()
    {
        Light();
        if (card.IsOnTheStage)
        {
            NamePlate(214, MathF.Min(480, OnTheStage() - 268));
        }
        else
        {
            Label();
            NamePlate(176, 560);
            Face(96, 90, 70);
        }

        WhatBacksItUp();
    }

    private void Light()
    {
        using (var gold = SKShader.CreateLinearGradient(new SKPoint(0, 0), new SKPoint(0, Bar), [PaleGold, Gold, Gold], [0, .6f, 1],
                   SKShaderTileMode.Clamp))
        using (var paint = new SKPaint { Shader = gold })
        {
            canvas.DrawRect(0, 0, Width, Bar, paint);
        }

        var from = card.IsOnTheStage ? new SKPoint(930, 190) : new SKPoint(930, 300);
        for (var ray = 0; ray < 18; ray++)
        {
            var angle = (ray * 20 + 4) * MathF.PI / 180;
            Shape(Straw.WithAlpha(77), (from.X, from.Y), Along(angle), Along(angle + .12f));
        }

        Shape(Ground, (0, Bar), (Width, Bar), (Width, Height), (0, Height));

        (float X, float Y) Along(float angle)
        {
            return (from.X + 1300 * MathF.Cos(angle), from.Y + 1300 * MathF.Sin(angle));
        }
    }

    private void Label()
    {
        var parts = card.Label.Split(BetweenParts, StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length > 1) InTwoLines(parts);
        else if (WidthOf(parts[0]) <= 3.1f) BesideItsSign(parts[0]);
        else UnderItsSign(parts[0]);
    }

    private void InTwoLines(string[] parts)
    {
        var glue = card.Label.Contains(RecapShareCard.LineMayEnd) ? string.Empty : " ";
        var isSquare = IsInSquareLetters(card.Label);
        var (lineHeight, height) = isSquare ? (1.02f, .88f) : (.8f, .69f);
        var ((first, second), size) = Enumerable.Range(1, parts.Length - 1)
            .Select(cut => (First: string.Join(glue, parts[..cut]), Second: string.Join(glue, parts[cut..])))
            .Select(lines => (lines, Size: MathF.Min((Bar - 194) / (lineHeight + height + DeepOf(lines.Second)),
                MathF.Min(640 / WidthOf(lines.First), 780 / WidthOf(lines.Second)))))
            .MaxBy(tried => tried.Size);
        var foot = Bar - 28 - DeepOf(second) * size;
        var end = 40 + WidthOf(second) * size;
        var standsOnIt = end > 1160 - SizeOf(card.LabelSign, 430, 420).Width * .8f;
        var signFoot = standsOnIt ? foot - .52f * size + 2 : Bar - 34;
        var sign = SizeOf(card.LabelSign, standsOnIt ? 430 : 1140 - end, signFoot - 24);
        RecapLettering.Titles.Draw(canvas, first, 40, foot - lineHeight * size, size, Black);
        RecapLettering.Titles.Draw(canvas, second, 40, foot, size, Black);
        Draw(card.LabelSign, InBlack, sign, 1168 - sign.Width, signFoot - sign.Height);
    }

    private void BesideItsSign(string label)
    {
        var sign = SizeOf(card.LabelSign, 430, 440);
        var size = MathF.Min(292, (1100 - sign.Width) / WidthOf(label));
        RecapLettering.Titles.Draw(canvas, label, 40, Bar - 30 - DeepOf(label) * size, size, Black);
        Draw(card.LabelSign, InBlack, sign, 1168 - sign.Width, Bar - 34 - sign.Height);
    }

    private void UnderItsSign(string label)
    {
        var size = MathF.Min(292, 1116 / WidthOf(label));
        var foot = Bar - 26 - DeepOf(label) * size;
        var letters = IsInSquareLetters(label) ? .86f : label.TakeLast(3).Any(Tall.Contains) ? .7f : .52f;
        var top = foot - letters * size;
        var sign = SizeOf(card.LabelSign, 430, top - 22);
        RecapLettering.Titles.Draw(canvas, label, 40, foot, size, Black);
        Draw(card.LabelSign, InBlack, sign,
            MathF.Min(1168 - sign.Width, MathF.Max(680, 80 + WidthOf(label) * size - sign.Width)), top - sign.Height + 2);
    }

    private float OnTheStage()
    {
        Curtain(x => x);
        Curtain(x => Width - x);
        var width = WidthOf(card.Label);
        var size = MathF.Min(262, 940 / width);
        RecapLettering.Titles.Draw(canvas, card.Label, 84, 470, size, Black);
        if (IsInSquareLetters(card.Label) && 84 + width * size < 760) return Player(84 + width * size + 40, 484, 7.4f);

        var seat = 84 + (width - RecapLettering.Titles.WidthOf(card.Label[^2..]) + RecapLettering.Titles.WidthOf(card.Label[^2..^1]) * .9f) * size;
        return Player(MathF.Min(seat - 104, 960), 470 - .5f * size, 6.3f);
    }

    private void Curtain(Func<float, float> side)
    {
        On(Cloth, (0, 0), (196, 0), (186, 90), (160, 180), (118, 262), (64, 326), (0, 326));
        On(Cloth, (0, 318), (64, 318), (80, 380), (84, 440), (78, 500), (0, 500));
        On(DarkCloth, (0, 0), (26, 0), (20, 500), (0, 500));
        foreach (var (top, tie) in new[] { (40f, 22f), (84f, 32f), (128f, 42f), (168f, 54f) })
            Limb([new SKPoint(side(top), 0), new SKPoint(side(top * .97f), 110), new SKPoint(side(top * .82f), 210), new SKPoint(side(tie), 322)],
                6, Leaf, SKStrokeCap.Butt);
        On(Gold, (0, 306), (46, 322), (82, 300), (82, 334), (46, 356), (0, 340));

        void On(SKColor color, params (float X, float Y)[] corners)
        {
            Shape(color, corners.Select(corner => (side(corner.X), corner.Y)).ToArray());
        }
    }

    private float Player(float x, float foot, float scale)
    {
        const float ground = 39.8f;
        const float rim = 10.6f;
        (float Width, (double X, double Y)[] Joints)[] limbs =
        [
            (7.4f, [(12.2, 14), (12, 22)]), (4.2f, [(10.2, 24), (6.4, 37.8)]), (4.2f, [(13.8, 24), (18.8, 30.4), (17.4, 37.8)]),
            (3.4f, [(9.2, 12.8), (2.4, 16.6), (7, 21.4)]), (3.4f, [(14.8, 12.6), (22.2, 5.6), (21.6, -6.4)])
        ];
        var head = At((12.4, .8));
        foreach (var limb in limbs) Draw(limb.Joints, limb.Width + 2.6f, Gold);
        Circle(head.X, head.Y, rim * scale, Gold);
        foreach (var limb in limbs) Draw(limb.Joints, limb.Width, Black);
        Face(head.X, head.Y, 9.4f * scale);
        return head.X - rim * scale;

        SKPoint At((double X, double Y) joint)
        {
            return new SKPoint(x + (float)joint.X * scale, foot + ((float)joint.Y - ground) * scale);
        }

        void Draw((double X, double Y)[] joints, float width, SKColor color)
        {
            Limb(joints.Select(At).ToArray(), width * scale, color, SKStrokeCap.Round);
        }
    }

    private void NamePlate(float x, float longest)
    {
        var brand = $"PIU Scores {card.Edition}";
        var end = x + RecapLettering.Plain.WidthOf(brand) * 34;
        Shape(Black, (x - 40, 26), (end + 40, 26), (end + 30, 72), (x - 40, 72));
        RecapLettering.Plain.Draw(canvas, brand, x, 61, 34, Gold);
        var width = RecapLettering.Bold.WidthOf(card.Name);
        if (width > 0)
        {
            var size = MathF.Min(66, longest / width);
            end = x + width * size;
            Shape(White, (x - 40, 72), (end + 44, 72), (end + 27, 150), (x - 40, 150));
            RecapLettering.Bold.Draw(canvas, card.Name, x, 111 + size * .34f, size, Black);
        }
    }

    private void Face(float x, float y, float radius)
    {
        Circle(x, y, radius, Black);
        var inside = radius - 6;
        if (card.Player.Picture is { } address && pictures.TryGetValue(address, out var face))
        {
            using var _ = new SKAutoCanvasRestore(canvas);
            using var round = new SKPath();
            round.AddCircle(x, y, inside);
            canvas.ClipPath(round, SKClipOperation.Intersect, true);
            Fill(face, SKRect.Create(x - radius + 1, y - radius + 1, 2 * radius - 2, 2 * radius - 2));
            return;
        }

        Circle(x, y, inside, SKColor.FromHsl(card.Player.Hue, 38, 30));
        RecapLettering.Bold.Draw(canvas, card.Player.Initial, x - RecapLettering.Bold.WidthOf(card.Player.Initial) * radius / 2,
            y + radius * .34f, radius, Ink);
    }

    private void WhatBacksItUp()
    {
        const float top = Bar + 6;
        var half = card.Second == null ? Width : 590;
        Shape(Well, (0, top), (half + 8, top), (half - 18.4f, Height), (0, Height));
        if (card.First is { } first) Row(first, 36, half - 66);
        if (card.Second is not { } second) return;

        Shape(Tile, (half + 16, top), (Width, top), (Width, Height), (half - 10.4f, Height));
        Row(second, half + 34, Width - half - 60);
    }

    private void Row(RecapShareCard.Row row, float x, float width)
    {
        const float smallestToRead = 23;
        var art = Art(row, x);
        var room = width - art;
        var name = MathF.Min(58, room / (WidthOf(row.Name) * 1.01f));
        var line = MathF.Min(32, room / (RecapLettering.Plain.WidthOf(row.Line) * 1.01f));
        var isAlone = line < smallestToRead;
        RecapLettering.Titles.Draw(canvas, row.Name, x + art, 562 + name * (isAlone ? .34f : .06f), name, row.IsInGold ? Gold : Ink);
        if (!isAlone) RecapLettering.Plain.Draw(canvas, row.Line, x + art, 605, line, Soft);
    }

    private float Art(RecapShareCard.Row row, float x)
    {
        const float usual = 118;
        if (row.Badge is { } badge)
        {
            Draw(badge, x, 524, 132 / 120f);
            return 148;
        }

        if (row.Sign is { } sign)
        {
            var size = SizeOf(sign, 92, 84);
            Draw(sign, InGold, size, x + (92 - size.Width) / 2, 562 - size.Height / 2);
        }
        else if (row.Ball is { } address && pictures.TryGetValue(address, out var ball))
        {
            var scale = MathF.Min(113f / ball.Width, 94f / ball.Height);
            var place = SKRect.Create(x - 6 + (113 - ball.Width * scale) / 2, 515 + (94 - ball.Height * scale) / 2, ball.Width * scale, ball.Height * scale);
            using var light = BubbleLight.Around(row.BallGlowHex, place.Height);
            Fill(ball, place, light);
        }
        else if (row.Number is { } number)
        {
            var width = WidthOf(number);
            var size = MathF.Min(96, 108 / width);
            RecapLettering.Titles.Draw(canvas, number, x, 562 + size * .345f, size, Gold);
            return MathF.Max(usual, width * size + 24);
        }

        return usual;
    }

    private void Draw(RecapShareCard.Badge badge, float x, float y, float scale)
    {
        const string edge = "M15 1H105L118.5 35L105 69H15L1.5 35Z";
        using var _ = new SKAutoCanvasRestore(canvas);
        canvas.Translate(x, y);
        canvas.Scale(scale);
        using (var outline = SKPath.ParseSvgPathData(edge))
        using (var fill = new SKPaint { Color = Pit, IsAntialias = true })
        {
            canvas.DrawPath(outline, fill);
        }

        Line(edge, 3, Pit);
        if (pictures.TryGetValue(badge.Song, out var song))
        {
            using var __ = new SKAutoCanvasRestore(canvas);
            using var window = SKPath.ParseSvgPathData("M19 7H101L112 35L101 63H19L8 35Z");
            canvas.ClipPath(window, SKClipOperation.Intersect, true);
            Fill(song, SKRect.Create((float)badge.Left, (float)badge.Top, (float)badge.Width, (float)badge.Height));
        }

        using (var metal = SKShader.CreateLinearGradient(new SKPoint(0, 1), new SKPoint(0, 69), Rim, [0, .5f, .5f, 1], SKShaderTileMode.Clamp))
        using (var paint = new SKPaint { Shader = metal, IsAntialias = true })
        using (var rim = SKPath.ParseSvgPathData($"{edge}M20 8 9.2 35 20 62H100L110.8 35 100 8Z"))
        {
            rim.FillType = SKPathFillType.EvenOdd;
            canvas.DrawPath(rim, paint);
        }

        Line("M15 1.6H105L118 35", 1.3f, Cream);
        Line("M105 68.4H15L2 35", 1.3f, Bronze);

        void Line(string path, float width, SKColor color)
        {
            using var shape = SKPath.ParseSvgPathData(path);
            using var paint = new SKPaint { Color = color, IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = width };
            canvas.DrawPath(shape, paint);
        }
    }

    private void Draw(RecapShareCard.Sign sign, RecapSignPainter painter, (float Width, float Height, float Scale) size, float x, float y)
    {
        using var _ = new SKAutoCanvasRestore(canvas);
        canvas.Translate(x, y);
        canvas.Scale(size.Scale);
        canvas.Translate(-(float)sign.Left, -(float)sign.Top);
        painter.Draw(canvas, sign.Art);
    }

    private static (float Width, float Height, float Scale) SizeOf(RecapShareCard.Sign sign, float width, float height)
    {
        var (own, tall) = ((float)(sign.Right - sign.Left), (float)(sign.Bottom - sign.Top));
        var scale = MathF.Min(width / own, height / tall);
        return (own * scale, tall * scale, scale);
    }

    private static float WidthOf(string title)
    {
        var words = title.Split(BetweenParts, StringSplitOptions.RemoveEmptyEntries);
        var gap = title.Contains(RecapShareCard.LineMayEnd) ? 0 : BetweenWords;
        return words.Sum(RecapLettering.Titles.WidthOf) + gap * (words.Length - 1) + (IsInSquareLetters(title) ? LeansOver : 0);
    }

    private float DeepOf(string line)
    {
        return IsInSquareLetters(card.Label) ? .14f : line.Any(Tails.Contains) ? .17f : 0;
    }

    private static bool IsInSquareLetters(string text)
    {
        return text.Any(letter => letter is (>= '\u1100' and <= '\u11ff') or (>= '\u2e80' and <= '\ua4cf') or (>= '\uac00' and <= '\ud7af')
            or (>= '\uff00' and <= '\uffef'));
    }

    private void Fill(SKBitmap picture, SKRect place, SKPaint? light = null)
    {
        var scale = MathF.Max(place.Width / picture.Width, place.Height / picture.Height);
        var seen = SKRect.Create((picture.Width - place.Width / scale) / 2, (picture.Height - place.Height / scale) / 2, place.Width / scale,
            place.Height / scale);
        using var paint = new SKPaint { IsAntialias = true, FilterQuality = SKFilterQuality.High, ImageFilter = light?.ImageFilter };
        canvas.DrawBitmap(picture, seen, place, paint);
    }

    private void Shape(SKColor color, params (float X, float Y)[] corners)
    {
        using var shape = new SKPath();
        shape.AddPoly(corners.Select(corner => new SKPoint(corner.X, corner.Y)).ToArray());
        using var paint = new SKPaint { Color = color, IsAntialias = true };
        canvas.DrawPath(shape, paint);
    }

    private void Circle(float x, float y, float radius, SKColor color)
    {
        using var paint = new SKPaint { Color = color, IsAntialias = true };
        canvas.DrawCircle(x, y, radius, paint);
    }

    private void Limb(SKPoint[] joints, float width, SKColor color, SKStrokeCap ends)
    {
        using var limb = new SKPath();
        limb.AddPoly(joints, false);
        using var paint = new SKPaint
        {
            Color = color, IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = width, StrokeCap = ends,
            StrokeJoin = ends == SKStrokeCap.Round ? SKStrokeJoin.Round : SKStrokeJoin.Miter
        };
        canvas.DrawPath(limb, paint);
    }

    private static SKColor Mixed(SKColor first, SKColor second, float share)
    {
        return new SKColor(Part(first.Red, second.Red), Part(first.Green, second.Green), Part(first.Blue, second.Blue));

        byte Part(byte one, byte other)
        {
            return (byte)MathF.Round(one * share + other * (1 - share));
        }
    }
}
