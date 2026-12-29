using System.Collections.Concurrent;
using Microsoft.Extensions.Caching.Memory;
using QRCoder;
using ScoreTracker.Domain.Records;
using ScoreTracker.Domain.SecondaryPorts;
using SkiaSharp;

namespace ScoreTracker.Data.Clients;

public sealed class SkiaShareCardRenderer : IShareCardRenderer
{
    private const int Width = 1000;
    private const int Pad = 16;
    private const int TileWidth = 140;
    private const int JacketHeight = 80;
    private const int BandHeight = 24;
    private const int RowLabelHeight = 38;
    private const int HeaderHeight = 96;
    private const int FooterHeight = 96;
    private const int GradeWidth = 34;
    private const int GradeHeight = 24;
    private const int BubbleHeight = 24;
    private const int QrSize = 64;
    private const int LegendRowHeight = 24;

    private const int FetchBatchSize = 8;
    private const int MostBytesOfRecapCardsKept = 30_000_000;

    private static readonly TimeSpan RecapCardsKeptFor = TimeSpan.FromMinutes(10);
    private static readonly TimeSpan LongestWaitForAPicture = TimeSpan.FromSeconds(4);
    private static readonly MemoryCache RecapCards = new(new MemoryCacheOptions { SizeLimit = MostBytesOfRecapCardsKept });

    private static readonly Lazy<SKTypeface> Bold = new(() => ArialOr("barlow-condensed-700", SKTypeface.FromFamilyName("Arial", SKFontStyle.Bold)));
    private static readonly Lazy<SKTypeface> Plain = new(() => ArialOr("barlow-condensed-600", SKTypeface.FromFamilyName("Arial", SKFontStyle.Normal)));

    private static readonly HttpClient Http = new();
    private static readonly ConcurrentDictionary<string, SKBitmap?> ImageCache = new();

    public async Task PrefetchImages(IReadOnlyList<string> urls, CancellationToken cancellationToken = default)
    {
        foreach (var batch in urls.Distinct().Chunk(FetchBatchSize))
        {
            cancellationToken.ThrowIfCancellationRequested();
            await Task.WhenAll(batch.Select(u => LoadImage(u, cancellationToken)));
        }
    }

    public async Task<byte[]> RenderTierListCard(TierListShareCard card,
        CancellationToken cancellationToken = default)
    {
        var allUrls = card.Rows.SelectMany(r => r.Tiles)
            .SelectMany(t => new[] { t.JacketUrl, t.GradeUrl, t.PlateUrl, t.BubbleUrl, t.ExpectedGradeUrl })
            .Append(card.BubbleUrl)
            .Where(u => u != null)
            .Select(u => u!)
            .Distinct()
            .ToArray();
        await PrefetchImages(allUrls, cancellationToken);

        var bubble = card.BubbleUrl == null ? null : await LoadImage(card.BubbleUrl, cancellationToken);
        var tiles = new Dictionary<TierListShareCard.Tile,
            (SKBitmap? Jacket, SKBitmap? Grade, SKBitmap? Plate, SKBitmap? Bubble, SKBitmap? Expected)>();
        foreach (var tile in card.Rows.SelectMany(r => r.Tiles))
            tiles[tile] = (await LoadImage(tile.JacketUrl, cancellationToken),
                tile.GradeUrl == null ? null : await LoadImage(tile.GradeUrl, cancellationToken),
                tile.PlateUrl == null ? null : await LoadImage(tile.PlateUrl, cancellationToken),
                tile.BubbleUrl == null ? null : await LoadImage(tile.BubbleUrl, cancellationToken),
                tile.ExpectedGradeUrl == null ? null : await LoadImage(tile.ExpectedGradeUrl, cancellationToken));

        var all = card.Rows.SelectMany(r => r.Tiles).ToArray();
        var captionBand = all.Any(t => t.Caption != null);
        var skillsBand = all.Any(t => t.SkillChips is { Count: > 0 });
        var tileHeight = JacketHeight + (captionBand ? BandHeight : 0) + (skillsBand ? BandHeight : 0);

        using var titlePaint = TextPaint(card.InkHex, 32, true);
        using var subtitlePaint = TextPaint(card.InkMutedHex, 15, false);
        using var stampPaint = TextPaint(card.AccentHex, 16, true);
        using var legendPaint = TextPaint(card.InkMutedHex, 13, false);

        var tilesPerRow = (Width - Pad) / (TileWidth + Pad);
        var legendHeight = MeasureLegendHeight(card.Legend, legendPaint);
        var height = HeaderHeight + FooterHeight + legendHeight + card.Rows.Sum(row =>
            RowLabelHeight + (int)Math.Ceiling((double)row.Tiles.Count / tilesPerRow) * (tileHeight + Pad));

        using var surface = SKSurface.Create(new SKImageInfo(Width, height));
        var canvas = surface.Canvas;
        canvas.Clear(SKColor.Parse(card.BackgroundHex));

        var y = Pad;
        var x = Pad;
        if (bubble != null)
        {
            canvas.DrawBitmap(bubble, SKRect.Create(x, y, 56, 56));
            x += 56 + Pad;
        }

        var stampWidth = 0f;
        if (!string.IsNullOrWhiteSpace(card.Stamp))
        {
            stampWidth = stampPaint.MeasureText(card.Stamp) + 24;
            var stampRect = SKRect.Create(Width - Pad - stampWidth, y + 8, stampWidth, 34);
            using (var stampBorder = new SKPaint
                   {
                       Style = SKPaintStyle.Stroke, StrokeWidth = 2, Color = SKColor.Parse(card.AccentHex),
                       IsAntialias = true
                   })
            {
                canvas.DrawRoundRect(stampRect, 8, 8, stampBorder);
            }

            canvas.DrawText(card.Stamp, stampRect.Left + 12, stampRect.MidY + 6, stampPaint);
        }

        var titleRoom = Width - Pad - stampWidth - 12 - x;
        var titleText = card.Title;
        while (titlePaint.MeasureText(titleText) > titleRoom && titlePaint.TextSize > 22) titlePaint.TextSize -= 2;
        if (titlePaint.MeasureText(titleText) > titleRoom) titleText = Ellipsize(titleText, titlePaint, titleRoom);
        canvas.DrawText(titleText, x, y + 32, titlePaint);
        canvas.DrawText(card.Subtitle, x, y + 58, subtitlePaint);
        y = HeaderHeight;

        foreach (var row in card.Rows)
        {
            using var rowPaint = TextPaint(row.ColorHex, 20, true);
            canvas.DrawText(row.Name, Pad, y + 24, rowPaint);
            y += RowLabelHeight;
            x = Pad;
            foreach (var tile in row.Tiles)
            {
                if (x + TileWidth > Width - Pad)
                {
                    x = Pad;
                    y += tileHeight + Pad;
                }

                DrawTile(canvas, card, tile, tiles[tile], SKRect.Create(x, y, TileWidth, tileHeight),
                    captionBand, skillsBand);
                x += TileWidth + Pad;
            }

            y += tileHeight + Pad;
        }

        y += DrawLegend(canvas, card.Legend, legendPaint, y);

        using (var line = new SKPaint
               {
                   Style = SKPaintStyle.Stroke, StrokeWidth = 1, Color = SKColor.Parse(card.InkMutedHex)
               })
        {
            canvas.DrawLine(Pad, y + 4, Width - Pad, y + 4, line);
        }

        canvas.DrawText(card.LinkUrl, Pad, y + 40, subtitlePaint);
        var qr = RenderQr(card.LinkUrl);
        canvas.DrawBitmap(qr, SKRect.Create(Width - Pad - QrSize, y + 12, QrSize, QrSize));

        using var image = surface.Snapshot();
        using var data = image.Encode(SKEncodedImageFormat.Png, 95);
        return data.ToArray();
    }

    public Task<byte[]> RenderRecapCard(RecapShareCard card, CancellationToken cancellationToken = default)
    {
        return RecapCards.GetOrCreateAsync(card, async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = RecapCardsKeptFor;
            var picture = await DrawRecapCard(card, cancellationToken);
            entry.Size = picture.Length;
            return picture;
        })!;
    }

    private static async Task<byte[]> DrawRecapCard(RecapShareCard card, CancellationToken cancellationToken)
    {
        var addresses = new[] { card.Player.Picture, card.First?.Badge?.Song, card.First?.Ball, card.Second?.Badge?.Song, card.Second?.Ball };
        var pictures = (await Task.WhenAll(addresses.OfType<RecapShareCard.Picture>().Distinct()
                .Select(async address => (Address: address, Picture: await Load(address, cancellationToken)))))
            .Where(loaded => loaded.Picture != null).ToDictionary(loaded => loaded.Address, loaded => loaded.Picture!);
        try
        {
            using var surface = SKSurface.Create(new SKImageInfo(RecapCardPainter.Width, RecapCardPainter.Height));
            new RecapCardPainter(surface.Canvas, card, pictures).Draw();
            using var image = surface.Snapshot();
            using var data = image.Encode(SKEncodedImageFormat.Png, 100);
            return data.ToArray();
        }
        finally
        {
            foreach (var picture in pictures.Values) picture.Dispose();
        }
    }

    private static async Task<SKBitmap?> Load(RecapShareCard.Picture address, CancellationToken cancellationToken)
    {
        return await Load(address.Url, cancellationToken) ??
               (address.Otherwise == null ? null : await Load(address.Otherwise, cancellationToken));
    }

    private static async Task<SKBitmap?> Load(string url, CancellationToken cancellationToken)
    {
        using var patience = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        patience.CancelAfter(LongestWaitForAPicture);
        try
        {
            return SKBitmap.Decode(await Http.GetByteArrayAsync(url, patience.Token));
        }
        catch (Exception e) when (e is HttpRequestException || !cancellationToken.IsCancellationRequested)
        {
            return null;
        }
    }

    private static void DrawTile(SKCanvas canvas, TierListShareCard card, TierListShareCard.Tile tile,
        (SKBitmap? Jacket, SKBitmap? Grade, SKBitmap? Plate, SKBitmap? Bubble, SKBitmap? Expected) art,
        SKRect rect, bool captionBand, bool skillsBand)
    {
        var jacketRect = SKRect.Create(rect.Left, rect.Top, rect.Width, JacketHeight);
        canvas.Save();
        canvas.ClipRoundRect(new SKRoundRect(rect, 6));
        if (captionBand || skillsBand)
            using (var bandFill = new SKPaint { Style = SKPaintStyle.Fill, Color = SKColor.Parse(card.SurfaceHex) })
            {
                canvas.DrawRect(SKRect.Create(rect.Left, jacketRect.Bottom, rect.Width, rect.Bottom - jacketRect.Bottom),
                    bandFill);
            }

        if (art.Jacket != null) canvas.DrawBitmap(art.Jacket, jacketRect);

        var bandY = jacketRect.Bottom;
        if (captionBand)
        {
            if (tile.Caption != null)
                using (var captionPaint = TextPaint(card.InkHex, 12, true))
                {
                    canvas.DrawText(Ellipsize(tile.Caption, captionPaint, rect.Width - 14),
                        rect.Left + 7, bandY + 16, captionPaint);
                }

            bandY += BandHeight;
        }

        if (skillsBand) DrawSkillChips(canvas, tile.SkillChips, rect, bandY);
        canvas.Restore();

        if (art.Bubble != null)
        {
            var bubbleWidth = art.Bubble.Height == 0
                ? BubbleHeight
                : BubbleHeight * (float)art.Bubble.Width / art.Bubble.Height;
            using var glow = BubbleLight.Around(tile.BubbleGlowHex, BubbleHeight);
            canvas.DrawBitmap(art.Bubble,
                SKRect.Create(jacketRect.Left + 4, jacketRect.Top + 4, bubbleWidth, BubbleHeight), glow);
        }

        if (tile.CompactMarks) DrawCompactMarks(canvas, card, tile, art, jacketRect);
        else DrawClassicMarks(canvas, card, tile, art, jacketRect);

        if (tile.BadgeHex != null)
        {
            if (tile.Outline == TileOutline.Dot)
                using (var badge = new SKPaint
                       {
                           Style = SKPaintStyle.Fill, Color = SKColor.Parse(tile.BadgeHex), IsAntialias = true
                       })
                {
                    canvas.DrawCircle(rect.Right - 9, rect.Top + 9, 6, badge);
                }
            else
            {
                var borderRect = new SKRoundRect(SKRect.Inflate(rect, -1, -1), 6);
                if (tile.Glow)
                    using (var halo = new SKPaint
                           {
                               Style = SKPaintStyle.Stroke, StrokeWidth = 5,
                               Color = SKColor.Parse(tile.BadgeHex).WithAlpha(150), IsAntialias = true,
                               MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 4)
                           })
                    {
                        canvas.DrawRoundRect(borderRect, halo);
                    }

                using (var border = new SKPaint
                       {
                           Style = SKPaintStyle.Stroke, StrokeWidth = 2,
                           Color = SKColor.Parse(tile.BadgeHex), IsAntialias = true,
                           PathEffect = DashFor(tile.Outline)
                       })
                {
                    canvas.DrawRoundRect(borderRect, border);
                }
            }
        }
    }

    private static void DrawClassicMarks(SKCanvas canvas, TierListShareCard card, TierListShareCard.Tile tile,
        (SKBitmap? Jacket, SKBitmap? Grade, SKBitmap? Plate, SKBitmap? Bubble, SKBitmap? Expected) art,
        SKRect jacketRect)
    {
        var right = jacketRect.Right - 4;
        if (tile.CornerLabel != null)
            right = DrawCorner(canvas, tile.CornerLabel, tile.CornerHex ?? card.AccentHex, right,
                jacketRect.Bottom - 4, card.InkHex);

        if (art.Plate != null)
        {
            canvas.DrawBitmap(art.Plate,
                SKRect.Create(right - GradeWidth, jacketRect.Bottom - GradeHeight - 4, GradeWidth, GradeHeight));
            right -= GradeWidth + 4;
        }

        if (art.Grade != null)
            canvas.DrawBitmap(art.Grade, tile.CornerLabel == null
                ? SKRect.Create(right - GradeWidth, jacketRect.Bottom - GradeHeight - 4, GradeWidth, GradeHeight)
                : SKRect.Create(jacketRect.Left + 4, jacketRect.Bottom - GradeHeight - 4, GradeWidth, GradeHeight));
    }

    private static void DrawCompactMarks(SKCanvas canvas, TierListShareCard card, TierListShareCard.Tile tile,
        (SKBitmap? Jacket, SKBitmap? Grade, SKBitmap? Plate, SKBitmap? Bubble, SKBitmap? Expected) art,
        SKRect jacketRect)
    {
        const int markArtHeight = 13;
        var left = jacketRect.Left + 4;
        var bottom = jacketRect.Bottom - 4;
        if (tile.ScoreLabel != null)
        {
            DrawBoxedText(canvas, tile.ScoreLabel, tile.ScoreMuted ? card.InkMutedHex : "#FFFFFF",
                card.InkMutedHex, left, bottom);
            bottom -= BoxHeight + 3;
        }

        var x = left;
        if (art.Grade != null) x = DrawBoxedArt(canvas, art.Grade, x, bottom, card.InkMutedHex, markArtHeight) + 3;
        if (art.Plate != null) DrawBoxedArt(canvas, art.Plate, x, bottom, card.InkMutedHex, markArtHeight);

        var right = jacketRect.Right - 4;
        if (tile.CornerLabel != null)
            right = DrawCorner(canvas, tile.CornerLabel, tile.CornerHex ?? card.AccentHex, right,
                jacketRect.Bottom - 4, card.InkHex);

        if (art.Expected != null)
        {
            const int expectedHeight = 16;
            var expectedRect = ArtRect(art.Expected, 0, jacketRect.Bottom - 5 - expectedHeight, expectedHeight);
            canvas.DrawBitmap(art.Expected,
                SKRect.Create(right - expectedRect.Width, expectedRect.Top, expectedRect.Width, expectedHeight));
        }
    }

    private static SKRect ArtRect(SKBitmap art, float left, float top, float height)
    {
        var width = art.Height == 0 ? height : height * art.Width / art.Height;
        return SKRect.Create(left, top, width, height);
    }

    private static void DrawSkillChips(SKCanvas canvas, IReadOnlyList<TierListShareCard.SkillChip>? chips,
        SKRect rect, float bandY)
    {
        if (chips is not { Count: > 0 }) return;
        var x = rect.Left + 5;
        foreach (var chip in chips)
        {
            using var chipText = TextPaint(chip.Hex, 10, true);
            var width = chipText.MeasureText(chip.Label) + 12;
            if (x + width > rect.Right - 5) break;
            var box = SKRect.Create(x, bandY + 4, width, 16);
            using (var fill = new SKPaint
                   {
                       Style = SKPaintStyle.Fill, Color = SKColor.Parse(chip.Hex).WithAlpha(40), IsAntialias = true
                   })
            {
                canvas.DrawRoundRect(new SKRoundRect(box, 8), fill);
            }

            using (var border = new SKPaint
                   {
                       Style = SKPaintStyle.Stroke, StrokeWidth = 1, Color = SKColor.Parse(chip.Hex).WithAlpha(140),
                       IsAntialias = true
                   })
            {
                canvas.DrawRoundRect(new SKRoundRect(box, 8), border);
            }

            canvas.DrawText(chip.Label, box.Left + 6, box.Bottom - 4.5f, chipText);
            x += width + 4;
        }
    }

    private static int MeasureLegendHeight(IReadOnlyList<TierListShareCard.LegendEntry>? legend, SKPaint paint)
    {
        if (legend is not { Count: > 0 }) return 0;
        var rows = 1;
        var x = (float)Pad;
        foreach (var entry in legend)
        {
            var width = EntryWidth(entry, paint);
            if (x + width > Width - Pad)
            {
                rows++;
                x = Pad;
            }

            x += width;
        }

        return rows * LegendRowHeight + 4;
    }

    private static float EntryWidth(TierListShareCard.LegendEntry entry, SKPaint paint) =>
        14 + 6 + paint.MeasureText(entry.Label) + 20;

    private static int DrawLegend(SKCanvas canvas, IReadOnlyList<TierListShareCard.LegendEntry>? legend,
        SKPaint paint, int top)
    {
        if (legend is not { Count: > 0 }) return 0;
        var x = (float)Pad;
        var y = top + 4;
        foreach (var entry in legend)
        {
            var width = EntryWidth(entry, paint);
            if (x + width > Width - Pad)
            {
                y += LegendRowHeight;
                x = Pad;
            }

            using (var swatch = new SKPaint
                   {
                       Style = SKPaintStyle.Stroke, StrokeWidth = 2, Color = SKColor.Parse(entry.Hex),
                       IsAntialias = true, PathEffect = DashFor(entry.Outline)
                   })
            {
                canvas.DrawRoundRect(new SKRoundRect(SKRect.Create(x, y + 4, 14, 14), 4), swatch);
            }

            canvas.DrawText(entry.Label, x + 20, y + 15, paint);
            x += width;
        }

        return y - top + LegendRowHeight;
    }

    private static string Ellipsize(string text, SKPaint paint, float maxWidth)
    {
        if (paint.MeasureText(text) <= maxWidth) return text;
        var kept = text;
        while (kept.Length > 1 && paint.MeasureText(kept + "…") > maxWidth) kept = kept[..^1];
        return kept + "…";
    }

    private static float DrawCorner(SKCanvas canvas, string label, string hex, float right, float bottom,
        string inkHex)
    {
        using var text = TextPaint(hex, 13, true);
        var width = text.MeasureText(label) + 10;
        var box = SKRect.Create(right - width, bottom - BoxHeight, width, BoxHeight);
        DrawBox(canvas, box, hex);
        canvas.DrawText(label, box.Left + 5, box.Bottom - 5, text);
        return box.Left - 4;
    }

    private const int BoxHeight = 19;

    private static void DrawBox(SKCanvas canvas, SKRect box, string borderHex)
    {
        using (var fill = new SKPaint { Style = SKPaintStyle.Fill, Color = new SKColor(0, 0, 0, 209), IsAntialias = true })
        {
            canvas.DrawRoundRect(new SKRoundRect(box, 4), fill);
        }

        using (var border = new SKPaint
               {
                   Style = SKPaintStyle.Stroke, StrokeWidth = 1, Color = SKColor.Parse(borderHex), IsAntialias = true
               })
        {
            canvas.DrawRoundRect(new SKRoundRect(box, 4), border);
        }
    }

    private static float DrawBoxedText(SKCanvas canvas, string label, string textHex, string borderHex, float left,
        float bottom)
    {
        using var text = TextPaint(textHex, 13, true);
        var width = text.MeasureText(label) + 10;
        var box = SKRect.Create(left, bottom - BoxHeight, width, BoxHeight);
        DrawBox(canvas, box, borderHex);
        canvas.DrawText(label, box.Left + 5, box.Bottom - 5, text);
        return box.Right;
    }

    private static float DrawBoxedArt(SKCanvas canvas, SKBitmap art, float left, float bottom, string borderHex,
        float artHeight)
    {
        var artRect = ArtRect(art, left + 4, bottom - BoxHeight + (BoxHeight - artHeight) / 2f, artHeight);
        var box = SKRect.Create(left, bottom - BoxHeight, artRect.Width + 8, BoxHeight);
        DrawBox(canvas, box, borderHex);
        canvas.DrawBitmap(art, artRect);
        return box.Right;
    }

    private static SKPathEffect? DashFor(TileOutline outline) => outline switch
    {
        TileOutline.Dashed => SKPathEffect.CreateDash(new[] { 6f, 4f }, 0),
        TileOutline.Dotted => SKPathEffect.CreateDash(new[] { 2f, 3f }, 0),
        _ => null
    };

    private static SKPaint TextPaint(string hex, float size, bool bold)
    {
        return new SKPaint
        {
            Color = SKColor.Parse(hex),
            TextSize = size,
            IsAntialias = true,
            Typeface = (bold ? Bold : Plain).Value
        };
    }

    public static SKTypeface ArialOr(string ours, SKTypeface? whatTheServerGave)
    {
        return whatTheServerGave is { FamilyName: "Arial" } arial ? arial : RecapLettering.Font(ours).Value;
    }

    private static SKBitmap RenderQr(string url)
    {
        using var generator = new QRCodeGenerator();
        using var data = generator.CreateQrCode(url, QRCodeGenerator.ECCLevel.Q);
        var png = new PngByteQRCode(data).GetGraphic(4);
        return SKBitmap.Decode(png);
    }

    private static async Task<SKBitmap?> LoadImage(string url, CancellationToken cancellationToken)
    {
        if (ImageCache.TryGetValue(url, out var cached)) return cached;
        try
        {
            var bytes = await Http.GetByteArrayAsync(url, cancellationToken);
            var bitmap = SKBitmap.Decode(bytes);
            ImageCache[url] = bitmap;
            return bitmap;
        }
        catch (HttpRequestException)
        {
            ImageCache[url] = null;
            return null;
        }
    }
}
