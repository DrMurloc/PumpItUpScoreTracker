using System.Linq;
using System.Threading.Tasks;
using ScoreTracker.Data.Clients;
using ScoreTracker.Domain.Records;
using SkiaSharp;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class RecapPictureTests
{
    private const int NameStartsAt = 176;
    private const float NameStandsOn = 133.44f;
    private const int SizeOfAName = 66;

    private readonly SkiaShareCardRenderer _renderer = new();

    private static RecapShareCard CardOf(string name)
    {
        return new RecapShareCard(name, new RecapShareCard.Face(null, "P", 95), "2026", "Cool Head",
            new RecapShareCard.Sign("<path d=\"M0 0H64V64H0Z\"/>", 0, 0, 64, 64));
    }

    private static SKTypeface LettersIn(string file)
    {
        using var stream = typeof(SkiaShareCardRenderer).Assembly.GetManifestResourceStream($"{file}.ttf")!;
        return SKTypeface.FromStream(stream);
    }

    [Fact]
    [Trait("Verifies", "DECK-026")]
    public async Task ItIs1200By630AndDrawnOnceForTheSameCard()
    {
        var drawn = await _renderer.RenderRecapCard(CardOf("PLAYERONE"));

        using var picture = SKBitmap.Decode(drawn);
        Assert.Equal((1200, 630), (picture.Width, picture.Height));
        Assert.Same(drawn, await _renderer.RenderRecapCard(CardOf("PLAYERONE")));
        Assert.NotSame(drawn, await _renderer.RenderRecapCard(CardOf("PLAYERTWO")));
    }

    [Theory]
    [InlineData("PLAYERONE", "barlow-condensed-700")]
    [InlineData("구두쇠", "recap-names-ko")]
    [InlineData("東方の星", "recap-names-ja")]
    [InlineData("ダンサー", "recap-names-ja")]
    [InlineData("Дмитрий", "recap-names-ja")]
    [InlineData("ŁĞŞČŘűđə", "recap-names-more")]
    [InlineData("ІЇЄҐўђљ", "recap-names-more")]
    [InlineData("ΆΈΌήώϊΰ", "recap-names-more")]
    [Trait("Verifies", "DECK-026")]
    public async Task ANameIsDrawnInTheLettersOfOurOwnFiles(string name, string file)
    {
        using var picture = SKBitmap.Decode(await _renderer.RenderRecapCard(CardOf(name)));

        using var letters = LettersIn(file);
        Assert.True(letters.ContainsGlyphs(name));
        using var font = new SKFont(letters, SizeOfAName) { Subpixel = true, Hinting = SKFontHinting.None, LinearMetrics = true };
        using var black = new SKPaint { Color = SKColor.Parse("#120D00"), IsAntialias = true };
        using var expected = new SKBitmap(picture.Info);
        using (var canvas = new SKCanvas(expected))
        {
            canvas.Clear(SKColors.White);
            canvas.DrawText(name, NameStartsAt, NameStandsOn, font, black);
        }

        for (var x = NameStartsAt; x < NameStartsAt + font.MeasureText(letters.GetGlyphs(name)); x++)
        for (var y = 80; y < 148; y++)
            Assert.True(expected.GetPixel(x, y) == picture.GetPixel(x, y), $"{name} is drawn another way at {x}, {y}");
    }

    [Theory]
    [InlineData("The Debut")]
    [InlineData("El debut")]
    [InlineData("데뷔")]
    [InlineData("デビュー")]
    [Trait("Verifies", "DECK-026")]
    public async Task ALongNameDoesNotCoverThePlayerOnTheStage(string label)
    {
        async Task<int> SeenOfTheFace(string name)
        {
            using var picture = SKBitmap.Decode(await _renderer.RenderRecapCard(CardOf(name) with { IsOnTheStage = true, Label = label }));
            return picture.Pixels.Count(pixel => pixel == SKColor.FromHsl(95, 38, 30));
        }

        Assert.Equal(await SeenOfTheFace("P"), await SeenOfTheFace("A NAME OF THIRTY-FOUR LETTERS, WIDE"));
    }

    [Fact]
    [Trait("Verifies", "DECK-026")]
    public async Task ASpaceNoneOfOurFilesHasIsStillASpace()
    {
        Assert.Equal(await _renderer.RenderRecapCard(CardOf("957 384")), await _renderer.RenderRecapCard(CardOf("957\u202f384")));
    }

    [Theory]
    [InlineData('\u00c0', '\u017f')]
    [InlineData('\u0218', '\u021b')]
    [InlineData('\u1ea0', '\u1ef9')]
    [InlineData('\u0400', '\u045f')]
    [InlineData('\u0388', '\u038a')]
    [InlineData('\u038e', '\u03a1')]
    [InlineData('\u03a3', '\u03ce')]
    [InlineData('\uac00', '\ud7a3')]
    [Trait("Verifies", "DECK-026")]
    public void EveryLetterOfTheseAlphabetsIsInOneOfOurFiles(char first, char last)
    {
        var files = new[] { "barlow-condensed-700", "recap-names-more", "recap-names-ko", "recap-names-ja" }.Select(LettersIn).ToArray();

        Assert.All(Enumerable.Range(first, last - first + 1), letter => Assert.Contains(files, file => file.ContainsGlyph(letter)));
    }

    [Fact]
    [Trait("Verifies", "DECK-026")]
    public async Task ALetterNoneOfOurFilesHasIsLeftOut()
    {
        Assert.Equal(await _renderer.RenderRecapCard(CardOf("AB")), await _renderer.RenderRecapCard(CardOf("\U0001F9EAA\u200eB")));
        Assert.Equal(await _renderer.RenderRecapCard(CardOf(string.Empty)), await _renderer.RenderRecapCard(CardOf("\U0001F9EA")));
    }
}
