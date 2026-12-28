using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using ScoreTracker.Components.Theming;
using ScoreTracker.Data.Clients;
using ScoreTracker.Domain.Records;
using SkiaSharp;
using Xunit;

namespace ScoreTracker.Tests.Components;

public sealed class BubblesInPicturesTests : IAsyncLifetime
{
    private readonly SkiaShareCardRenderer _renderer = new();
    private readonly WebApplication _pictures;

    public BubblesInPicturesTests()
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Logging.ClearProviders();
        _pictures = builder.Build();
        _pictures.MapGet("/ball.png", () => Results.Bytes(WhiteBall(), "image/png"));
    }

    public Task InitializeAsync() => _pictures.StartAsync();

    public async Task DisposeAsync() => await _pictures.DisposeAsync();

    [Theory]
    [Trait("Verifies", "HMLIST-010")]
    [Trait("Verifies", "DLIMG-011")]
    [InlineData(MixPalette.HardmodeMark)]
    [InlineData(MixPalette.EasyMark)]
    public async Task InADownloadedPictureTheBubbleOfACardHasItsLight(string color)
    {
        Assert.Equal(0, await LitPixels(null));
        Assert.InRange(await LitPixels(color), 60, 2000);

        async Task<int> LitPixels(string? glow) => CountOf(color, await _renderer.RenderTierListCard(new TierListShareCard("Title", "Line", "Stamp", "#101010", "#101010", "#101010", "#101010", "#101010", "https://piu.test", null,
            [new TierListShareCard.Row("Hard", "#101010", [new TierListShareCard.Tile($"{_pictures.Urls.First()}/none.png", null, null, null, BubbleUrl: Ball, BubbleGlowHex: glow)])])));
    }

    [Theory]
    [Trait("Verifies", "HMLIST-010")]
    [Trait("Verifies", "DECK-026")]
    [InlineData(MixPalette.HardmodeMark)]
    [InlineData(MixPalette.EasyMark)]
    public async Task OnTheRecapsPictureTheBubbleHasItsLightToo(string color)
    {
        var without = await LitPixels(null);

        Assert.InRange(await LitPixels(color) - without, 800, 20_000);

        async Task<int> LitPixels(string? glow) => CountOf(color, await _renderer.RenderRecapCard(new RecapShareCard("PLAYERONE", new RecapShareCard.Face(null, "P", 95), "2026", "Cool Head", new RecapShareCard.Sign("<path d=\"M0 0H64V64H0Z\"/>", 0, 0, 64, 64))
        {
            First = new RecapShareCard.Row("Conflict", "S21") { Ball = new RecapShareCard.Picture(Ball), BallGlowHex = glow }
        }));
    }

    private string Ball => $"{_pictures.Urls.First()}/ball.png";

    private static int CountOf(string color, byte[] picture)
    {
        using var drawn = SKBitmap.Decode(picture);
        SKColor.Parse(color).ToHsl(out var hue, out _, out _);
        return drawn.Pixels.Count(pixel =>
        {
            pixel.ToHsl(out var its, out var saturation, out var light);
            return saturation > 60 && light is > 20 and < 85 && Math.Min(Math.Abs(its - hue), 360 - Math.Abs(its - hue)) < 8;
        });
    }

    private static byte[] WhiteBall()
    {
        using var ball = new SKBitmap(120, 120);
        using var canvas = new SKCanvas(ball);
        using var white = new SKPaint { Color = SKColors.White, IsAntialias = true };
        canvas.Clear(SKColors.Transparent);
        canvas.DrawCircle(60, 60, 60, white);
        canvas.Flush();
        using var png = ball.Encode(SKEncodedImageFormat.Png, 100);
        return png.ToArray();
    }
}
