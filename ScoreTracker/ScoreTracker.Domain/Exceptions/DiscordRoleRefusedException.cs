using ScoreTracker.Domain.Records;

namespace ScoreTracker.Domain.Exceptions;

[ExcludeFromCodeCoverage]
public sealed class DiscordRoleRefusedException : Exception
{
    public DiscordRoleRefusedException(BotRoleRefusal reason, int? discordCode, Exception? inner = null)
        : base($"Discord refused the role change ({reason}{(discordCode is { } code ? $", {code}" : "")}).",
            inner)
    {
        Reason = reason;
        DiscordCode = discordCode;
    }

    public BotRoleRefusal Reason { get; }

    public int? DiscordCode { get; }

    public bool ServerWide => Reason is BotRoleRefusal.NoAccess or BotRoleRefusal.NoPermission
        or BotRoleRefusal.TwoFactorRequired;
}
