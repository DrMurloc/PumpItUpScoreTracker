using Discord;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using ScoreTracker.Domain.SecondaryPorts;
using ScoreTracker.SharedKernel.Enums;
using SkiaSharp;

namespace ScoreTracker.Data.Clients;

public sealed class GlowingStepballs(IServiceScopeFactory scopes, HttpClient http, ILogger<GlowingStepballs> logger)
{
    public const string Rare = "#FF3B3B";
    public const string Held = "#2EF2A8";

    private const int Side = 128;
    private const int Ball = 104;
    private const float Reach = .05f;

    private static readonly IReadOnlyDictionary<string, string> Lights = new Dictionary<string, string> { ["rare"] = Rare, ["held"] = Held };

    private readonly SemaphoreSlim _making = new(1, 1);
    private volatile IReadOnlyDictionary<string, string> _made = new Dictionary<string, string>();

    public static IEnumerable<string> Names => DiscordEmojiTokens.BallsThatCanGlow.SelectMany(_ => Lights.Keys, NameOf);

    public async Task MakeMissingAsync(IDiscordClient client)
    {
        if (!await _making.WaitAsync(0)) return;
        try
        {
            var made = (await client.GetApplicationEmotesAsync()).DistinctBy(emoji => emoji.Name).ToDictionary(emoji => emoji.Name, emoji => emoji.ToString()!);
            _made = new Dictionary<string, string>(made);
            foreach (var ball in DiscordEmojiTokens.BallsThatCanGlow)
            {
                var missing = Lights.Where(light => !made.ContainsKey(NameOf(ball, light.Key))).ToArray();
                if (missing.Length > 0) await MakeAsync(client, ball, missing, made);
            }
        }
        catch (Exception e)
        {
            logger.LogWarning(e, "Which glowing bubbles the bot has could not be read; it uses those it knew");
        }
        finally
        {
            _making.Release();
        }
    }

    private async Task MakeAsync(IDiscordClient client, string ball, IEnumerable<KeyValuePair<string, string>> lights, Dictionary<string, string> made)
    {
        try
        {
            var plain = await http.GetByteArrayAsync(DiscordEmojiTokens.PictureOf(ball));
            foreach (var (light, color) in lights)
            {
                using var picture = new MemoryStream(Lit(plain, color));
                var emoji = await client.CreateApplicationEmoteAsync(NameOf(ball, light), new Image(picture));
                made[emoji.Name] = emoji.ToString()!;
                _made = new Dictionary<string, string>(made);
            }
        }
        catch (Exception e)
        {
            logger.LogWarning(e, "The glowing bubbles of {Ball} could not be made; they stay plain until the bot connects again", ball);
        }
    }

    public async Task<Func<string, string>> ReplacingAsync(CancellationToken cancellationToken = default)
    {
        var made = _made;
        if (made.Count == 0) return message => DiscordEmojiTokens.Replace(message);
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            var charts = scope.ServiceProvider.GetRequiredService<IHardmodeChartReader>();
            var rare = (await charts.GetQualifyingCharts(MixEnum.Phoenix2, cancellationToken)).Select(chart => chart.ChartId).ToHashSet();
            var held = (await charts.GetMostHeldCharts(MixEnum.Phoenix2, cancellationToken)).Select(chart => chart.ChartId).ToHashSet();
            return message => DiscordEmojiTokens.Replace(message, (ball, chart) =>
                (rare.Contains(chart) ? "rare" : held.Contains(chart) ? "held" : null) is { } light ? made.GetValueOrDefault(NameOf(ball, light)) : null);
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            logger.LogWarning(e, "Which bubbles glow could not be read; this post's are plain");
            return message => DiscordEmojiTokens.Replace(message);
        }
    }

    public static byte[] Lit(byte[] plain, string color)
    {
        using var ball = SKBitmap.Decode(plain);
        using var surface = SKSurface.Create(new SKImageInfo(Side, Side, SKColorType.Rgba8888, SKAlphaType.Premul));
        var scale = (float)Ball / Math.Max(ball.Width, ball.Height);
        var (width, height) = (ball.Width * scale, ball.Height * scale);
        using var picture = SKImage.FromBitmap(ball);
        using var light = BubbleLight.Around(color, Ball, Reach)!;
        light.FilterQuality = SKFilterQuality.High;
        surface.Canvas.Clear(SKColors.Transparent);
        surface.Canvas.DrawImage(picture, SKRect.Create((Side - width) / 2, (Side - height) / 2, width, height), light);
        using var image = surface.Snapshot();
        using var png = image.Encode(SKEncodedImageFormat.Png, 100);
        return png.ToArray();
    }

    private static string NameOf(string ball, string light) => $"{ball}_{light}";
}
