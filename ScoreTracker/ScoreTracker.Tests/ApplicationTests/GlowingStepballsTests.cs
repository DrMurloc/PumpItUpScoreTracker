using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Discord;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using ScoreTracker.Data.Clients;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.Domain.Services;
using ScoreTracker.SharedKernel.Enums;
using ScoreTracker.SharedKernel.Models;
using ScoreTracker.Tests.TestData;
using SkiaSharp;
using Xunit;

namespace ScoreTracker.Tests.ApplicationTests;

public sealed class GlowingStepballsTests
{
    private const string PlainS21 = "<:s21:1238568162375766167>";

    private static readonly Chart Rare = On(21);
    private static readonly Chart Held = On(21);
    private static readonly Chart Neither = On(21);

    private readonly Mock<IHardmodeChartReader> _charts = new();
    private readonly Mock<IDiscordClient> _discord = new();

    public GlowingStepballsTests()
    {
        _charts.Setup(charts => charts.GetQualifyingCharts(MixEnum.Phoenix2, It.IsAny<CancellationToken>())).ReturnsAsync([Listed(Rare)]);
        _charts.Setup(charts => charts.GetMostHeldCharts(MixEnum.Phoenix2, It.IsAny<CancellationToken>())).ReturnsAsync([Listed(Held)]);
    }

    [Fact]
    [Trait("Verifies", "BOT-018")]
    [Trait("Verifies", "HMLIST-010")]
    public async Task OnDiscordTooABubbleGlowsAsItsChartDoes()
    {
        Has([.. GlowingStepballs.Names]);
        var glowing = Glowing();

        await glowing.MakeMissingAsync(_discord.Object);
        var replace = await glowing.ReplacingAsync();

        Assert.Equal("<:s21_rare:7>", replace(EmojiTokens.Difficulty(Rare)));
        Assert.Equal("<:s21_held:7>", replace(EmojiTokens.Difficulty(Held)));
        Assert.Equal(PlainS21, replace(EmojiTokens.Difficulty(Neither)));
        Assert.Equal(PlainS21, replace("#DIFFICULTY|S21#"));
        _discord.Verify(discord => discord.CreateApplicationEmoteAsync(It.IsAny<string>(), It.IsAny<Image>(), It.IsAny<RequestOptions>()), Times.Never);
    }

    [Fact]
    [Trait("Verifies", "BOT-018")]
    public async Task WithoutAGlowingEmojiABubbleIsPlainAndThePostStillGoesOut()
    {
        Has("d20_rare");
        _discord.Setup(discord => discord.GetApplicationEmotesAsync(It.IsAny<RequestOptions>())).ThrowsAsync(new InvalidOperationException("Discord is away"));
        var glowing = Glowing();

        await glowing.MakeMissingAsync(_discord.Object);

        Assert.Equal(PlainS21, (await glowing.ReplacingAsync())(EmojiTokens.Difficulty(Rare)));
    }

    [Fact]
    [Trait("Verifies", "BOT-018")]
    public async Task WhenWhatGlowsCannotBeReadThePostGoesOutPlain()
    {
        Has([.. GlowingStepballs.Names]);
        _charts.Setup(charts => charts.GetQualifyingCharts(MixEnum.Phoenix2, It.IsAny<CancellationToken>())).ThrowsAsync(new TimeoutException());
        var glowing = Glowing();

        await glowing.MakeMissingAsync(_discord.Object);

        Assert.Equal(PlainS21, (await glowing.ReplacingAsync())(EmojiTokens.Difficulty(Rare)));
    }

    [Fact]
    [Trait("Verifies", "BOT-024")]
    public async Task ItMakesTheOnesItIsMissingAndUsesThemAtOnce()
    {
        Has([.. GlowingStepballs.Names.Except(["s21_rare", "d24_held"])]);
        var made = new List<string>();
        _discord.Setup(discord => discord.CreateApplicationEmoteAsync(It.IsAny<string>(), It.IsAny<Image>(), It.IsAny<RequestOptions>()))
            .ReturnsAsync((string name, Image _, RequestOptions _) =>
            {
                made.Add(name);
                return Emote.Parse($"<:{name}:8>");
            });
        var glowing = Glowing();

        await glowing.MakeMissingAsync(_discord.Object);

        Assert.Equal(["d24_held", "s21_rare"], made.Order());
        Assert.Equal("<:s21_rare:8>", (await glowing.ReplacingAsync())(EmojiTokens.Difficulty(Rare)));
    }

    [Fact]
    [Trait("Verifies", "BOT-024")]
    public async Task OneThatCannotBeMadeIsTriedAgainTheNextTime()
    {
        Has([.. GlowingStepballs.Names.Except(["s21_rare", "d29_held"])]);
        _discord.Setup(discord => discord.CreateApplicationEmoteAsync("d29_held", It.IsAny<Image>(), It.IsAny<RequestOptions>())).ReturnsAsync(Emote.Parse("<:d29_held:8>"));
        _discord.SetupSequence(discord => discord.CreateApplicationEmoteAsync("s21_rare", It.IsAny<Image>(), It.IsAny<RequestOptions>()))
            .ThrowsAsync(new InvalidOperationException("Discord refused")).ReturnsAsync(Emote.Parse("<:s21_rare:8>"));
        var glowing = Glowing();

        await glowing.MakeMissingAsync(_discord.Object);
        var first = await glowing.ReplacingAsync();
        _discord.Verify(discord => discord.CreateApplicationEmoteAsync("d29_held", It.IsAny<Image>(), It.IsAny<RequestOptions>()), Times.Once);
        await glowing.MakeMissingAsync(_discord.Object);
        var second = await glowing.ReplacingAsync();

        Assert.Equal((PlainS21, "<:s21_held:7>", "<:s21_rare:8>"), (first(EmojiTokens.Difficulty(Rare)), first(EmojiTokens.Difficulty(Held)), second(EmojiTokens.Difficulty(Rare))));
    }

    [Fact]
    [Trait("Verifies", "BOT-024")]
    public void EachBubbleFromLevelFourteenUpHasOneInRedAndOneInMint()
    {
        Assert.Equal(2 * (13 + 16), GlowingStepballs.Names.Distinct().Count());
        Assert.Contains("s14_rare", GlowingStepballs.Names);
        Assert.Contains("d29_held", GlowingStepballs.Names);
        Assert.DoesNotContain(GlowingStepballs.Names, name => name.StartsWith("s13", StringComparison.Ordinal) || name.StartsWith("coop", StringComparison.Ordinal));
        Assert.All(GlowingStepballs.Names, name => Assert.InRange(name.Length, 2, 32));
    }

    [Fact]
    public void ThePictureOfAGlowingOneIsTheSameBallWithItsLightAroundIt()
    {
        using var lit = SKBitmap.Decode(GlowingStepballs.Lit(WhiteBall(), GlowingStepballs.Rare));

        Assert.Equal((128, 128, SKColors.White), (lit.Width, lit.Height, lit.GetPixel(64, 64)));
        var beside = lit.GetPixel(64, 10);
        Assert.True(beside is { Alpha: > 40, Red: > 200, Green: < 120, Blue: < 120 }, $"beside the ball it is {beside}");
        Assert.Equal(0, lit.GetPixel(0, 0).Alpha);
    }

    private static Chart On(int level) => new ChartBuilder().WithMix(MixEnum.Phoenix2).WithType(ChartType.Single).WithLevel(level).Build();

    private static HardmodeChartEntry Listed(Chart chart) => new(chart.Id, chart.Type, chart.Level, 0, 0, 0, 0);

    private void Has(params string[] names)
    {
        _discord.Setup(discord => discord.GetApplicationEmotesAsync(It.IsAny<RequestOptions>())).ReturnsAsync(names.Select(name => Emote.Parse($"<:{name}:7>")).ToArray());
    }

    private GlowingStepballs Glowing() => new(new ServiceCollection().AddScoped(_ => _charts.Object).BuildServiceProvider().GetRequiredService<IServiceScopeFactory>(), new HttpClient(new ABallForEveryAddress()), NullLogger<GlowingStepballs>.Instance);

    private static byte[] WhiteBall()
    {
        using var ball = new SKBitmap(96, 96);
        using var canvas = new SKCanvas(ball);
        using var white = new SKPaint { Color = SKColors.White, IsAntialias = true };
        canvas.Clear(SKColors.Transparent);
        canvas.DrawCircle(48, 48, 48, white);
        canvas.Flush();
        using var png = ball.Encode(SKEncodedImageFormat.Png, 100);
        return png.ToArray();
    }

    private sealed class ABallForEveryAddress : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new ByteArrayContent(WhiteBall()) });
    }
}
