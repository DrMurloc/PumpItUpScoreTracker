using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using ScoreTracker.Domain.SecondaryPorts;

namespace ScoreTracker.CommunityTools.Application;

internal sealed class DiscordNames
{
    private static readonly TimeSpan Lifetime = TimeSpan.FromHours(6);

    private readonly IBotClient _bot;
    private readonly IMemoryCache _cache;
    private readonly ILogger<DiscordNames> _logger;

    public DiscordNames(IBotClient bot, IMemoryCache cache, ILogger<DiscordNames> logger)
    {
        _bot = bot;
        _cache = cache;
        _logger = logger;
    }

    public async Task<string?> HandleOf(string discordId, CancellationToken cancellationToken)
    {
        if (!ulong.TryParse(discordId, out var id)) return null;

        var key = $"CommunityTools__DiscordHandle__{id}";
        if (_cache.TryGetValue(key, out string? known)) return known;

        try
        {
            var user = await _bot.GetUser(id, cancellationToken);
            if (user is null) return null;

            _cache.Set(key, user.Username, Lifetime);
            return user.Username;
        }
        catch (Exception e)
        {
            _logger.LogWarning(e, "Could not look up Discord user {DiscordId}", id);
            return null;
        }
    }
}
