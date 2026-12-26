using System.Text;
using SkiaSharp;

namespace ScoreTracker.Data.Clients;

internal sealed class RecapLettering
{
    private const float MeasuredAt = 100;

    private static readonly Rune Space = new(' ');

    private static readonly Lazy<SKTypeface> NamesInKorean = Font("recap-names-ko");
    private static readonly Lazy<SKTypeface> NamesInJapanese = Font("recap-names-ja");
    private static readonly Lazy<SKTypeface> WhatTheOthersLack = Font("recap-names-more");

    public static readonly RecapLettering Titles = new(Font("recap-title"), Font("recap-title-ko"), Font("recap-title-ja"),
        NamesInKorean, NamesInJapanese, WhatTheOthersLack);

    public static readonly RecapLettering Bold = new(Font("barlow-condensed-700"), WhatTheOthersLack, NamesInKorean, NamesInJapanese);
    public static readonly RecapLettering Plain = new(Font("barlow-condensed-600"), WhatTheOthersLack, NamesInKorean, NamesInJapanese);

    private readonly IReadOnlyList<Lazy<SKTypeface>> _faces;

    private RecapLettering(params Lazy<SKTypeface>[] faces)
    {
        _faces = faces;
    }

    public float WidthOf(string text)
    {
        return RunsOf(text).Sum(run =>
        {
            using var font = FontOf(run.Face, MeasuredAt);
            return font.MeasureText(run.Face.GetGlyphs(run.Text)) / MeasuredAt;
        });
    }

    public void Draw(SKCanvas canvas, string text, float x, float y, float size, SKColor color)
    {
        using var paint = new SKPaint { Color = color, IsAntialias = true };
        foreach (var (face, letters) in RunsOf(text))
        {
            using var font = FontOf(face, size);
            canvas.DrawText(letters, x, y, font, paint);
            x += font.MeasureText(face.GetGlyphs(letters));
        }
    }

    public IReadOnlyList<(SKTypeface Face, string Text)> RunsOf(string text)
    {
        var runs = new List<(bool IsOurs, List<Rune> Letters)>();
        foreach (var letter in text.EnumerateRunes().Select(OneWeHave).OfType<Rune>())
        {
            var isOurs = Has(_faces[0], letter);
            if (runs.Count == 0 || runs[^1].IsOurs != isOurs) runs.Add((isOurs, new List<Rune>()));
            runs[^1].Letters.Add(letter);
        }

        return runs.SelectMany(run => InOneFaceWherePossible(run.Letters)).ToArray();
    }

    private Rune? OneWeHave(Rune letter)
    {
        if (_faces.Any(face => Has(face, letter))) return letter;

        return Rune.IsWhiteSpace(letter) ? Space : null;
    }

    private IEnumerable<(SKTypeface Face, string Text)> InOneFaceWherePossible(IReadOnlyCollection<Rune> letters)
    {
        return _faces.FirstOrDefault(face => letters.All(letter => Has(face, letter))) is { } one
            ? [(one.Value, string.Concat(letters))]
            : letters.Select(letter => (_faces.First(face => Has(face, letter)).Value, letter.ToString()));
    }

    private static bool Has(Lazy<SKTypeface> face, Rune letter)
    {
        return face.Value.ContainsGlyph(letter.Value);
    }

    private static SKFont FontOf(SKTypeface face, float size)
    {
        return new SKFont(face, size) { Subpixel = true, Hinting = SKFontHinting.None, LinearMetrics = true };
    }

    private static Lazy<SKTypeface> Font(string file)
    {
        return new Lazy<SKTypeface>(() =>
        {
            using var stream = typeof(RecapLettering).Assembly.GetManifestResourceStream($"{file}.ttf")!;
            return SKTypeface.FromStream(stream);
        });
    }
}
