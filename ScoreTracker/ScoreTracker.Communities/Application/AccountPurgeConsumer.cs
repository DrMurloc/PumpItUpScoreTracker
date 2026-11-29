using MassTransit;
using Microsoft.Extensions.Logging;
using ScoreTracker.Communities.Domain;
using ScoreTracker.Domain.Events;

namespace ScoreTracker.Communities.Application;

internal sealed class AccountPurgeConsumer : IConsumer<AccountPurgeStartedEvent>
{
    private readonly IDiscordRoleService _discordRoles;
    private readonly ILogger<AccountPurgeConsumer> _logger;
    private readonly IAccountPurgeRepository _purge;

    public AccountPurgeConsumer(IAccountPurgeRepository purge, IDiscordRoleService discordRoles,
        ILogger<AccountPurgeConsumer> logger)
    {
        _purge = purge;
        _discordRoles = discordRoles;
        _logger = logger;
    }

    public async Task Consume(ConsumeContext<AccountPurgeStartedEvent> context)
    {
        var userId = context.Message.RetiredUserId;
        try
        {
            await _discordRoles.RemoveAllForUser(userId, context.CancellationToken);
        }
        catch (Exception e)
        {
            _logger.LogError(e, "Could not take back Discord roles for purged account {UserId}", userId);
        }

        await _purge.DeleteAllForUser(userId, context.CancellationToken);
    }
}
